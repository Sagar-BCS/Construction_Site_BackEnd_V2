using Microsoft.IdentityModel.Tokens;

namespace Site_Api_V2.Infrastructure.Auth;

/// <summary>Holds the single resolved <see cref="SymmetricSecurityKey"/> shared by JWT issuance and validation.</summary>
public sealed class JwtSigningKeyProvider(SymmetricSecurityKey signingKey)
{
    public SymmetricSecurityKey SigningKey { get; } = signingKey ?? throw new ArgumentNullException(nameof(signingKey));
}
