using System.Security.Claims;
using System.Text;
using Arngren.BuildingBlocks.Common.Security;
using Arngren.Identity.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Arngren.Identity.Api.Application;

/// <summary>Issues the HS256 access tokens that every other service validates.</summary>
public sealed class TokenService
{
    private readonly JwtOptions _options;

    public TokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        if (string.IsNullOrWhiteSpace(_options.Secret))
            _options.Secret = "arngren-development-signing-key-change-me-please-32chars";
    }

    public (string AccessToken, DateTime ExpiresAtUtc) CreateAccessToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ArngrenClaims.Subject, user.Id.ToString()),
            new Claim(ArngrenClaims.Name, user.FullName),
            new Claim(ArngrenClaims.Email, user.Email),
            new Claim(ArngrenClaims.Role, user.Role)
        });

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = identity,
            Expires = expiresAt,
            IssuedAt = DateTime.UtcNow,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expiresAt);
    }
}
