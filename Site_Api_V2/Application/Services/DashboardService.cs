using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Implements role-adaptive dashboard summaries, shift schedules, and SQL-backed shift presets.</summary>
public sealed class DashboardService(AppDbContext dbContext) : IDashboardService
{
    private static readonly (string Label, TimeOnly Start, TimeOnly End, int Order)[] DefaultPresetSpecs =
    [
        ("Whole Day", new TimeOnly(8, 0), new TimeOnly(17, 0), 1),
        ("Morning", new TimeOnly(8, 0), new TimeOnly(12, 0), 2),
        ("Afternoon", new TimeOnly(13, 0), new TimeOnly(17, 0), 3),
        ("Evening", new TimeOnly(17, 0), new TimeOnly(21, 0), 4)
    ];

    public async Task<DashboardSummaryResponse> GetSummaryAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var nextDay = today.AddDays(1);

        var todayRecord = string.IsNullOrWhiteSpace(userId)
            ? null
            : await dbContext.AttendanceRecords
                .AsNoTracking()
                .Where(ar => ar.UserId == userId &&
                             ar.AttendanceDate >= today &&
                             ar.AttendanceDate < nextDay)
                .Select(ar => new { ar.Status, ar.EntryTime, ar.ExitTime, ar.WorkedMinutes })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

        var todayAttendance = todayRecord is null
            ? new DashboardAttendancePlaceholderResponse(
                "NotMarked",
                "You have not checked in today.",
                null,
                null,
                null)
            : new DashboardAttendancePlaceholderResponse(
                todayRecord.Status,
                todayRecord.ExitTime.HasValue ? "Checked out for today." : "Currently checked in.",
                ToUtcOffset(todayRecord.EntryTime),
                todayRecord.ExitTime.HasValue ? ToUtcOffset(todayRecord.ExitTime.Value) : null,
                todayRecord.WorkedMinutes);

        var isManagementView = IsManagementRole(role);

        if (isManagementView)
        {
            var isGlobalAdmin = IsAdminRole(role);
            var sitesQuery = dbContext.ConstructionSites
                .AsNoTracking()
                .Where(s => s.IsActive);

            if (!isGlobalAdmin)
            {
                sitesQuery = sitesQuery.Where(s => s.UserAssignments.Any(ua => ua.UserId == userId));
            }

            var siteSummaries = await sitesQuery
                .OrderBy(s => s.SiteName)
                .ThenBy(s => s.SiteId)
                .Select(s => new
                {
                    s.SiteId,
                    s.SiteName,
                    s.Location,
                    SupervisorName = s.Supervisor != null ? s.Supervisor.FullName : null,
                    CrewCount = s.WorkerAssignments.Count,
                    TodayPresentUsersCount = s.AttendanceRecords.Count(ar => ar.AttendanceDate >= today && ar.AttendanceDate < nextDay),
                    TodayAssignedUsersCount = s.UserAssignments.Count,
                    TodaySchedule = s.WorkSchedules
                        .Where(ws => ws.ScheduleDate == today)
                        .Select(ws => new
                        {
                            ws.ScheduleId,
                            ws.SiteId,
                            ws.ScheduleDate,
                            ws.StartTime,
                            ws.EndTime,
                            ws.CreatedBy,
                            ws.CreatedAt
                        })
                        .FirstOrDefault()
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var summaryRows = siteSummaries
                .Select(s => new DashboardSiteSummaryItemResponse(
                    s.SiteId,
                    s.SiteName,
                    s.Location,
                    s.SupervisorName,
                    s.CrewCount,
                    s.TodaySchedule is null
                        ? null
                        : new WorkScheduleItemResponse(
                            s.TodaySchedule.ScheduleId,
                            s.TodaySchedule.SiteId,
                            FormatDate(s.TodaySchedule.ScheduleDate),
                            FormatTime(s.TodaySchedule.StartTime),
                            FormatTime(s.TodaySchedule.EndTime),
                            s.TodaySchedule.CreatedBy,
                            ToUtcOffset(s.TodaySchedule.CreatedAt)),
                    s.TodayPresentUsersCount,
                    s.TodayAssignedUsersCount))
                .ToList();

            var activeMachinerySessionsQuery = dbContext.MachineryLogSessions
                .AsNoTracking()
                .Where(ls => ls.LogStatus == MachineryLogStatus.Working && ls.EndTime == null);

            if (!isGlobalAdmin)
            {
                activeMachinerySessionsQuery = activeMachinerySessionsQuery.Where(ls =>
                    dbContext.UserSiteAssignments.Any(ua => ua.UserId == userId && ua.SiteId == ls.SiteId));
            }

            var activeMachinerySessionsCount = await activeMachinerySessionsQuery
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);

            var managementOverview = new DashboardManagementOverviewResponse(
                summaryRows.Count,
                summaryRows.Sum(s => s.CrewCount),
                activeMachinerySessionsCount,
                PendingExpenseApprovalsCount: 0,
                PendingStockRequestsCount: 0,
                summaryRows,
                summaryRows.Sum(s => s.TodayPresentUsersCount),
                summaryRows.Sum(s => s.TodayAssignedUsersCount));

            return new DashboardSummaryResponse(
                role,
                true,
                null,
                [],
                todayAttendance,
                managementOverview,
                DateTimeOffset.UtcNow);
        }

        // Field view (Employee / Supervisor)
        var primarySite = await FindPrimaryAssignedSiteQuery(userId, role)
            .Select(s => new DashboardSiteInfoResponse(
                s.SiteId,
                s.SiteName,
                s.Location,
                s.Supervisor != null ? s.Supervisor.FullName : null,
                s.Description,
                s.GoogleMapsUrl,
                s.WorkerAssignments.Count))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyList<WorkScheduleItemResponse> scheduleDays = [];
        if (primarySite is not null)
        {
            var endDateExclusive = today.AddDays(3);
            var schedules = await dbContext.WorkSchedules
                .AsNoTracking()
                .Where(ws => ws.SiteId == primarySite.SiteId &&
                             ws.ScheduleDate >= today &&
                             ws.ScheduleDate < endDateExclusive)
                .OrderBy(ws => ws.ScheduleDate)
                .Select(ws => new
                {
                    ws.ScheduleId,
                    ws.SiteId,
                    ws.ScheduleDate,
                    ws.StartTime,
                    ws.EndTime,
                    ws.CreatedBy,
                    ws.CreatedAt
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            scheduleDays = schedules
                .Select(ws => new WorkScheduleItemResponse(
                    ws.ScheduleId,
                    ws.SiteId,
                    FormatDate(ws.ScheduleDate),
                    FormatTime(ws.StartTime),
                    FormatTime(ws.EndTime),
                    ws.CreatedBy,
                    ToUtcOffset(ws.CreatedAt)))
                .ToList();
        }

        return new DashboardSummaryResponse(
            role,
            false,
            primarySite,
            scheduleDays,
            todayAttendance,
            null,
            DateTimeOffset.UtcNow);
    }

    public async Task<Result<IReadOnlyList<WorkScheduleItemResponse>>> GetScheduleAsync(
        string userId,
        string role,
        int? siteId,
        int days,
        CancellationToken cancellationToken = default)
    {
        var clampedDays = days is < 1 or > 14 ? 3 : days;
        int? targetSiteId = siteId;

        if (targetSiteId.HasValue)
        {
            var siteExists = await dbContext.ConstructionSites
                .AsNoTracking()
                .AnyAsync(s => s.SiteId == targetSiteId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (!siteExists)
            {
                return Result<IReadOnlyList<WorkScheduleItemResponse>>.Failure(
                    new ApiError("sites.not_found", $"Site {targetSiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }

            if (!IsAdminRole(role) && !await HasSiteAccessAsync(userId, role, targetSiteId.Value, cancellationToken).ConfigureAwait(false))
            {
                return Result<IReadOnlyList<WorkScheduleItemResponse>>.Failure(
                    new ApiError("dashboard.site_forbidden", "You are not assigned to this site.", StatusCodes.Status403Forbidden));
            }
        }
        else
        {
            targetSiteId = await ResolveDefaultSiteIdAsync(userId, role, cancellationToken).ConfigureAwait(false);
            if (!targetSiteId.HasValue)
            {
                return Result<IReadOnlyList<WorkScheduleItemResponse>>.Success([]);
            }
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var endDateExclusive = today.AddDays(clampedDays);

        var rows = await dbContext.WorkSchedules
            .AsNoTracking()
            .Where(ws => ws.SiteId == targetSiteId.Value &&
                         ws.ScheduleDate >= today &&
                         ws.ScheduleDate < endDateExclusive)
            .OrderBy(ws => ws.ScheduleDate)
            .Select(ws => new
            {
                ws.ScheduleId,
                ws.SiteId,
                ws.ScheduleDate,
                ws.StartTime,
                ws.EndTime,
                ws.CreatedBy,
                ws.CreatedAt
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows
            .Select(ws => new WorkScheduleItemResponse(
                ws.ScheduleId,
                ws.SiteId,
                FormatDate(ws.ScheduleDate),
                FormatTime(ws.StartTime),
                FormatTime(ws.EndTime),
                ws.CreatedBy,
                ToUtcOffset(ws.CreatedAt)))
            .ToList();

        return Result<IReadOnlyList<WorkScheduleItemResponse>>.Success(items);
    }

    public async Task<Result<WorkScheduleItemResponse>> CreateScheduleAsync(
        string userId,
        string role,
        CreateWorkScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseDate(request.ScheduleDate, out var scheduleDate))
        {
            return Result<WorkScheduleItemResponse>.Failure(
                new ApiError("dashboard.invalid_date", "ScheduleDate must be a valid yyyy-MM-dd date.", StatusCodes.Status400BadRequest));
        }

        if (!TryParseTime(request.StartTime, out var startTime) ||
            !TryParseTime(request.EndTime, out var endTime) ||
            endTime <= startTime)
        {
            return Result<WorkScheduleItemResponse>.Failure(
                new ApiError("dashboard.invalid_shift_time", "EndTime must be later than StartTime (HH:mm).", StatusCodes.Status400BadRequest));
        }

        int targetSiteId;
        if (request.SiteId.HasValue)
        {
            var siteExists = await dbContext.ConstructionSites
                .AsNoTracking()
                .AnyAsync(s => s.SiteId == request.SiteId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (!siteExists)
            {
                return Result<WorkScheduleItemResponse>.Failure(
                    new ApiError("sites.not_found", $"Site {request.SiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }

            if (!IsAdminRole(role) && !await HasSiteAccessAsync(userId, role, request.SiteId.Value, cancellationToken).ConfigureAwait(false))
            {
                return Result<WorkScheduleItemResponse>.Failure(
                    new ApiError("dashboard.site_forbidden", "You are not assigned to this site.", StatusCodes.Status403Forbidden));
            }

            targetSiteId = request.SiteId.Value;
        }
        else
        {
            var resolved = await ResolveDefaultSiteIdAsync(userId, role, cancellationToken).ConfigureAwait(false);
            if (!resolved.HasValue)
            {
                return Result<WorkScheduleItemResponse>.Failure(
                    new ApiError("dashboard.no_assigned_site", "No assigned site found; specify siteId explicitly.", StatusCodes.Status400BadRequest));
            }

            targetSiteId = resolved.Value;
        }

        var duplicateExists = await dbContext.WorkSchedules
            .AsNoTracking()
            .AnyAsync(ws => ws.SiteId == targetSiteId && ws.ScheduleDate == scheduleDate, cancellationToken)
            .ConfigureAwait(false);

        if (duplicateExists)
        {
            return Result<WorkScheduleItemResponse>.Failure(
                new ApiError(
                    "dashboard.schedule_conflict",
                    $"A schedule already exists for {FormatDate(scheduleDate)}.",
                    StatusCodes.Status409Conflict));
        }

        var entity = new WorkSchedule
        {
            SiteId = targetSiteId,
            ScheduleDate = scheduleDate,
            StartTime = startTime,
            EndTime = endTime,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.WorkSchedules.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<WorkScheduleItemResponse>.Success(
            new WorkScheduleItemResponse(
                entity.ScheduleId,
                entity.SiteId,
                FormatDate(entity.ScheduleDate),
                FormatTime(entity.StartTime),
                FormatTime(entity.EndTime),
                entity.CreatedBy,
                ToUtcOffset(entity.CreatedAt)));
    }

    public async Task<IReadOnlyList<SchedulePresetResponse>> GetSchedulePresetsAsync(
        string userId,
        int? siteId,
        CancellationToken cancellationToken = default)
    {
        await EnsureDefaultPresetsExistAsync(cancellationToken).ConfigureAwait(false);

        var rows = await dbContext.WorkSchedulePresets
            .AsNoTracking()
            .Where(p =>
                (p.UserId == null && (p.SiteId == null || (siteId.HasValue && p.SiteId == siteId.Value))) ||
                (p.UserId == userId && (p.SiteId == null || (siteId.HasValue && p.SiteId == siteId.Value))))
            .OrderBy(p => p.IsDefault ? 0 : 1)
            .ThenBy(p => p.DisplayOrder)
            .ThenBy(p => p.PresetId)
            .Select(p => new
            {
                p.PresetId,
                p.Label,
                p.StartTime,
                p.EndTime,
                p.UserId,
                p.SiteId,
                p.IsDefault,
                p.DisplayOrder
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows
            .Select(p => new SchedulePresetResponse(
                p.PresetId,
                p.Label,
                FormatTime(p.StartTime),
                FormatTime(p.EndTime),
                p.UserId,
                p.SiteId,
                p.IsDefault,
                p.DisplayOrder))
            .ToList();
    }

    public async Task<Result<SchedulePresetResponse>> CreateSchedulePresetAsync(
        string userId,
        CreateSchedulePresetRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseTime(request.StartTime, out var startTime) ||
            !TryParseTime(request.EndTime, out var endTime) ||
            endTime <= startTime)
        {
            return Result<SchedulePresetResponse>.Failure(
                new ApiError("dashboard.invalid_shift_time", "EndTime must be later than StartTime (HH:mm).", StatusCodes.Status400BadRequest));
        }

        if (request.SiteId.HasValue)
        {
            var siteExists = await dbContext.ConstructionSites
                .AsNoTracking()
                .AnyAsync(s => s.SiteId == request.SiteId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (!siteExists)
            {
                return Result<SchedulePresetResponse>.Failure(
                    new ApiError("sites.not_found", $"Site {request.SiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }
        }

        var maxOrder = await dbContext.WorkSchedulePresets
            .AsNoTracking()
            .Where(p => p.UserId == userId || p.UserId == null)
            .Select(p => (int?)p.DisplayOrder)
            .MaxAsync(cancellationToken)
            .ConfigureAwait(false) ?? 0;

        var entity = new WorkSchedulePreset
        {
            Label = request.Label.Trim(),
            StartTime = startTime,
            EndTime = endTime,
            UserId = userId,
            SiteId = request.SiteId,
            IsDefault = false,
            DisplayOrder = maxOrder + 1,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.WorkSchedulePresets.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<SchedulePresetResponse>.Success(ToPresetDto(entity));
    }

    public async Task<Result<SchedulePresetResponse>> UpdateSchedulePresetAsync(
        int presetId,
        string userId,
        string role,
        UpdateSchedulePresetRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseTime(request.StartTime, out var startTime) ||
            !TryParseTime(request.EndTime, out var endTime) ||
            endTime <= startTime)
        {
            return Result<SchedulePresetResponse>.Failure(
                new ApiError("dashboard.invalid_shift_time", "EndTime must be later than StartTime (HH:mm).", StatusCodes.Status400BadRequest));
        }

        var preset = await dbContext.WorkSchedulePresets
            .FirstOrDefaultAsync(p => p.PresetId == presetId, cancellationToken)
            .ConfigureAwait(false);

        if (preset is null)
        {
            return Result<SchedulePresetResponse>.Failure(
                new ApiError("dashboard.preset_not_found", $"Schedule preset {presetId} was not found.", StatusCodes.Status404NotFound));
        }

        var canEdit = string.Equals(preset.UserId, userId, StringComparison.Ordinal) ||
                      (preset.UserId is null && IsAdminRole(role));
        if (!canEdit)
        {
            return Result<SchedulePresetResponse>.Failure(
                new ApiError("dashboard.preset_forbidden", "You do not have permission to modify this preset.", StatusCodes.Status403Forbidden));
        }

        if (request.SiteId.HasValue)
        {
            var siteExists = await dbContext.ConstructionSites
                .AsNoTracking()
                .AnyAsync(s => s.SiteId == request.SiteId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (!siteExists)
            {
                return Result<SchedulePresetResponse>.Failure(
                    new ApiError("sites.not_found", $"Site {request.SiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }
        }

        preset.Label = request.Label.Trim();
        preset.StartTime = startTime;
        preset.EndTime = endTime;
        preset.SiteId = request.SiteId;
        preset.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<SchedulePresetResponse>.Success(ToPresetDto(preset));
    }

    public async Task<Result> DeleteSchedulePresetAsync(
        int presetId,
        string userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var preset = await dbContext.WorkSchedulePresets
            .FirstOrDefaultAsync(p => p.PresetId == presetId, cancellationToken)
            .ConfigureAwait(false);

        if (preset is null)
        {
            return Result.Failure(
                new ApiError("dashboard.preset_not_found", $"Schedule preset {presetId} was not found.", StatusCodes.Status404NotFound));
        }

        if (preset.IsDefault)
        {
            return Result.Failure(
                new ApiError(
                    "dashboard.preset_default_protected",
                    "Default shift presets cannot be deleted. Use reset to restore defaults.",
                    StatusCodes.Status409Conflict));
        }

        var canDelete = string.Equals(preset.UserId, userId, StringComparison.Ordinal) || IsAdminRole(role);
        if (!canDelete)
        {
            return Result.Failure(
                new ApiError("dashboard.preset_forbidden", "You do not have permission to delete this preset.", StatusCodes.Status403Forbidden));
        }

        dbContext.WorkSchedulePresets.Remove(preset);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }

    public async Task<IReadOnlyList<SchedulePresetResponse>> ResetSchedulePresetsAsync(
        string userId,
        int? siteId,
        CancellationToken cancellationToken = default)
    {
        var customPresets = await dbContext.WorkSchedulePresets
            .Where(p => p.UserId == userId && !p.IsDefault && (!siteId.HasValue || p.SiteId == siteId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (customPresets.Count > 0)
        {
            dbContext.WorkSchedulePresets.RemoveRange(customPresets);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        await RestoreGlobalDefaultPresetsAsync(cancellationToken).ConfigureAwait(false);

        return await GetSchedulePresetsAsync(userId, siteId, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureDefaultPresetsExistAsync(CancellationToken cancellationToken)
    {
        var hasDefaults = await dbContext.WorkSchedulePresets
            .AsNoTracking()
            .AnyAsync(p => p.IsDefault && p.UserId == null && p.SiteId == null, cancellationToken)
            .ConfigureAwait(false);

        if (hasDefaults)
        {
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var spec in DefaultPresetSpecs)
        {
            dbContext.WorkSchedulePresets.Add(new WorkSchedulePreset
            {
                Label = spec.Label,
                StartTime = spec.Start,
                EndTime = spec.End,
                UserId = null,
                SiteId = null,
                IsDefault = true,
                DisplayOrder = spec.Order,
                CreatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task RestoreGlobalDefaultPresetsAsync(CancellationToken cancellationToken)
    {
        var existingDefaults = await dbContext.WorkSchedulePresets
            .Where(p => p.IsDefault && p.UserId == null && p.SiteId == null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var now = DateTime.UtcNow;
        foreach (var spec in DefaultPresetSpecs)
        {
            var match = existingDefaults.FirstOrDefault(p =>
                string.Equals(p.Label, spec.Label, StringComparison.OrdinalIgnoreCase) ||
                p.DisplayOrder == spec.Order);

            if (match is null)
            {
                dbContext.WorkSchedulePresets.Add(new WorkSchedulePreset
                {
                    Label = spec.Label,
                    StartTime = spec.Start,
                    EndTime = spec.End,
                    UserId = null,
                    SiteId = null,
                    IsDefault = true,
                    DisplayOrder = spec.Order,
                    CreatedAt = now
                });
            }
            else
            {
                match.Label = spec.Label;
                match.StartTime = spec.Start;
                match.EndTime = spec.End;
                match.DisplayOrder = spec.Order;
                match.UpdatedAt = now;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private IQueryable<ConstructionSite> FindPrimaryAssignedSiteQuery(string userId, string role)
    {
        var activeSites = dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.IsActive);

        if (string.Equals(role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
        {
            return activeSites
                .Where(s => s.SupervisorId == userId || s.UserAssignments.Any(ua => ua.UserId == userId))
                .OrderBy(s => s.SiteId);
        }

        return activeSites
            .Where(s => s.UserAssignments.Any(ua => ua.UserId == userId))
            .OrderBy(s => s.SiteId);
    }

    private async Task<int?> ResolveDefaultSiteIdAsync(
        string userId,
        string role,
        CancellationToken cancellationToken)
    {
        if (IsAdminRole(role))
        {
            return await dbContext.ConstructionSites
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.SiteId)
                .Select(s => (int?)s.SiteId)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        return await FindPrimaryAssignedSiteQuery(userId, role)
            .Select(s => (int?)s.SiteId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<bool> HasSiteAccessAsync(
        string userId,
        string role,
        int siteId,
        CancellationToken cancellationToken)
    {
        if (IsAdminRole(role))
        {
            return true;
        }

        if (string.Equals(role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
        {
            return await dbContext.ConstructionSites
                .AsNoTracking()
                .AnyAsync(
                    s => s.SiteId == siteId &&
                         (s.SupervisorId == userId || s.UserAssignments.Any(ua => ua.UserId == userId)),
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return await dbContext.UserSiteAssignments
            .AsNoTracking()
            .AnyAsync(ua => ua.SiteId == siteId && ua.UserId == userId, cancellationToken)
            .ConfigureAwait(false);
    }

    private static bool IsAdminRole(string role) =>
        string.Equals(role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);

    private static bool IsManagementRole(string role) =>
        IsAdminRole(role) ||
        string.Equals(role, nameof(UserRole.Manager), StringComparison.OrdinalIgnoreCase);

    private static bool TryParseDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static bool TryParseTime(string value, out TimeOnly time) =>
        TimeOnly.TryParseExact(
            value?.Trim(),
            ["HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time);

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));

    private static SchedulePresetResponse ToPresetDto(WorkSchedulePreset p) =>
        new(
            p.PresetId,
            p.Label,
            FormatTime(p.StartTime),
            FormatTime(p.EndTime),
            p.UserId,
            p.SiteId,
            p.IsDefault,
            p.DisplayOrder);
}
