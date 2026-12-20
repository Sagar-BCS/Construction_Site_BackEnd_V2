using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Handles user authentication and self-service password management.</summary>
public interface IAuthService
{
    Task<Result<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<Result<ChangePasswordResponse>> ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
