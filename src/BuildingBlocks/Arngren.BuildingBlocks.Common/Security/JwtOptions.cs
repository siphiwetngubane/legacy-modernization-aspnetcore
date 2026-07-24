namespace Arngren.BuildingBlocks.Common.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "arngren-identity";
    public string Audience { get; set; } = "arngren-clients";

    /// <summary>Development symmetric key. In production this comes from a secret store / key vault.</summary>
    public string Secret { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 60;
}

/// <summary>Claim type names. MapInboundClaims is disabled so the raw JWT names are used everywhere.</summary>
public static class ArngrenClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Email = "email";
    public const string Role = "role";
}

public static class ArngrenPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOrAdmin = "StaffOrAdmin";
}

public static class ArngrenRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Customer = "Customer";
}
