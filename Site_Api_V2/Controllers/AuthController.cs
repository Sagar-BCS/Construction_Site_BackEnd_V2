using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Controllers;

/// <summary>Authentication and credential management endpoints.</summary>
[ApiController]
[Route("api/v2/auth")]
public sealed class AuthController(
    IAuthService authService,
    ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Authenticates a user with email and password and issues an 8-hour JWT bearer token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return Problem(
                title: result.Error!.Code,
                detail: result.Error.Message,
                statusCode: result.Error.StatusCode,
                instance: HttpContext.Request.Path);
        }

        return Ok(result.Value);
    }

    /// <summary>Changes the authenticated user's password after verifying the current password.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType<ChangePasswordResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ChangePasswordResponse>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Problem(
                title: "auth.unauthorized",
                detail: "Authenticated user identifier claim is missing.",
                statusCode: StatusCodes.Status401Unauthorized,
                instance: HttpContext.Request.Path);
        }

        var result = await authService.ChangePasswordAsync(userId, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return Problem(
                title: result.Error!.Code,
                detail: result.Error.Message,
                statusCode: result.Error.StatusCode,
                instance: HttpContext.Request.Path);
        }

        return Ok(result.Value);
    }
}
