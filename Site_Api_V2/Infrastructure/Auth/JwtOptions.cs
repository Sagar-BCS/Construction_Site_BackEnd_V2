using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Infrastructure.Auth;

/// <summary>Strongly-typed JWT configuration bound from appsettings and user-secrets.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "SiteApiV2";

    [Required]
    public string Audience { get; set; } = "SiteV3Client";

    /// <summary>Signing key supplied via dotnet user-secrets or environment variables (never committed).</summary>
    public string Key { get; set; } = string.Empty;

    [Range(1, 72)]
    public int ExpirationHours { get; set; } = 8;
}
