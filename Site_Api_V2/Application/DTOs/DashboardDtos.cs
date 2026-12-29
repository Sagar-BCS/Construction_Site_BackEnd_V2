using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Application.DTOs;

/// <summary>Authorized navigation menu item returned to the client shell.</summary>
public sealed record MenuItemResponse(
    int Id,
    string Title,
    string Route,
    string Icon,
    int DisplayOrder,
    string GroupName);

/// <summary>Ordered group of navigation menu items sharing a <see cref="GroupName"/>.</summary>
public sealed record MenuGroupResponse(
    string GroupName,
    int DisplayOrder,
    IReadOnlyList<MenuItemResponse> Items);

/// <summary>Primary assigned site info shown on Employee/Supervisor dashboards.</summary>
public sealed record DashboardSiteInfoResponse(
    int SiteId,
    string SiteName,
    string Location,
    string? SupervisorName,
    string? TodayWork,
    string? GoogleMapsUrl,
    int CrewCount);

/// <summary>Daily shift schedule entry for a construction site.</summary>
public sealed record WorkScheduleItemResponse(
    int ScheduleId,
    int SiteId,
    string ScheduleDate,
    string StartTime,
    string EndTime,
    string? CreatedBy,
    DateTimeOffset CreatedAt);

/// <summary>Today's live attendance summary shown on Dashboard.</summary>
public sealed record DashboardAttendancePlaceholderResponse(
    string Status,
    string Message,
    DateTimeOffset? EntryTime,
    DateTimeOffset? ExitTime,
    int? WorkedMinutes = null);

/// <summary>Per-site operational summary row for management dashboards.</summary>
public sealed record DashboardSiteSummaryItemResponse(
    int SiteId,
    string SiteName,
    string Location,
    string? SupervisorName,
    int CrewCount,
    WorkScheduleItemResponse? TodaySchedule,
    int TodayPresentUsersCount = 0,
    int TodayAssignedUsersCount = 0);

/// <summary>Management KPI overview shown for Manager/Admin/SuperAdmin dashboards.</summary>
public sealed record DashboardManagementOverviewResponse(
    int ActiveSitesCount,
    int TotalAssignedCrewCount,
    int ActiveMachinerySessionsCount,
    int PendingExpenseApprovalsCount,
    int PendingStockRequestsCount,
    IReadOnlyList<DashboardSiteSummaryItemResponse> SiteSummaries,
    int TodayPresentUsersCount = 0,
    int TodayAssignedUsersCount = 0);

/// <summary>Role-adaptive dashboard summary returned by GET /api/v2/dashboard/summary.</summary>
public sealed record DashboardSummaryResponse(
    string Role,
    bool IsManagementView,
    DashboardSiteInfoResponse? PrimarySite,
    IReadOnlyList<WorkScheduleItemResponse> ScheduleDays,
    DashboardAttendancePlaceholderResponse TodayAttendance,
    DashboardManagementOverviewResponse? ManagementOverview,
    DateTimeOffset GeneratedAt);

/// <summary>Payload for POST /api/v2/dashboard/schedule.</summary>
public sealed record CreateWorkScheduleRequest
{
    /// <summary>Optional target site ID (defaults to the caller's primary assigned site).</summary>
    public int? SiteId { get; init; }

    /// <summary>Schedule date in yyyy-MM-dd format.</summary>
    [Required, MaxLength(20)]
    public required string ScheduleDate { get; init; }

    /// <summary>Shift start time in HH:mm (or HH:mm:ss) format.</summary>
    [Required, MaxLength(20)]
    public required string StartTime { get; init; }

    /// <summary>Shift end time in HH:mm (or HH:mm:ss) format.</summary>
    [Required, MaxLength(20)]
    public required string EndTime { get; init; }
}

/// <summary>Work schedule shift preset DTO.</summary>
public sealed record SchedulePresetResponse(
    int PresetId,
    string Label,
    string StartTime,
    string EndTime,
    string? UserId,
    int? SiteId,
    bool IsDefault,
    int DisplayOrder);

/// <summary>Payload for POST /api/v2/dashboard/schedule-presets.</summary>
public sealed record CreateSchedulePresetRequest
{
    [Required, MaxLength(30)]
    public required string Label { get; init; }

    [Required, MaxLength(20)]
    public required string StartTime { get; init; }

    [Required, MaxLength(20)]
    public required string EndTime { get; init; }

    public int? SiteId { get; init; }
}

/// <summary>Payload for PUT /api/v2/dashboard/schedule-presets/{id}.</summary>
public sealed record UpdateSchedulePresetRequest
{
    [Required, MaxLength(30)]
    public required string Label { get; init; }

    [Required, MaxLength(20)]
    public required string StartTime { get; init; }

    [Required, MaxLength(20)]
    public required string EndTime { get; init; }

    public int? SiteId { get; init; }
}
