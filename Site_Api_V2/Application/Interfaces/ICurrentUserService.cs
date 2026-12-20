namespace Site_Api_V2.Application.Interfaces;

/// <summary>Represents the authenticated user extracted from HTTP claims.</summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}
