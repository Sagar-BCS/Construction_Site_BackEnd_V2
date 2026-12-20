using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Authenticates users against dbo.UserDetails and manages password updates.</summary>
public sealed class AuthService(
    AppDbContext dbContext,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var trimmedEmail = request.Email.Trim();
        var normalizedEmail = trimmedEmail.ToLowerInvariant();

        var user = await dbContext.UserDetails
            .FirstOrDefaultAsync(
                u => u.Email == normalizedEmail || u.Email == trimmedEmail,
                cancellationToken)
            .ConfigureAwait(false);

        if (user is null || !passwordHasher.VerifyPassword(request.Password, user.Password))
        {
            logger.LogWarning("Failed login attempt for email {Email}", normalizedEmail);
            return Result<LoginResponse>.Failure(
                new ApiError(
                    "auth.invalid_credentials",
                    "Invalid email or password.",
                    StatusCodes.Status401Unauthorized));
        }

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Inactive user {UserId} attempted login", user.Id);
            return Result<LoginResponse>.Failure(
                new ApiError(
                    "auth.account_inactive",
                    "Your account is inactive. Please contact an administrator.",
                    StatusCodes.Status403Forbidden));
        }

        if (passwordHasher.NeedsRehash(user.Password))
        {
            user.Password = passwordHasher.HashPassword(request.Password);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            logger.LogInformation("Upgraded legacy password hash to V2 PBKDF2-SHA256 for user {UserId}", user.Id);
        }

        var tokenResult = jwtTokenService.GenerateToken(user);

        logger.LogInformation("User {UserId} ({Role}) logged in", user.Id, user.Role);

        return Result<LoginResponse>.Success(
            new LoginResponse(
                tokenResult.Token,
                tokenResult.ExpiresAt,
                new AuthUserResponse(user.Id, user.FullName, user.Email, user.Role)));
    }

    public async Task<Result<ChangePasswordResponse>> ChangePasswordAsync(
        string userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<ChangePasswordResponse>.Failure(
                new ApiError("auth.unauthorized", "User identity missing.", StatusCodes.Status401Unauthorized));
        }

        if (request.ConfirmPassword is not null &&
            !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return Result<ChangePasswordResponse>.Failure(
                new ApiError("auth.password_mismatch", "New password and confirmation do not match.", StatusCodes.Status400BadRequest));
        }

        if (!IsStrongPassword(request.NewPassword))
        {
            return Result<ChangePasswordResponse>.Failure(
                new ApiError(
                    "auth.weak_password",
                    "New password must be at least 8 characters and contain both a letter and a digit.",
                    StatusCodes.Status400BadRequest));
        }

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            return Result<ChangePasswordResponse>.Failure(
                new ApiError(
                    "auth.password_reused",
                    "New password must be different from the current password.",
                    StatusCodes.Status400BadRequest));
        }

        var user = await dbContext.UserDetails
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<ChangePasswordResponse>.Failure(
                new ApiError("auth.user_not_found", "User account was not found.", StatusCodes.Status404NotFound));
        }

        if (!passwordHasher.VerifyPassword(request.CurrentPassword, user.Password))
        {
            return Result<ChangePasswordResponse>.Failure(
                new ApiError("auth.invalid_current_password", "Current password is incorrect.", StatusCodes.Status400BadRequest));
        }

        user.Password = passwordHasher.HashPassword(request.NewPassword);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation("User {UserId} changed password successfully", user.Id);

        return Result<ChangePasswordResponse>.Success(
            new ChangePasswordResponse("Password changed successfully."));
    }

    private static bool IsStrongPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return false;
        }

        var hasLetter = false;
        var hasDigit = false;

        foreach (var ch in password)
        {
            if (char.IsLetter(ch)) hasLetter = true;
            else if (char.IsDigit(ch)) hasDigit = true;

            if (hasLetter && hasDigit)
            {
                return true;
            }
        }

        return false;
    }
}
