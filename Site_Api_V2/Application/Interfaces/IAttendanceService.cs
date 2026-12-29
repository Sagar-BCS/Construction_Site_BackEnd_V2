using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Handles employee clock-in/out, personal reports with heatmap data, and supervisor/manager/admin attendance summaries.</summary>
public interface IAttendanceService
{
    Task<Result<AttendanceClockResponse>> ClockAsync(
        string userId,
        string role,
        ClockAttendanceRequest? request,
        CancellationToken cancellationToken = default);

    Task<Result<AttendanceReportResponse>> GetMyReportAsync(
        string userId,
        string role,
        string mode,
        string? startDate,
        string? endDate,
        int? year,
        int? month,
        CancellationToken cancellationToken = default);

    Task<Result<SupervisorTodayAttendanceResponse>> GetSupervisorTodayAsync(
        string userId,
        string role,
        int? siteId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SiteAttendanceSummaryItemResponse>> GetManagerSitesAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default);

    Task<Result<ManagerSiteAttendanceDetailResponse>> GetManagerSiteDetailAsync(
        string userId,
        string role,
        int siteId,
        CancellationToken cancellationToken = default);

    Task<Result<AdminAttendanceSummaryResponse>> GetAdminSummaryAsync(
        string? date,
        CancellationToken cancellationToken = default);

    Task<Result<SiteDailyAttendanceResponse>> GetSiteDailyDetailsAsync(
        string userId,
        string role,
        int siteId,
        string? date,
        string? filterRole,
        CancellationToken cancellationToken = default);
}
