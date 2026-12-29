using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Implements attendance clock-in/out, SARGable reports + heatmap, and single-query team summaries.</summary>
public sealed class AttendanceService(AppDbContext dbContext) : IAttendanceService
{
    private const int DefaultShiftMinutes = 480;

    public async Task<Result<AttendanceClockResponse>> ClockAsync(
        string userId,
        string role,
        ClockAttendanceRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<AttendanceClockResponse>.Failure(
                new ApiError("auth.unauthorized", "User identity missing.", StatusCodes.Status401Unauthorized));
        }

        var action = request?.Action?.Trim();
        if (!string.IsNullOrEmpty(action) &&
            !string.Equals(action, "entry", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(action, "exit", StringComparison.OrdinalIgnoreCase))
        {
            return Result<AttendanceClockResponse>.Failure(
                new ApiError("attendance.invalid_action", "Action must be 'entry' or 'exit'.", StatusCodes.Status400BadRequest));
        }

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var nextDay = today.AddDays(1);

        var existing = await dbContext.AttendanceRecords
            .Include(a => a.Site)
            .FirstOrDefaultAsync(
                a => a.UserId == userId && a.AttendanceDate >= today && a.AttendanceDate < nextDay,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            if (string.Equals(action, "exit", StringComparison.OrdinalIgnoreCase))
            {
                return Result<AttendanceClockResponse>.Failure(
                    new ApiError("attendance.not_checked_in", "You must check in before you can check out.", StatusCodes.Status400BadRequest));
            }

            var siteResolution = await ResolveClockInSiteAsync(userId, role, request?.SiteId, cancellationToken).ConfigureAwait(false);
            if (!siteResolution.IsSuccess)
            {
                return Result<AttendanceClockResponse>.Failure(siteResolution.Error!);
            }

            var targetSite = siteResolution.Value!;
            var notes = string.IsNullOrWhiteSpace(request?.Notes) ? null : request.Notes.Trim();

            var record = new AttendanceRecord
            {
                UserId = userId,
                SiteId = targetSite.SiteId,
                AttendanceDate = today,
                EntryTime = now,
                ExitTime = null,
                Status = "Checked In",
                WorkedMinutes = null,
                Notes = notes,
                CreatedAt = now
            };

            dbContext.AttendanceRecords.Add(record);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return Result<AttendanceClockResponse>.Success(
                new AttendanceClockResponse(
                    record.Status,
                    record.AttendanceId,
                    FormatDate(record.AttendanceDate),
                    ToUtcOffset(record.EntryTime),
                    null,
                    null,
                    targetSite.SiteId,
                    targetSite.SiteName,
                    record.Notes));
        }

        if (existing.ExitTime.HasValue)
        {
            return Result<AttendanceClockResponse>.Failure(
                new ApiError("attendance.already_checked_out", "You have already checked out today.", StatusCodes.Status409Conflict));
        }

        if (string.Equals(action, "entry", StringComparison.OrdinalIgnoreCase))
        {
            return Result<AttendanceClockResponse>.Failure(
                new ApiError("attendance.already_checked_in", "You have already checked in today.", StatusCodes.Status409Conflict));
        }

        var entryUtc = DateTime.SpecifyKind(existing.EntryTime, DateTimeKind.Utc);
        var workedMinutes = Math.Max(0, (int)Math.Round((now - entryUtc).TotalMinutes));

        existing.ExitTime = now;
        existing.Status = "Checked Out";
        existing.WorkedMinutes = workedMinutes;
        existing.UpdatedAt = now;
        if (!string.IsNullOrWhiteSpace(request?.Notes))
        {
            existing.Notes = request.Notes.Trim();
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<AttendanceClockResponse>.Success(
            new AttendanceClockResponse(
                existing.Status,
                existing.AttendanceId,
                FormatDate(existing.AttendanceDate),
                ToUtcOffset(existing.EntryTime),
                ToUtcOffset(existing.ExitTime.Value),
                existing.WorkedMinutes,
                existing.SiteId,
                existing.Site.SiteName,
                existing.Notes));
    }

    public async Task<Result<AttendanceReportResponse>> GetMyReportAsync(
        string userId,
        string role,
        string mode,
        string? startDate,
        string? endDate,
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var normalizedMode = string.IsNullOrWhiteSpace(mode) ? "monthly" : mode.Trim().ToLowerInvariant();

        DateOnly rangeStart;
        DateOnly rangeEndInclusive;

        switch (normalizedMode)
        {
            case "daily":
            {
                if (!string.IsNullOrWhiteSpace(startDate))
                {
                    if (!TryParseDate(startDate, out var parsed))
                    {
                        return Result<AttendanceReportResponse>.Failure(
                            new ApiError("attendance.invalid_date", "startDate must be yyyy-MM-dd.", StatusCodes.Status400BadRequest));
                    }

                    rangeStart = parsed;
                }
                else
                {
                    rangeStart = today;
                }

                rangeEndInclusive = rangeStart;
                break;
            }
            case "monthly":
            {
                var targetYear = year ?? today.Year;
                var targetMonth = month ?? today.Month;
                if (targetYear is < 2000 or > 2100 || targetMonth is < 1 or > 12)
                {
                    return Result<AttendanceReportResponse>.Failure(
                        new ApiError("attendance.invalid_month", "year must be 2000-2100 and month must be 1-12.", StatusCodes.Status400BadRequest));
                }

                rangeStart = new DateOnly(targetYear, targetMonth, 1);
                rangeEndInclusive = rangeStart.AddMonths(1).AddDays(-1);
                break;
            }
            case "range":
            {
                if (!string.IsNullOrWhiteSpace(startDate))
                {
                    if (!TryParseDate(startDate, out rangeStart))
                    {
                        return Result<AttendanceReportResponse>.Failure(
                            new ApiError("attendance.invalid_date", "startDate must be yyyy-MM-dd.", StatusCodes.Status400BadRequest));
                    }
                }
                else
                {
                    rangeStart = today.AddDays(-29);
                }

                if (!string.IsNullOrWhiteSpace(endDate))
                {
                    if (!TryParseDate(endDate, out rangeEndInclusive))
                    {
                        return Result<AttendanceReportResponse>.Failure(
                            new ApiError("attendance.invalid_date", "endDate must be yyyy-MM-dd.", StatusCodes.Status400BadRequest));
                    }
                }
                else
                {
                    rangeEndInclusive = today;
                }

                if (rangeEndInclusive < rangeStart)
                {
                    return Result<AttendanceReportResponse>.Failure(
                        new ApiError("attendance.invalid_range", "endDate must not be earlier than startDate.", StatusCodes.Status400BadRequest));
                }

                if (rangeEndInclusive.DayNumber - rangeStart.DayNumber > 366)
                {
                    return Result<AttendanceReportResponse>.Failure(
                        new ApiError("attendance.range_too_large", "Date range cannot exceed 366 days.", StatusCodes.Status400BadRequest));
                }

                break;
            }
            default:
                return Result<AttendanceReportResponse>.Failure(
                    new ApiError("attendance.invalid_mode", "mode must be 'daily', 'monthly', or 'range'.", StatusCodes.Status400BadRequest));
        }

        var rangeEndExclusive = rangeEndInclusive.AddDays(1);

        // Strictly SARGable date-range predicate (>= start && < endExclusive)
        var records = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(ar => ar.UserId == userId &&
                         ar.AttendanceDate >= rangeStart &&
                         ar.AttendanceDate < rangeEndExclusive)
            .OrderBy(ar => ar.AttendanceDate)
            .Select(ar => new
            {
                ar.AttendanceDate,
                ar.SiteId,
                ar.EntryTime,
                ar.ExitTime,
                ar.Status,
                ar.WorkedMinutes
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var siteId = records.FirstOrDefault()?.SiteId
                     ?? await ResolvePrimarySiteIdAsync(userId, role, cancellationToken).ConfigureAwait(false);

        var schedulesByDate = new Dictionary<DateOnly, int>();
        if (siteId.HasValue)
        {
            var schedules = await dbContext.WorkSchedules
                .AsNoTracking()
                .Where(ws => ws.SiteId == siteId.Value &&
                             ws.ScheduleDate >= rangeStart &&
                             ws.ScheduleDate < rangeEndExclusive)
                .Select(ws => new { ws.ScheduleDate, ws.StartTime, ws.EndTime })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var ws in schedules)
            {
                var mins = Math.Max(0, (int)Math.Round((ws.EndTime - ws.StartTime).TotalMinutes));
                schedulesByDate[ws.ScheduleDate] = mins;
            }
        }

        var recordByDate = records.ToDictionary(r => r.AttendanceDate);
        var nowUtc = DateTime.UtcNow;

        var dailyRows = new List<AttendanceDailyRowResponse>();
        var heatmapDays = new List<AttendanceHeatmapDayResponse>();

        for (var day = rangeStart; day <= rangeEndInclusive; day = day.AddDays(1))
        {
            var scheduledMinutes = schedulesByDate.GetValueOrDefault(day, 0);
            recordByDate.TryGetValue(day, out var rec);

            var workedMinutes = 0;
            string status;
            DateTimeOffset? entryOffset = null;
            DateTimeOffset? exitOffset = null;

            if (rec is not null)
            {
                entryOffset = ToUtcOffset(rec.EntryTime);
                if (rec.ExitTime.HasValue)
                {
                    exitOffset = ToUtcOffset(rec.ExitTime.Value);
                    workedMinutes = rec.WorkedMinutes ?? Math.Max(
                        0,
                        (int)Math.Round((DateTime.SpecifyKind(rec.ExitTime.Value, DateTimeKind.Utc) - DateTime.SpecifyKind(rec.EntryTime, DateTimeKind.Utc)).TotalMinutes));
                    status = rec.Status;
                }
                else
                {
                    workedMinutes = day == today
                        ? Math.Max(0, (int)Math.Round((nowUtc - DateTime.SpecifyKind(rec.EntryTime, DateTimeKind.Utc)).TotalMinutes))
                        : 0;
                    status = rec.Status;
                }
            }
            else
            {
                status = day > today ? "Unmarked" : "Absent";
            }

            var targetMinutes = scheduledMinutes > 0 ? scheduledMinutes : DefaultShiftMinutes;
            var overtimeMinutes = workedMinutes > targetMinutes ? workedMinutes - targetMinutes : 0;
            var completionPct = scheduledMinutes > 0
                ? Math.Round((double)workedMinutes / scheduledMinutes * 100.0, 1)
                : (rec is not null ? Math.Round((double)workedMinutes / DefaultShiftMinutes * 100.0, 1) : 0.0);

            var dateStr = FormatDate(day);
            dailyRows.Add(new AttendanceDailyRowResponse(
                dateStr,
                status,
                entryOffset,
                exitOffset,
                scheduledMinutes,
                workedMinutes,
                overtimeMinutes,
                completionPct));

            heatmapDays.Add(new AttendanceHeatmapDayResponse(
                dateStr,
                status,
                workedMinutes,
                scheduledMinutes,
                ComputeHeatmapIntensity(rec is not null, rec?.ExitTime.HasValue == true, workedMinutes, targetMinutes)));
        }

        var totalScheduled = dailyRows.Sum(d => d.ScheduledMinutes);
        var totalWorked = dailyRows.Sum(d => d.WorkedMinutes);
        var totalOvertime = dailyRows.Sum(d => d.OvertimeMinutes);
        var presentDays = records.Count;
        var aggregatePct = totalScheduled > 0
            ? Math.Round((double)totalWorked / totalScheduled * 100.0, 1)
            : 0.0;

        var summary = new AttendanceReportSummaryResponse(
            totalScheduled,
            totalWorked,
            totalOvertime,
            presentDays,
            dailyRows.Count,
            aggregatePct);

        return Result<AttendanceReportResponse>.Success(
            new AttendanceReportResponse(
                normalizedMode,
                FormatDate(rangeStart),
                FormatDate(rangeEndInclusive),
                summary,
                dailyRows,
                heatmapDays));
    }

    public async Task<Result<SupervisorTodayAttendanceResponse>> GetSupervisorTodayAsync(
        string userId,
        string role,
        int? siteId,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var nextDay = today.AddDays(1);

        int? targetSiteId = siteId;
        if (targetSiteId.HasValue)
        {
            var siteExists = await dbContext.ConstructionSites
                .AsNoTracking()
                .AnyAsync(s => s.SiteId == targetSiteId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (!siteExists)
            {
                return Result<SupervisorTodayAttendanceResponse>.Failure(
                    new ApiError("sites.not_found", $"Site {targetSiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }

            if (!IsAdminRole(role) && !await HasSiteAccessAsync(userId, role, targetSiteId.Value, cancellationToken).ConfigureAwait(false))
            {
                return Result<SupervisorTodayAttendanceResponse>.Failure(
                    new ApiError("attendance.site_forbidden", "You are not assigned to this site.", StatusCodes.Status403Forbidden));
            }
        }
        else
        {
            targetSiteId = await ResolvePrimarySiteIdAsync(userId, role, cancellationToken).ConfigureAwait(false);
        }

        if (!targetSiteId.HasValue)
        {
            return Result<SupervisorTodayAttendanceResponse>.Success(
                new SupervisorTodayAttendanceResponse(0, null, FormatDate(today), 0, 0, 0, []));
        }

        var siteName = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.SiteId == targetSiteId.Value)
            .Select(s => s.SiteName)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var assignedEmployees = await dbContext.UserSiteAssignments
            .AsNoTracking()
            .Where(ua => ua.SiteId == targetSiteId.Value &&
                         ua.User.Status == "Active" &&
                         ua.User.Role == nameof(UserRole.Employee))
            .OrderBy(ua => ua.User.FullName)
            .Select(ua => new { ua.UserId, ua.User.FullName, ua.User.Role })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var todayRecords = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(ar => ar.SiteId == targetSiteId.Value &&
                         ar.AttendanceDate >= today &&
                         ar.AttendanceDate < nextDay)
            .Select(ar => new { ar.UserId, ar.Status, ar.EntryTime, ar.ExitTime, ar.WorkedMinutes })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var recordMap = todayRecords.ToDictionary(r => r.UserId, StringComparer.Ordinal);
        var members = assignedEmployees
            .Select(emp =>
            {
                recordMap.TryGetValue(emp.UserId, out var rec);
                return new AttendanceMemberStatusResponse(
                    emp.UserId,
                    emp.FullName,
                    emp.Role,
                    rec?.Status ?? "Absent",
                    rec is not null ? ToUtcOffset(rec.EntryTime) : null,
                    rec?.ExitTime is not null ? ToUtcOffset(rec.ExitTime.Value) : null,
                    rec?.WorkedMinutes);
            })
            .ToList();

        var presentCount = members.Count(m => m.EntryTime.HasValue);
        var checkedOutCount = members.Count(m => m.ExitTime.HasValue);

        return Result<SupervisorTodayAttendanceResponse>.Success(
            new SupervisorTodayAttendanceResponse(
                targetSiteId.Value,
                siteName,
                FormatDate(today),
                presentCount,
                checkedOutCount,
                members.Count,
                members));
    }

    public async Task<IReadOnlyList<SiteAttendanceSummaryItemResponse>> GetManagerSitesAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var nextDay = today.AddDays(1);

        var query = dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.IsActive);

        if (!IsAdminRole(role))
        {
            query = query.Where(s => s.UserAssignments.Any(ua => ua.UserId == userId));
        }

        return await query
            .OrderBy(s => s.SiteName)
            .ThenBy(s => s.SiteId)
            .Select(s => new SiteAttendanceSummaryItemResponse(
                s.SiteId,
                s.SiteName,
                s.Location,
                s.AttendanceRecords.Count(ar => ar.AttendanceDate >= today && ar.AttendanceDate < nextDay),
                s.AttendanceRecords.Count(ar => ar.AttendanceDate >= today && ar.AttendanceDate < nextDay && ar.ExitTime != null),
                s.UserAssignments.Count))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Result<ManagerSiteAttendanceDetailResponse>> GetManagerSiteDetailAsync(
        string userId,
        string role,
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var site = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.SiteId == siteId)
            .Select(s => new { s.SiteId, s.SiteName })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<ManagerSiteAttendanceDetailResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!IsAdminRole(role) && !await HasSiteAccessAsync(userId, role, siteId, cancellationToken).ConfigureAwait(false))
        {
            return Result<ManagerSiteAttendanceDetailResponse>.Failure(
                new ApiError("attendance.site_forbidden", "You are not assigned to manage this site.", StatusCodes.Status403Forbidden));
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var nextDay = today.AddDays(1);

        var assignedUsers = await dbContext.UserSiteAssignments
            .AsNoTracking()
            .Where(ua => ua.SiteId == siteId && ua.User.Status == "Active")
            .Select(ua => new { ua.UserId, ua.User.Role })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var presentUserIds = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(ar => ar.SiteId == siteId && ar.AttendanceDate >= today && ar.AttendanceDate < nextDay)
            .Select(ar => ar.UserId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var presentSet = presentUserIds.ToHashSet(StringComparer.Ordinal);

        var supervisorsTotal = assignedUsers.Count(u => string.Equals(u.Role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase));
        var supervisorsPresent = assignedUsers.Count(u =>
            string.Equals(u.Role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase) &&
            presentSet.Contains(u.UserId));

        var employeesTotal = assignedUsers.Count(u => string.Equals(u.Role, nameof(UserRole.Employee), StringComparison.OrdinalIgnoreCase));
        var employeesPresent = assignedUsers.Count(u =>
            string.Equals(u.Role, nameof(UserRole.Employee), StringComparison.OrdinalIgnoreCase) &&
            presentSet.Contains(u.UserId));

        return Result<ManagerSiteAttendanceDetailResponse>.Success(
            new ManagerSiteAttendanceDetailResponse(
                site.SiteId,
                site.SiteName,
                FormatDate(today),
                new RolePresenceCountResponse(supervisorsPresent, supervisorsTotal),
                new RolePresenceCountResponse(employeesPresent, employeesTotal)));
    }

    public async Task<Result<AdminAttendanceSummaryResponse>> GetAdminSummaryAsync(
        string? date,
        CancellationToken cancellationToken = default)
    {
        DateOnly targetDate;
        if (string.IsNullOrWhiteSpace(date))
        {
            targetDate = DateOnly.FromDateTime(DateTime.UtcNow);
        }
        else if (!TryParseDate(date, out targetDate))
        {
            return Result<AdminAttendanceSummaryResponse>.Failure(
                new ApiError("attendance.invalid_date", "date must be yyyy-MM-dd.", StatusCodes.Status400BadRequest));
        }

        var nextDate = targetDate.AddDays(1);

        // Single SQL aggregate query across all active sites (eliminates V1's 2N+1 loop)
        var sites = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.SiteName)
            .ThenBy(s => s.SiteId)
            .Select(s => new SiteAttendanceSummaryItemResponse(
                s.SiteId,
                s.SiteName,
                s.Location,
                s.AttendanceRecords.Count(ar => ar.AttendanceDate >= targetDate && ar.AttendanceDate < nextDate),
                s.AttendanceRecords.Count(ar => ar.AttendanceDate >= targetDate && ar.AttendanceDate < nextDate && ar.ExitTime != null),
                s.UserAssignments.Count))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<AdminAttendanceSummaryResponse>.Success(
            new AdminAttendanceSummaryResponse(
                FormatDate(targetDate),
                sites.Count,
                sites.Sum(s => s.TotalAssignedCount),
                sites.Sum(s => s.PresentCount),
                sites));
    }

    public async Task<Result<SiteDailyAttendanceResponse>> GetSiteDailyDetailsAsync(
        string userId,
        string role,
        int siteId,
        string? date,
        string? filterRole,
        CancellationToken cancellationToken = default)
    {
        DateOnly targetDate;
        if (string.IsNullOrWhiteSpace(date))
        {
            targetDate = DateOnly.FromDateTime(DateTime.UtcNow);
        }
        else if (!TryParseDate(date, out targetDate))
        {
            return Result<SiteDailyAttendanceResponse>.Failure(
                new ApiError("attendance.invalid_date", "date must be yyyy-MM-dd.", StatusCodes.Status400BadRequest));
        }

        var site = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.SiteId == siteId)
            .Select(s => new { s.SiteId, s.SiteName, s.SupervisorId })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<SiteDailyAttendanceResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!IsAdminRole(role) && !await HasSiteAccessAsync(userId, role, siteId, cancellationToken).ConfigureAwait(false))
        {
            return Result<SiteDailyAttendanceResponse>.Failure(
                new ApiError("attendance.site_forbidden", "You are not assigned to view this site.", StatusCodes.Status403Forbidden));
        }

        var nextDate = targetDate.AddDays(1);

        var schedule = await dbContext.WorkSchedules
            .AsNoTracking()
            .Where(ws => ws.SiteId == siteId && ws.ScheduleDate >= targetDate && ws.ScheduleDate < nextDate)
            .Select(ws => new { ws.StartTime, ws.EndTime })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var scheduledMinutes = schedule is not null
            ? Math.Max(0, (int)Math.Round((schedule.EndTime - schedule.StartTime).TotalMinutes))
            : DefaultShiftMinutes;

        var usersQuery = dbContext.UserSiteAssignments
            .AsNoTracking()
            .Where(ua => ua.SiteId == siteId && ua.User.Status == "Active");

        if (!string.IsNullOrWhiteSpace(filterRole))
        {
            var trimmedRole = filterRole.Trim();
            usersQuery = usersQuery.Where(ua => ua.User.Role == trimmedRole);
        }

        var assignedUsers = await usersQuery
            .Select(ua => new { ua.UserId, ua.User.FullName, ua.User.Role })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var attendanceRecords = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(ar => ar.SiteId == siteId && ar.AttendanceDate >= targetDate && ar.AttendanceDate < nextDate)
            .Select(ar => new { ar.UserId, ar.Status, ar.EntryTime, ar.ExitTime, ar.WorkedMinutes })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var recordMap = attendanceRecords.ToDictionary(r => r.UserId, StringComparer.Ordinal);
        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc);

        var userRows = assignedUsers
            .Select(u =>
            {
                recordMap.TryGetValue(u.UserId, out var rec);
                var workedMinutes = 0;
                if (rec is not null)
                {
                    workedMinutes = rec.WorkedMinutes
                        ?? (rec.ExitTime.HasValue
                            ? Math.Max(0, (int)Math.Round((DateTime.SpecifyKind(rec.ExitTime.Value, DateTimeKind.Utc) - DateTime.SpecifyKind(rec.EntryTime, DateTimeKind.Utc)).TotalMinutes))
                            : (targetDate == today
                                ? Math.Max(0, (int)Math.Round((nowUtc - DateTime.SpecifyKind(rec.EntryTime, DateTimeKind.Utc)).TotalMinutes))
                                : 0));
                }

                var pct = scheduledMinutes > 0
                    ? Math.Round((double)workedMinutes / scheduledMinutes * 100.0, 1)
                    : 0.0;

                return new SiteDailyUserAttendanceResponse(
                    u.UserId,
                    u.FullName,
                    u.Role,
                    rec?.Status ?? "Absent",
                    rec is not null ? ToUtcOffset(rec.EntryTime) : null,
                    rec?.ExitTime is not null ? ToUtcOffset(rec.ExitTime.Value) : null,
                    scheduledMinutes,
                    workedMinutes,
                    pct);
            })
            .OrderByDescending(u => u.EntryTime.HasValue)
            .ThenBy(u => u.FullName)
            .ToList();

        return Result<SiteDailyAttendanceResponse>.Success(
            new SiteDailyAttendanceResponse(
                site.SiteId,
                site.SiteName,
                FormatDate(targetDate),
                scheduledMinutes,
                userRows));
    }

    private async Task<Result<(int SiteId, string SiteName)>> ResolveClockInSiteAsync(
        string userId,
        string role,
        int? requestedSiteId,
        CancellationToken cancellationToken)
    {
        if (requestedSiteId.HasValue)
        {
            var site = await dbContext.ConstructionSites
                .AsNoTracking()
                .Where(s => s.SiteId == requestedSiteId.Value)
                .Select(s => new { s.SiteId, s.SiteName, s.IsActive })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (site is null)
            {
                return Result<(int, string)>.Failure(
                    new ApiError("sites.not_found", $"Site {requestedSiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }

            if (!site.IsActive)
            {
                return Result<(int, string)>.Failure(
                    new ApiError("attendance.site_inactive", "Cannot check in to an inactive site.", StatusCodes.Status400BadRequest));
            }

            if (!IsAdminRole(role) && !await HasSiteAccessAsync(userId, role, site.SiteId, cancellationToken).ConfigureAwait(false))
            {
                return Result<(int, string)>.Failure(
                    new ApiError("attendance.site_forbidden", "You are not assigned to this site.", StatusCodes.Status403Forbidden));
            }

            return Result<(int, string)>.Success((site.SiteId, site.SiteName));
        }

        var primarySite = await FindAssignedSitesQuery(userId, role)
            .Select(s => new { s.SiteId, s.SiteName })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (primarySite is null)
        {
            return Result<(int, string)>.Failure(
                new ApiError("attendance.no_assigned_site", "Cannot record attendance: you are not assigned to an active site.", StatusCodes.Status400BadRequest));
        }

        return Result<(int, string)>.Success((primarySite.SiteId, primarySite.SiteName));
    }

    private IQueryable<ConstructionSite> FindAssignedSitesQuery(string userId, string role)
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

    private async Task<int?> ResolvePrimarySiteIdAsync(string userId, string role, CancellationToken cancellationToken) =>
        await FindAssignedSitesQuery(userId, role)
            .Select(s => (int?)s.SiteId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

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

    private static int ComputeHeatmapIntensity(bool hasRecord, bool hasExited, int workedMinutes, int targetMinutes)
    {
        if (!hasRecord)
        {
            return 0;
        }

        if (!hasExited && workedMinutes <= 0)
        {
            return 1;
        }

        var ratio = targetMinutes > 0 ? (double)workedMinutes / targetMinutes : 0.0;
        return ratio switch
        {
            < 0.50 => 1,
            < 0.85 => 2,
            <= 1.05 => 3,
            _ => 4
        };
    }

    private static bool IsAdminRole(string role) =>
        string.Equals(role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);

    private static bool TryParseDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));
}
