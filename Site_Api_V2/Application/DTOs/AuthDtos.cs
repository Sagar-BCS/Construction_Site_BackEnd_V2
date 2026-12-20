using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Application.DTOs;

/// <summary>Credentials payload for POST /api/v2/auth/login.</summary>
public sealed record LoginRequest
{
    /// <summary>User email address.</summary>
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    /// <summary>Plaintext user password.</summary>
    [Required, MinLength(1), MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Authenticated user summary included in login responses.</summary>
public sealed record AuthUserResponse(
    string Id,
    string FullName,
    string Email,
    string Role);

/// <summary>JWT authentication response returned by POST /api/v2/auth/login.</summary>
public sealed record LoginResponse(
    string Token,
    DateTimeOffset ExpiresAt,
    AuthUserResponse User);

/// <summary>Self-service password change payload for POST /api/v2/auth/change-password.</summary>
public sealed record ChangePasswordRequest
{
    /// <summary>User's current password.</summary>
    [Required, MinLength(1), MaxLength(128)]
    public required string CurrentPassword { get; init; }

    /// <summary>New password (minimum 8 characters, including at least one letter and one digit).</summary>
    [Required, MinLength(8), MaxLength(128)]
    public required string NewPassword { get; init; }

    /// <summary>Optional confirmation copy of <see cref="NewPassword"/>.</summary>
    [MaxLength(128)]
    public string? ConfirmPassword { get; init; }
}

/// <summary>Confirmation message returned after a password change.</summary>
public sealed record ChangePasswordResponse(string Message);
