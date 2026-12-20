using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Result of generating a signed JWT access token.</summary>
public sealed record GeneratedTokenResult(string Token, DateTimeOffset ExpiresAt);

/// <summary>Generates signed JWT bearer tokens for authenticated users.</summary>
public interface IJwtTokenService
{
    GeneratedTokenResult GenerateToken(UserDetail user);
}
