using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Infrastructure.Auth;

/// <summary>Reads current authenticated user identity from <see cref="IHttpContextAccessor"/>.</summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public string? UserId =>
        User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User?.FindFirstValue("sub");

    public string? Email =>
        User?.FindFirstValue(ClaimTypes.Email)
        ?? User?.FindFirstValue("email");

    public string? Role => User?.FindFirstValue(ClaimTypes.Role);
}
