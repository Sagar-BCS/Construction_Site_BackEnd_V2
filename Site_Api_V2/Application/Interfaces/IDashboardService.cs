using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Provides role-adaptive dashboard summaries, shift schedules, and persisted shift presets.</summary>
public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<WorkScheduleItemResponse>>> GetScheduleAsync(
        string userId,
        string role,
        int? siteId,
        int days,
        CancellationToken cancellationToken = default);

    Task<Result<WorkScheduleItemResponse>> CreateScheduleAsync(
        string userId,
        string role,
        CreateWorkScheduleRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SchedulePresetResponse>> GetSchedulePresetsAsync(
        string userId,
        int? siteId,
        CancellationToken cancellationToken = default);

    Task<Result<SchedulePresetResponse>> CreateSchedulePresetAsync(
        string userId,
        CreateSchedulePresetRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<SchedulePresetResponse>> UpdateSchedulePresetAsync(
        int presetId,
        string userId,
        string role,
        UpdateSchedulePresetRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteSchedulePresetAsync(
        int presetId,
        string userId,
        string role,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SchedulePresetResponse>> ResetSchedulePresetsAsync(
        string userId,
        int? siteId,
        CancellationToken cancellationToken = default);
}
