using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Implements construction site CRUD and assignment business rules.</summary>
public sealed partial class SitesService(AppDbContext dbContext) : ISitesService
{
    public async Task<PagedResult<SiteListItemResponse>> GetSitesAsync(
        int page,
        int pageSize,
        bool? isActive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.ConstructionSites.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.SiteName.Contains(term) || s.Location.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.SiteName)
            .ThenBy(s => s.SiteId)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(s => new
            {
                s.SiteId,
                s.SiteName,
                s.Location,
                s.SupervisorId,
                SupervisorName = s.Supervisor != null ? s.Supervisor.FullName : null,
                Manager = s.UserAssignments
                    .Where(ua => ua.User.Role == nameof(UserRole.Manager))
                    .Select(ua => new { ua.UserId, ua.User.FullName })
                    .FirstOrDefault(),
                AssignedUserCount = s.UserAssignments.Count,
                AssignedWorkerCount = s.WorkerAssignments.Count,
                s.IsActive,
                s.CreatedTime
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows
            .Select(r => new SiteListItemResponse(
                r.SiteId,
                r.SiteName,
                r.Location,
                r.SupervisorId,
                r.SupervisorName,
                r.Manager?.UserId,
                r.Manager?.FullName,
                r.AssignedUserCount,
                r.AssignedWorkerCount,
                r.IsActive,
                ToUtcOffset(r.CreatedTime)))
            .ToList();

        return new PagedResult<SiteListItemResponse>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    public async Task<IReadOnlyList<AssignedSiteResponse>> GetMyAssignedSitesAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(role))
        {
            return [];
        }

        var query = dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.IsActive);

        if (string.Equals(role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase))
        {
            // Global visibility across active sites.
        }
        else if (string.Equals(role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s =>
                s.SupervisorId == userId ||
                s.UserAssignments.Any(ua => ua.UserId == userId));
        }
        else
        {
            query = query.Where(s => s.UserAssignments.Any(ua => ua.UserId == userId));
        }

        return await query
            .OrderBy(s => s.SiteName)
            .ThenBy(s => s.SiteId)
            .Select(s => new AssignedSiteResponse(s.SiteId, s.SiteName, s.Location, s.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Result<SiteDetailResponse>> GetSiteByIdAsync(
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var row = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.SiteId == siteId)
            .Select(s => new
            {
                s.SiteId,
                s.SiteName,
                s.Location,
                s.GoogleMapsUrl,
                s.Latitude,
                s.Longitude,
                s.Description,
                s.SupervisorId,
                SupervisorName = s.Supervisor != null ? s.Supervisor.FullName : null,
                Manager = s.UserAssignments
                    .Where(ua => ua.User.Role == nameof(UserRole.Manager))
                    .Select(ua => new { ua.UserId, ua.User.FullName })
                    .FirstOrDefault(),
                s.IsActive,
                s.CreatedTime,
                s.ModifiedDate
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return Result<SiteDetailResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        return Result<SiteDetailResponse>.Success(
            new SiteDetailResponse(
                row.SiteId,
                row.SiteName,
                row.Location,
                row.GoogleMapsUrl,
                row.Latitude,
                row.Longitude,
                row.Description,
                row.SupervisorId,
                row.SupervisorName,
                row.Manager?.UserId,
                row.Manager?.FullName,
                row.IsActive,
                ToUtcOffset(row.CreatedTime),
                row.ModifiedDate.HasValue ? ToUtcOffset(row.ModifiedDate.Value) : null));
    }

    public async Task<Result<SiteDetailResponse>> CreateSiteAsync(
        CreateSiteRequest request,
        string createdByUserId,
        CancellationToken cancellationToken = default)
    {
        var urlValidation = ValidateGoogleMapsUrl(request.GoogleMapsUrl);
        if (!urlValidation.IsSuccess)
        {
            return Result<SiteDetailResponse>.Failure(urlValidation.Error!);
        }

        var supervisorId = NormalizeOptionalId(request.SupervisorId);
        if (supervisorId is not null)
        {
            var supCheck = await ValidateSupervisorAsync(supervisorId, cancellationToken).ConfigureAwait(false);
            if (!supCheck.IsSuccess)
            {
                return Result<SiteDetailResponse>.Failure(supCheck.Error!);
            }
        }

        var (lat, lon) = ResolveCoordinates(request.GoogleMapsUrl, request.Latitude, request.Longitude);
        var now = DateTime.UtcNow;

        var site = new ConstructionSite
        {
            SiteName = request.SiteName.Trim(),
            Location = request.Location.Trim(),
            GoogleMapsUrl = string.IsNullOrWhiteSpace(request.GoogleMapsUrl) ? null : request.GoogleMapsUrl.Trim(),
            Latitude = lat,
            Longitude = lon,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            SupervisorId = supervisorId,
            CreatedBy = createdByUserId,
            CreatedTime = now,
            IsActive = true
        };

        dbContext.ConstructionSites.Add(site);

        if (supervisorId is not null)
        {
            await TransferSupervisorExclusiveAsync(supervisorId, excludeSiteId: null, cancellationToken).ConfigureAwait(false);
            site.UserAssignments.Add(new UserSiteAssignment
            {
                UserId = supervisorId,
                Site = site,
                AssignedOn = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetSiteByIdAsync(site.SiteId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<SiteDetailResponse>> UpdateSiteAsync(
        int siteId,
        UpdateSiteRequest request,
        string modifiedByUserId,
        CancellationToken cancellationToken = default)
    {
        var site = await dbContext.ConstructionSites
            .Include(s => s.UserAssignments)
            .FirstOrDefaultAsync(s => s.SiteId == siteId, cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<SiteDetailResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        var urlValidation = ValidateGoogleMapsUrl(request.GoogleMapsUrl);
        if (!urlValidation.IsSuccess)
        {
            return Result<SiteDetailResponse>.Failure(urlValidation.Error!);
        }

        var newSupervisorId = NormalizeOptionalId(request.SupervisorId);
        if (newSupervisorId is not null)
        {
            var supCheck = await ValidateSupervisorAsync(newSupervisorId, cancellationToken).ConfigureAwait(false);
            if (!supCheck.IsSuccess)
            {
                return Result<SiteDetailResponse>.Failure(supCheck.Error!);
            }
        }

        var (lat, lon) = ResolveCoordinates(request.GoogleMapsUrl, request.Latitude, request.Longitude);
        var now = DateTime.UtcNow;

        var oldSupervisorId = site.SupervisorId;
        if (!string.Equals(oldSupervisorId, newSupervisorId, StringComparison.Ordinal))
        {
            if (oldSupervisorId is not null)
            {
                var oldAssignment = site.UserAssignments.FirstOrDefault(ua => ua.UserId == oldSupervisorId);
                if (oldAssignment is not null)
                {
                    dbContext.UserSiteAssignments.Remove(oldAssignment);
                }
            }

            if (newSupervisorId is not null)
            {
                await TransferSupervisorExclusiveAsync(newSupervisorId, excludeSiteId: siteId, cancellationToken).ConfigureAwait(false);
                if (!site.UserAssignments.Any(ua => ua.UserId == newSupervisorId))
                {
                    site.UserAssignments.Add(new UserSiteAssignment
                    {
                        UserId = newSupervisorId,
                        SiteId = siteId,
                        AssignedOn = now
                    });
                }
            }
        }

        site.SiteName = request.SiteName.Trim();
        site.Location = request.Location.Trim();
        site.GoogleMapsUrl = string.IsNullOrWhiteSpace(request.GoogleMapsUrl) ? null : request.GoogleMapsUrl.Trim();
        site.Latitude = lat;
        site.Longitude = lon;
        site.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        site.SupervisorId = newSupervisorId;
        site.ModifiedBy = modifiedByUserId;
        site.ModifiedDate = now;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetSiteByIdAsync(siteId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<SiteDetailResponse>> UpdateSiteStatusAsync(
        int siteId,
        bool? isActive,
        string modifiedByUserId,
        CancellationToken cancellationToken = default)
    {
        var site = await dbContext.ConstructionSites
            .FirstOrDefaultAsync(s => s.SiteId == siteId, cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<SiteDetailResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        site.IsActive = isActive ?? !site.IsActive;
        site.ModifiedBy = modifiedByUserId;
        site.ModifiedDate = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetSiteByIdAsync(siteId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<SiteUserAssignmentsResponse>> GetSiteUsersAsync(
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var siteExists = await dbContext.ConstructionSites
            .AsNoTracking()
            .AnyAsync(s => s.SiteId == siteId, cancellationToken)
            .ConfigureAwait(false);

        if (!siteExists)
        {
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        var activeUsers = await dbContext.UserDetails
            .AsNoTracking()
            .Where(u => u.Status == "Active" &&
                        (u.Role == nameof(UserRole.Manager) ||
                         u.Role == nameof(UserRole.Supervisor) ||
                         u.Role == nameof(UserRole.Employee)))
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Role,
                Sites = u.SiteAssignments.Select(sa => new
                {
                    sa.SiteId,
                    sa.Site.SiteName
                }).ToList()
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var assignedUsers = new List<SiteAssignedUserResponse>();
        var availableUsers = new List<SiteAssignedUserResponse>();

        foreach (var user in activeUsers)
        {
            var siteNames = user.Sites.Select(s => s.SiteName).OrderBy(n => n).ToList();
            var dto = new SiteAssignedUserResponse(
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                siteNames.FirstOrDefault(),
                siteNames);

            if (user.Sites.Any(s => s.SiteId == siteId))
            {
                assignedUsers.Add(dto);
            }
            else if (string.Equals(user.Role, nameof(UserRole.Manager), StringComparison.OrdinalIgnoreCase) ||
                     user.Sites.Count == 0)
            {
                // Managers are always available (can oversee multiple sites);
                // Supervisors/Employees are shown when unassigned.
                availableUsers.Add(dto);
            }
        }

        return Result<SiteUserAssignmentsResponse>.Success(
            new SiteUserAssignmentsResponse(
                siteId,
                assignedUsers.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToList(),
                availableUsers.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToList()));
    }

    public async Task<Result<SiteUserAssignmentsResponse>> UpdateSiteUsersAsync(
        int siteId,
        UpdateSiteUsersRequest request,
        CancellationToken cancellationToken = default)
    {
        var site = await dbContext.ConstructionSites
            .Include(s => s.UserAssignments)
            .FirstOrDefaultAsync(s => s.SiteId == siteId, cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        var requestedIds = request.UserIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var requestedUsers = requestedIds.Count == 0
            ? []
            : await dbContext.UserDetails
                .Include(u => u.SiteAssignments)
                .Where(u => requestedIds.Contains(u.Id))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        if (requestedUsers.Count != requestedIds.Count)
        {
            var foundSet = requestedUsers.Select(u => u.Id).ToHashSet(StringComparer.Ordinal);
            var missing = requestedIds.Where(id => !foundSet.Contains(id));
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError(
                    "sites.invalid_users",
                    $"Unknown user ID(s): {string.Join(", ", missing)}.",
                    StatusCodes.Status400BadRequest));
        }

        var inactiveUser = requestedUsers.FirstOrDefault(u => !string.Equals(u.Status, "Active", StringComparison.OrdinalIgnoreCase));
        if (inactiveUser is not null)
        {
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError(
                    "sites.inactive_user",
                    $"User '{inactiveUser.FullName}' is not active and cannot be assigned.",
                    StatusCodes.Status400BadRequest));
        }

        var globalRoleUser = requestedUsers.FirstOrDefault(u =>
            string.Equals(u.Role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase));
        if (globalRoleUser is not null)
        {
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError(
                    "sites.invalid_assignment_role",
                    $"User '{globalRoleUser.FullName}' has role '{globalRoleUser.Role}' and cannot be site-assigned.",
                    StatusCodes.Status400BadRequest));
        }

        var supervisors = requestedUsers
            .Where(u => string.Equals(u.Role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (supervisors.Count > 1)
        {
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError(
                    "sites.supervisor_limit_exceeded",
                    "A site can only have one supervisor.",
                    StatusCodes.Status409Conflict));
        }

        var managers = requestedUsers
            .Where(u => string.Equals(u.Role, nameof(UserRole.Manager), StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (managers.Count > 1)
        {
            return Result<SiteUserAssignmentsResponse>.Failure(
                new ApiError(
                    "sites.manager_limit_exceeded",
                    "A site can only have one manager.",
                    StatusCodes.Status409Conflict));
        }

        var requestedSet = requestedIds.ToHashSet(StringComparer.Ordinal);
        var toRemove = site.UserAssignments
            .Where(ua => !requestedSet.Contains(ua.UserId))
            .ToList();

        if (toRemove.Count > 0)
        {
            dbContext.UserSiteAssignments.RemoveRange(toRemove);
        }

        var existingOnSite = site.UserAssignments
            .Select(ua => ua.UserId)
            .ToHashSet(StringComparer.Ordinal);

        var now = DateTime.UtcNow;

        foreach (var user in requestedUsers)
        {
            var isExclusiveRole =
                string.Equals(user.Role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(user.Role, nameof(UserRole.Employee), StringComparison.OrdinalIgnoreCase);

            if (isExclusiveRole)
            {
                var otherAssignments = user.SiteAssignments
                    .Where(sa => sa.SiteId != siteId)
                    .ToList();
                if (otherAssignments.Count > 0)
                {
                    dbContext.UserSiteAssignments.RemoveRange(otherAssignments);
                }

                if (string.Equals(user.Role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
                {
                    var oldSupervisedSites = await dbContext.ConstructionSites
                        .Where(s => s.SiteId != siteId && s.SupervisorId == user.Id)
                        .ToListAsync(cancellationToken)
                        .ConfigureAwait(false);

                    foreach (var oldSite in oldSupervisedSites)
                    {
                        oldSite.SupervisorId = null;
                    }
                }
            }

            if (!existingOnSite.Contains(user.Id))
            {
                site.UserAssignments.Add(new UserSiteAssignment
                {
                    UserId = user.Id,
                    SiteId = siteId,
                    AssignedOn = now
                });
            }
        }

        site.SupervisorId = supervisors.FirstOrDefault()?.Id;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetSiteUsersAsync(siteId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<SiteWorkerAssignmentsResponse>> GetSiteWorkersAsync(
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var siteExists = await dbContext.ConstructionSites
            .AsNoTracking()
            .AnyAsync(s => s.SiteId == siteId, cancellationToken)
            .ConfigureAwait(false);

        if (!siteExists)
        {
            return Result<SiteWorkerAssignmentsResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        var assignedIds = await dbContext.WorkerSiteAssignments
            .AsNoTracking()
            .Where(wsa => wsa.SiteId == siteId)
            .OrderBy(wsa => wsa.WorkerId)
            .Select(wsa => wsa.WorkerId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var assignedSet = assignedIds.ToHashSet();

        var activeWorkers = await dbContext.Workers
            .AsNoTracking()
            .Where(w => w.IsActive)
            .OrderBy(w => w.Name)
            .ThenBy(w => w.WorkerId)
            .Select(w => new
            {
                w.WorkerId,
                w.Name,
                w.WorkerCategory,
                SubcategoryName = w.Subcategory != null ? w.Subcategory.SubcategoryName : null
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var assignedWorkers = new List<SiteWorkerSummaryResponse>();
        var availableWorkers = new List<SiteWorkerSummaryResponse>();

        foreach (var w in activeWorkers)
        {
            var summary = new SiteWorkerSummaryResponse(
                w.WorkerId,
                w.Name,
                w.WorkerCategory.ToString(),
                w.SubcategoryName);

            if (assignedSet.Contains(w.WorkerId))
            {
                assignedWorkers.Add(summary);
            }
            else
            {
                availableWorkers.Add(summary);
            }
        }

        return Result<SiteWorkerAssignmentsResponse>.Success(
            new SiteWorkerAssignmentsResponse(siteId, assignedIds, assignedWorkers, availableWorkers));
    }

    public async Task<Result<SiteWorkerAssignmentsResponse>> UpdateSiteWorkersAsync(
        int siteId,
        UpdateSiteWorkersRequest request,
        CancellationToken cancellationToken = default)
    {
        var siteExists = await dbContext.ConstructionSites
            .AsNoTracking()
            .AnyAsync(s => s.SiteId == siteId, cancellationToken)
            .ConfigureAwait(false);

        if (!siteExists)
        {
            return Result<SiteWorkerAssignmentsResponse>.Failure(
                new ApiError("sites.not_found", $"Site {siteId} was not found.", StatusCodes.Status404NotFound));
        }

        if (request.WorkerIds.Any(id => id <= 0))
        {
            return Result<SiteWorkerAssignmentsResponse>.Failure(
                new ApiError("sites.invalid_worker_id", "All worker IDs must be positive integers.", StatusCodes.Status400BadRequest));
        }

        var targetIds = request.WorkerIds.Distinct().ToHashSet();

        if (targetIds.Count > 0)
        {
            var validWorkerCount = await dbContext.Workers
                .AsNoTracking()
                .CountAsync(w => targetIds.Contains(w.WorkerId) && w.IsActive, cancellationToken)
                .ConfigureAwait(false);

            if (validWorkerCount != targetIds.Count)
            {
                return Result<SiteWorkerAssignmentsResponse>.Failure(
                    new ApiError("sites.invalid_workers", "One or more worker IDs do not exist or are inactive.", StatusCodes.Status400BadRequest));
            }
        }

        var existingAssignments = await dbContext.WorkerSiteAssignments
            .Where(wsa => wsa.SiteId == siteId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var toRemove = existingAssignments
            .Where(ea => !targetIds.Contains(ea.WorkerId))
            .ToList();
        if (toRemove.Count > 0)
        {
            dbContext.WorkerSiteAssignments.RemoveRange(toRemove);
        }

        var existingIds = existingAssignments.Select(ea => ea.WorkerId).ToHashSet();
        var now = DateTime.UtcNow;

        var toAdd = targetIds
            .Where(id => !existingIds.Contains(id))
            .Select(id => new WorkerSiteAssignment
            {
                WorkerId = id,
                SiteId = siteId,
                AssignedOn = now
            })
            .ToList();

        if (toAdd.Count > 0)
        {
            await dbContext.WorkerSiteAssignments.AddRangeAsync(toAdd, cancellationToken).ConfigureAwait(false);
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetSiteWorkersAsync(siteId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Result> ValidateSupervisorAsync(string supervisorId, CancellationToken cancellationToken)
    {
        var supervisor = await dbContext.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == supervisorId)
            .Select(u => new { u.Id, u.Role, u.Status })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (supervisor is null)
        {
            return Result.Failure(
                new ApiError("sites.supervisor_not_found", $"Supervisor '{supervisorId}' was not found.", StatusCodes.Status400BadRequest));
        }

        if (!string.Equals(supervisor.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(
                new ApiError("sites.supervisor_inactive", $"Supervisor '{supervisorId}' is not active.", StatusCodes.Status400BadRequest));
        }

        if (!string.Equals(supervisor.Role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(
                new ApiError("sites.invalid_supervisor_role", $"User '{supervisorId}' must have role Supervisor.", StatusCodes.Status400BadRequest));
        }

        return Result.Success();
    }

    private async Task TransferSupervisorExclusiveAsync(
        string supervisorId,
        int? excludeSiteId,
        CancellationToken cancellationToken)
    {
        var existingSites = await dbContext.ConstructionSites
            .Where(s => s.SupervisorId == supervisorId && (!excludeSiteId.HasValue || s.SiteId != excludeSiteId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var oldSite in existingSites)
        {
            oldSite.SupervisorId = null;
        }

        var oldAssignments = await dbContext.UserSiteAssignments
            .Where(ua => ua.UserId == supervisorId && (!excludeSiteId.HasValue || ua.SiteId != excludeSiteId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (oldAssignments.Count > 0)
        {
            dbContext.UserSiteAssignments.RemoveRange(oldAssignments);
        }
    }

    private static Result ValidateGoogleMapsUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Result.Success();
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return Result.Failure(
                new ApiError("sites.invalid_maps_url", "GoogleMapsUrl must be a valid http or https URL.", StatusCodes.Status400BadRequest));
        }

        return Result.Success();
    }

    private static (decimal? Latitude, decimal? Longitude) ResolveCoordinates(
        string? googleMapsUrl,
        decimal? explicitLatitude,
        decimal? explicitLongitude)
    {
        if (explicitLatitude.HasValue && explicitLongitude.HasValue)
        {
            return (explicitLatitude, explicitLongitude);
        }

        if (string.IsNullOrWhiteSpace(googleMapsUrl))
        {
            return (explicitLatitude, explicitLongitude);
        }

        var match = MapsCoordinateRegex().Match(googleMapsUrl);
        if (match.Success &&
            decimal.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) &&
            decimal.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
        {
            return (explicitLatitude ?? lat, explicitLongitude ?? lon);
        }

        return (explicitLatitude, explicitLongitude);
    }

    private static string? NormalizeOptionalId(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : id.Trim();

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));

    [GeneratedRegex(@"@(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)", RegexOptions.None, matchTimeoutMilliseconds: 200)]
    private static partial Regex MapsCoordinateRegex();
}
