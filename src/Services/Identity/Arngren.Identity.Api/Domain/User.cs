using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.BuildingBlocks.Common.Security;

namespace Arngren.Identity.Api.Domain;

/// <summary>
/// Account aggregate. Credentials are never stored in the clear - only a
/// PBKDF2 derived key plus its per-user salt.
/// </summary>
public class User
{
    private User() { }

    public User(string email, string fullName, string passwordHash, string passwordSalt, string role)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");

        Id = Guid.NewGuid();
        Email = email.Trim().ToLowerInvariant();
        FullName = fullName.Trim();
        PasswordHash = passwordHash;
        PasswordSalt = passwordSalt;
        Role = string.IsNullOrWhiteSpace(role) ? ArngrenRoles.Customer : role;
        CreatedAtUtc = DateTime.UtcNow;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string PasswordSalt { get; private set; } = string.Empty;
    public string Role { get; private set; } = ArngrenRoles.Customer;
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? LastLoginUtc { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockedOutUntilUtc { get; private set; }

    public bool IsLockedOut => LockedOutUntilUtc.HasValue && LockedOutUntilUtc > DateTime.UtcNow;

    /// <summary>Progressive lockout - a cheap and effective brute-force control.</summary>
    public void RegisterFailedLogin(int maxAttempts = 5, int lockoutMinutes = 15)
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= maxAttempts)
        {
            LockedOutUntilUtc = DateTime.UtcNow.AddMinutes(lockoutMinutes);
            FailedLoginAttempts = 0;
        }
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginAttempts = 0;
        LockedOutUntilUtc = null;
        LastLoginUtc = DateTime.UtcNow;
    }

    public void ChangeRole(string role)
    {
        if (role is not (ArngrenRoles.Admin or ArngrenRoles.Staff or ArngrenRoles.Customer))
            throw new DomainException($"'{role}' is not a valid role.");

        Role = role;
    }

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    public void SetPassword(string hash, string salt)
    {
        PasswordHash = hash;
        PasswordSalt = salt;
    }
}
