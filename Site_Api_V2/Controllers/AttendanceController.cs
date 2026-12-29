using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Controllers;

/// <summary>Attendance clock-in/out, personal report + calendar heatmap, and team presence endpoints.</summary>
[ApiController]
[Route("api/v2/attendance")]
[Authorize]
public sealed class AttendanceController(
    IAttendanceService attendanceService,
    ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Records today's Check-In or Check-Out for the authenticated user.</summary>
    [HttpPost("clock")]
    [ProducesResponseType<AttendanceClockResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceClockResponse>> Clock(
        [FromBody] ClockAttendanceRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await attendanceService.ClockAsync(userId, role, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns the caller's SARGable attendance report and calendar heatmap days.</summary>
    [HttpGet("my-report")]
    [ProducesResponseType<AttendanceReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AttendanceReportResponse>> GetMyReport(
        [FromQuery] string mode = "monthly",
        [FromQuery] string? startDate = null,
        [FromQuery] string? endDate = null,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await attendanceService.GetMyReportAsync(userId, role, mode, startDate, endDate, year, month, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns today's employee presence breakdown for a supervisor's assigned site.</summary>
    [HttpGet("supervisor/today")]
    [Authorize(Roles = "Supervisor,Manager,Admin,SuperAdmin")]
    [ProducesResponseType<SupervisorTodayAttendanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupervisorTodayAttendanceResponse>> GetSupervisorToday(
        [FromQuery] int? siteId = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await attendanceService.GetSupervisorTodayAsync(userId, role, siteId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns today's attendance summary across all active sites accessible to the manager/admin.</summary>
    [HttpGet("manager/sites")]
    [Authorize(Roles = "Manager,Admin,SuperAdmin")]
    [ProducesResponseType<IReadOnlyList<SiteAttendanceSummaryItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SiteAttendanceSummaryItemResponse>>> GetManagerSites(
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var sites = await attendanceService.GetManagerSitesAsync(userId, role, cancellationToken);
        return Ok(sites);
    }

    /// <summary>Returns supervisor and employee today-presence breakdown for a managed site.</summary>
    [HttpGet("manager/sites/{siteId:int}")]
    [Authorize(Roles = "Manager,Admin,SuperAdmin")]
    [ProducesResponseType<ManagerSiteAttendanceDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ManagerSiteAttendanceDetailResponse>> GetManagerSiteDetail(
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await attendanceService.GetManagerSiteDetailAsync(userId, role, siteId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns a single-query attendance summary across all active sites (Admin / SuperAdmin).</summary>
    [HttpGet("admin/summary")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<AdminAttendanceSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminAttendanceSummaryResponse>> GetAdminSummary(
        [FromQuery] string? date = null,
        CancellationToken cancellationToken = default)
    {
        var result = await attendanceService.GetAdminSummaryAsync(date, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns detailed per-user daily attendance for a site on the specified date.</summary>
    [HttpGet("sites/{siteId:int}/daily-details")]
    [Authorize(Roles = "Supervisor,Manager,Admin,SuperAdmin")]
    [ProducesResponseType<SiteDailyAttendanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteDailyAttendanceResponse>> GetSiteDailyDetails(
        int siteId,
        [FromQuery] string? date = null,
        [FromQuery] string? role = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var userRole = currentUser.Role ?? string.Empty;
        var result = await attendanceService.GetSiteDailyDetailsAsync(userId, userRole, siteId, date, role, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    private ActionResult ToProblem(ApiError error) =>
        Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: error.StatusCode,
            instance: HttpContext.Request.Path);
}
