using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Auth;

/// <summary>Issues 8-hour HMAC-SHA256 JWT tokens compatible with ASP.NET Core JwtBearer and frontend jwt-decode.</summary>
public sealed class JwtTokenService(
    IOptions<JwtOptions> jwtOptions,
    JwtSigningKeyProvider signingKeyProvider) : IJwtTokenService
{
    private readonly JwtOptions _options = jwtOptions.Value;

    public GeneratedTokenResult GenerateToken(UserDetail user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddHours(_options.ExpirationHours);

        var claims = new Claim[]
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.UniqueName, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("role", user.Role)
        };

        var credentials = new SigningCredentials(
            signingKeyProvider.SigningKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var serialized = new JwtSecurityTokenHandler().WriteToken(token);
        return new GeneratedTokenResult(serialized, expiresAt);
    }
}
