using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Application.DTOs;

/// <summary>Optional payload for POST /api/v2/attendance/clock.</summary>
public sealed record ClockAttendanceRequest
{
    /// <summary>Optional site ID (defaults to caller's primary assigned site; required for multi-site Managers if overriding).</summary>
    public int? SiteId { get; init; }

    /// <summary>Optional explicit action ("entry" or "exit"). When omitted, toggles based on today's state.</summary>
    [MaxLength(20)]
    public string? Action { get; init; }

    /// <summary>Optional notes attached to the attendance record.</summary>
    [MaxLength(300)]
    public string? Notes { get; init; }
}

/// <summary>Response returned by POST /api/v2/attendance/clock.</summary>
public sealed record AttendanceClockResponse(
    string Status,
    int AttendanceId,
    string Date,
    DateTimeOffset EntryTime,
    DateTimeOffset? ExitTime,
    int? WorkedMinutes,
    int SiteId,
    string SiteName,
    string? Notes);

/// <summary>Single day entry in GET /api/v2/attendance/my-report.</summary>
public sealed record AttendanceDailyRowResponse(
    string Date,
    string Status,
    DateTimeOffset? EntryTime,
    DateTimeOffset? ExitTime,
    int ScheduledMinutes,
    int WorkedMinutes,
    int OvertimeMinutes,
    double CompletionPercentage);

/// <summary>Calendar heatmap cell in GET /api/v2/attendance/my-report.</summary>
public sealed record AttendanceHeatmapDayResponse(
    string Date,
    string Status,
    int WorkedMinutes,
    int ScheduledMinutes,
    int Intensity);

/// <summary>Aggregate attendance report totals.</summary>
public sealed record AttendanceReportSummaryResponse(
    int TotalScheduledMinutes,
    int TotalWorkedMinutes,
    int TotalOvertimeMinutes,
    int PresentDays,
    int TotalDays,
    double AttendancePercentage);

/// <summary>Personal attendance report and calendar heatmap returned by GET /api/v2/attendance/my-report.</summary>
public sealed record AttendanceReportResponse(
    string Mode,
    string StartDate,
    string EndDate,
    AttendanceReportSummaryResponse Summary,
    IReadOnlyList<AttendanceDailyRowResponse> DailyRows,
    IReadOnlyList<AttendanceHeatmapDayResponse> HeatmapDays);

/// <summary>Individual member status row for supervisor today-presence view.</summary>
public sealed record AttendanceMemberStatusResponse(
    string UserId,
    string FullName,
    string Role,
    string Status,
    DateTimeOffset? EntryTime,
    DateTimeOffset? ExitTime,
    int? WorkedMinutes);

/// <summary>Today's crew presence summary returned by GET /api/v2/attendance/supervisor/today.</summary>
public sealed record SupervisorTodayAttendanceResponse(
    int SiteId,
    string? SiteName,
    string Date,
    int PresentCount,
    int CheckedOutCount,
    int TotalAssignedCount,
    IReadOnlyList<AttendanceMemberStatusResponse> Members);

/// <summary>Site attendance aggregate item for manager/admin overviews.</summary>
public sealed record SiteAttendanceSummaryItemResponse(
    int SiteId,
    string SiteName,
    string Location,
    int PresentCount,
    int CheckedOutCount,
    int TotalAssignedCount);

/// <summary>Role-grouped attendance breakdown for a single site.</summary>
public sealed record RolePresenceCountResponse(
    int PresentCount,
    int TotalCount);

/// <summary>Manager drill-down for a specific site returned by GET /api/v2/attendance/manager/sites/{siteId}.</summary>
public sealed record ManagerSiteAttendanceDetailResponse(
    int SiteId,
    string SiteName,
    string Date,
    RolePresenceCountResponse Supervisors,
    RolePresenceCountResponse Employees);

/// <summary>Single-query admin attendance overview returned by GET /api/v2/attendance/admin/summary.</summary>
public sealed record AdminAttendanceSummaryResponse(
    string Date,
    int TotalSites,
    int TotalAssignedUsers,
    int TotalPresentUsers,
    IReadOnlyList<SiteAttendanceSummaryItemResponse> Sites);

/// <summary>Detailed user row for GET /api/v2/attendance/sites/{siteId}/daily-details.</summary>
public sealed record SiteDailyUserAttendanceResponse(
    string UserId,
    string FullName,
    string Role,
    string Status,
    DateTimeOffset? EntryTime,
    DateTimeOffset? ExitTime,
    int ScheduledMinutes,
    int WorkedMinutes,
    double AttendancePercentage);

/// <summary>Detailed daily site attendance list returned by GET /api/v2/attendance/sites/{siteId}/daily-details.</summary>
public sealed record SiteDailyAttendanceResponse(
    int SiteId,
    string SiteName,
    string Date,
    int ScheduledMinutes,
    IReadOnlyList<SiteDailyUserAttendanceResponse> Users);
