using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.BuildingBlocks.Common.Security;
using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Identity.Api.Contracts;
using Arngren.Identity.Api.Domain;
using Arngren.Identity.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Identity.Api.Application;

public sealed class UserService
{
    private readonly IdentityDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly TokenService _tokens;
    private readonly IEventBus _eventBus;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IdentityDbContext db,
        PasswordHasher hasher,
        TokenService tokens,
        IEventBus eventBus,
        ILogger<UserService> logger)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with that email address already exists.");

        var (hash, salt) = _hasher.Hash(request.Password);
        var user = new User(email, request.FullName, hash, salt, ArngrenRoles.Customer);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(
            new UserRegisteredIntegrationEvent(user.Id, user.Email, user.FullName), ct);

        _logger.LogInformation("Registered new account {UserId}", user.Id);

        var (token, expires) = _tokens.CreateAccessToken(user);
        return new AuthResponse(token, expires, Map(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Uniform failure message: never reveal whether the account exists.
        const string failureMessage = "Invalid email address or password.";

        if (user is null)
            throw new UnauthorizedAccessException(failureMessage);

        if (!user.IsActive)
            throw new UnauthorizedAccessException("This account has been deactivated.");

        if (user.IsLockedOut)
            throw new UnauthorizedAccessException("Too many failed attempts. Try again shortly.");

        if (!_hasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            user.RegisterFailedLogin();
            await _db.SaveChangesAsync(ct);
            _logger.LogWarning("Failed sign-in attempt for {Email}", email);
            throw new UnauthorizedAccessException(failureMessage);
        }

        user.RegisterSuccessfulLogin();
        await _db.SaveChangesAsync(ct);

        var (token, expires) = _tokens.CreateAccessToken(user);
        return new AuthResponse(token, expires, Map(user));
    }

    public async Task<UserResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw NotFoundException.For("User", id);

        return Map(user);
    }

    public async Task<PagedResult<UserResponse>> SearchAsync(string? term, PageRequest page, CancellationToken ct = default)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var normalised = term.Trim().ToLowerInvariant();
            query = query.Where(u => u.Email.Contains(normalised) || u.FullName.Contains(normalised));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(u => u.Email)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(u => new UserResponse(u.Id, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAtUtc, u.LastLoginUtc))
            .ToListAsync(ct);

        return PagedResult<UserResponse>.Create(items, page.Page, page.PageSize, total);
    }

    public async Task<UserResponse> ChangeRoleAsync(Guid id, string role, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw NotFoundException.For("User", id);

        user.ChangeRole(role);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Role for {UserId} changed to {Role}", id, role);
        return Map(user);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw NotFoundException.For("User", id);

        user.Deactivate();
        await _db.SaveChangesAsync(ct);
    }

    private static UserResponse Map(User user) =>
        new(user.Id, user.Email, user.FullName, user.Role, user.IsActive, user.CreatedAtUtc, user.LastLoginUtc);
}
