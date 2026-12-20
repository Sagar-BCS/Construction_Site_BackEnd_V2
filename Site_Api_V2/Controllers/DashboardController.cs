using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Controllers;

/// <summary>Dashboard shell navigation, role-adaptive summary, shift schedule, and shift presets endpoints.</summary>
[ApiController]
[Route("api/v2/dashboard")]
[Authorize]
public sealed class DashboardController(
    IMenuService menuService,
    IDashboardService dashboardService,
    ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Returns active navigation menu groups filtered exactly by the caller's role and ordered by DisplayOrder.</summary>
    [HttpGet("menu")]
    [ProducesResponseType<IReadOnlyList<MenuGroupResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MenuGroupResponse>>> GetMenu(
        CancellationToken cancellationToken)
    {
        var role = currentUser.Role;
        if (string.IsNullOrWhiteSpace(role))
        {
            return Problem(
                title: "auth.missing_role",
                detail: "Authenticated user role claim is missing.",
                statusCode: StatusCodes.Status403Forbidden,
                instance: HttpContext.Request.Path);
        }

        var groups = await menuService.GetMenuForRoleAsync(role, cancellationToken);
        return Ok(groups);
    }

    /// <summary>Returns a role-adaptive dashboard summary without errors for unassigned or management users.</summary>
    [HttpGet("summary")]
    [ProducesResponseType<DashboardSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary(
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var summary = await dashboardService.GetSummaryAsync(userId, role, cancellationToken);
        return Ok(summary);
    }

    /// <summary>Returns shift schedules starting today for the requested number of days (default 3).</summary>
    [HttpGet("schedule")]
    [ProducesResponseType<IReadOnlyList<WorkScheduleItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<WorkScheduleItemResponse>>> GetSchedule(
        [FromQuery] int? siteId = null,
        [FromQuery] int days = 3,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await dashboardService.GetScheduleAsync(userId, role, siteId, days, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a daily shift schedule for a site (Supervisor, Manager, Admin, SuperAdmin).</summary>
    [HttpPost("schedule")]
    [Authorize(Roles = "Supervisor,Manager,Admin,SuperAdmin")]
    [ProducesResponseType<WorkScheduleItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WorkScheduleItemResponse>> CreateSchedule(
        [FromBody] CreateWorkScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await dashboardService.CreateScheduleAsync(userId, role, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetSchedule), new { siteId = result.Value!.SiteId }, result.Value)
            : ToProblem(result.Error!);
    }

    /// <summary>Returns global default and user-specific shift schedule presets.</summary>
    [HttpGet("schedule-presets")]
    [ProducesResponseType<IReadOnlyList<SchedulePresetResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SchedulePresetResponse>>> GetSchedulePresets(
        [FromQuery] int? siteId = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var presets = await dashboardService.GetSchedulePresetsAsync(userId, siteId, cancellationToken);
        return Ok(presets);
    }

    /// <summary>Creates a custom shift schedule preset for the current user.</summary>
    [HttpPost("schedule-presets")]
    [ProducesResponseType<SchedulePresetResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SchedulePresetResponse>> CreateSchedulePreset(
        [FromBody] CreateSchedulePresetRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var result = await dashboardService.CreateSchedulePresetAsync(userId, request, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetSchedulePresets), new { siteId = result.Value!.SiteId }, result.Value)
            : ToProblem(result.Error!);
    }

    /// <summary>Updates an owned custom preset (or global preset for Admin/SuperAdmin).</summary>
    [HttpPut("schedule-presets/{id:int}")]
    [ProducesResponseType<SchedulePresetResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SchedulePresetResponse>> UpdateSchedulePreset(
        int id,
        [FromBody] UpdateSchedulePresetRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await dashboardService.UpdateSchedulePresetAsync(id, userId, role, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Deletes an owned custom shift preset (rejects deleting IsDefault presets with 409).</summary>
    [HttpDelete("schedule-presets/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteSchedulePreset(
        int id,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await dashboardService.DeleteSchedulePresetAsync(id, userId, role, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Removes current user's custom presets and restores the 4 default shift presets.</summary>
    [HttpPost("schedule-presets/reset")]
    [ProducesResponseType<IReadOnlyList<SchedulePresetResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SchedulePresetResponse>>> ResetSchedulePresets(
        [FromQuery] int? siteId = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var presets = await dashboardService.ResetSchedulePresetsAsync(userId, siteId, cancellationToken);
        return Ok(presets);
    }

    private ActionResult ToProblem(ApiError error) =>
        Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: error.StatusCode,
            instance: HttpContext.Request.Path);
}
