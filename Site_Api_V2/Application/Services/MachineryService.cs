using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Implements machinery catalog, billing configuration, types CRUD, and authorized photo handling.</summary>
public sealed class MachineryService(
    AppDbContext dbContext,
    IFileStorageService fileStorageService) : IMachineryService
{
    public async Task<PagedResult<MachineryListItemResponse>> GetMachineryAsync(
        int page,
        int pageSize,
        bool? isActive,
        int? typeId,
        BillingMode? billingMode,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.Machinery.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(m => m.IsActive == isActive.Value);
        }

        if (typeId.HasValue)
        {
            query = query.Where(m => m.MachineryTypeId == typeId.Value);
        }

        if (billingMode.HasValue)
        {
            query = query.Where(m => m.BillingMode == billingMode.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m =>
                m.MachineryNumber.Contains(term) ||
                m.MachineryType.TypeName.Contains(term) ||
                (m.OwnerName != null && m.OwnerName.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderByDescending(m => m.IsActive)
            .ThenBy(m => m.MachineryNumber)
            .ThenBy(m => m.MachineryId)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(m => new
            {
                m.MachineryId,
                m.MachineryNumber,
                m.MachineryTypeId,
                MachineryTypeName = m.MachineryType.TypeName,
                m.OwnershipType,
                m.UsageType,
                m.BillingMode,
                m.BaseRate,
                m.DeductDiesel,
                m.Status,
                m.OwnerName,
                m.PhotoStorageKey,
                m.IsActive,
                m.CreatedAt
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows.Select(m => new MachineryListItemResponse(
            m.MachineryId,
            m.MachineryNumber,
            m.MachineryTypeId,
            m.MachineryTypeName,
            m.OwnershipType,
            m.UsageType,
            m.BillingMode,
            m.BaseRate,
            m.DeductDiesel,
            m.Status,
            m.OwnerName,
            !string.IsNullOrWhiteSpace(m.PhotoStorageKey),
            m.IsActive,
            ToUtcOffset(m.CreatedAt))).ToList();

        return new PagedResult<MachineryListItemResponse>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    public async Task<Result<MachineryDetailResponse>> GetMachineryByIdAsync(
        int machineryId,
        CancellationToken cancellationToken = default)
    {
        var m = await dbContext.Machinery
            .AsNoTracking()
            .Where(x => x.MachineryId == machineryId)
            .Select(x => new
            {
                x.MachineryId,
                x.MachineryNumber,
                x.MachineryTypeId,
                MachineryTypeName = x.MachineryType.TypeName,
                x.OwnershipType,
                x.UsageType,
                x.BillingMode,
                x.BaseRate,
                x.DeductDiesel,
                x.Status,
                x.EngineNumber,
                x.ChassisNumber,
                x.RCBookNumber,
                x.RegistrationDate,
                x.InsuranceExpiryDate,
                x.InsuranceProvider,
                x.PUCExpiryDate,
                x.TaxPaidTill,
                x.OwnerName,
                x.OwnerPhoneNumber,
                x.PhotoStorageKey,
                x.IsActive,
                x.CreatedAt,
                x.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (m is null)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        return Result<MachineryDetailResponse>.Success(new MachineryDetailResponse(
            m.MachineryId,
            m.MachineryNumber,
            m.MachineryTypeId,
            m.MachineryTypeName,
            m.OwnershipType,
            m.UsageType,
            m.BillingMode,
            m.BaseRate,
            m.DeductDiesel,
            m.Status,
            m.EngineNumber,
            m.ChassisNumber,
            m.RCBookNumber,
            FormatNullableDateOnly(m.RegistrationDate),
            FormatNullableDateOnly(m.InsuranceExpiryDate),
            m.InsuranceProvider,
            FormatNullableDateOnly(m.PUCExpiryDate),
            FormatNullableDateOnly(m.TaxPaidTill),
            m.OwnerName,
            m.OwnerPhoneNumber,
            !string.IsNullOrWhiteSpace(m.PhotoStorageKey),
            m.IsActive,
            ToUtcOffset(m.CreatedAt),
            m.UpdatedAt.HasValue ? ToUtcOffset(m.UpdatedAt.Value) : null));
    }

    public async Task<Result<MachineryDetailResponse>> CreateMachineryAsync(
        UpsertMachineryRequest request,
        CancellationToken cancellationToken = default)
    {
        var trimmedNumber = request.MachineryNumber.Trim();
        if (string.IsNullOrWhiteSpace(trimmedNumber))
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.invalid_number", "MachineryNumber is required.", StatusCodes.Status400BadRequest));
        }

        var lowerNumber = trimmedNumber.ToLowerInvariant();
        var duplicateNumber = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryNumber.ToLower() == lowerNumber, cancellationToken)
            .ConfigureAwait(false);

        if (duplicateNumber)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.duplicate_number", $"Machinery '{trimmedNumber}' already exists.", StatusCodes.Status409Conflict));
        }

        var typeExists = await dbContext.MachineryTypes
            .AsNoTracking()
            .AnyAsync(t => t.MachineryTypeId == request.MachineryTypeId && t.IsActive, cancellationToken)
            .ConfigureAwait(false);

        if (!typeExists)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.invalid_type", $"Active machinery type {request.MachineryTypeId} was not found.", StatusCodes.Status400BadRequest));
        }

        if (!TryParseOptionalDateOnly(request.RegistrationDate, out var regDate) ||
            !TryParseOptionalDateOnly(request.InsuranceExpiryDate, out var insDate) ||
            !TryParseOptionalDateOnly(request.PUCExpiryDate, out var pucDate) ||
            !TryParseOptionalDateOnly(request.TaxPaidTill, out var taxDate))
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.invalid_date", "Optional compliance dates must be valid yyyy-MM-dd dates.", StatusCodes.Status400BadRequest));
        }

        var entity = new Machinery
        {
            MachineryNumber = trimmedNumber,
            MachineryTypeId = request.MachineryTypeId,
            OwnershipType = request.OwnershipType,
            UsageType = request.UsageType,
            BillingMode = request.BillingMode,
            BaseRate = decimal.Round(request.BaseRate, 2),
            DeductDiesel = request.DeductDiesel,
            Status = NormalizeStatus(request.Status),
            IsActive = !string.Equals(request.Status?.Trim(), "Inactive", StringComparison.OrdinalIgnoreCase),
            CreatedAt = DateTime.UtcNow
        };

        ApplyOwnershipFields(entity, request, regDate, insDate, pucDate, taxDate);

        dbContext.Machinery.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetMachineryByIdAsync(entity.MachineryId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<MachineryDetailResponse>> UpdateMachineryAsync(
        int machineryId,
        UpsertMachineryRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Machinery
            .FirstOrDefaultAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        var trimmedNumber = request.MachineryNumber.Trim();
        var lowerNumber = trimmedNumber.ToLowerInvariant();
        var duplicateNumber = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryId != machineryId && m.MachineryNumber.ToLower() == lowerNumber, cancellationToken)
            .ConfigureAwait(false);

        if (duplicateNumber)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.duplicate_number", $"Another machine '{trimmedNumber}' already exists.", StatusCodes.Status409Conflict));
        }

        var typeExists = await dbContext.MachineryTypes
            .AsNoTracking()
            .AnyAsync(t => t.MachineryTypeId == request.MachineryTypeId, cancellationToken)
            .ConfigureAwait(false);

        if (!typeExists)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.invalid_type", $"Machinery type {request.MachineryTypeId} was not found.", StatusCodes.Status400BadRequest));
        }

        if (!TryParseOptionalDateOnly(request.RegistrationDate, out var regDate) ||
            !TryParseOptionalDateOnly(request.InsuranceExpiryDate, out var insDate) ||
            !TryParseOptionalDateOnly(request.PUCExpiryDate, out var pucDate) ||
            !TryParseOptionalDateOnly(request.TaxPaidTill, out var taxDate))
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.invalid_date", "Optional compliance dates must be valid yyyy-MM-dd dates.", StatusCodes.Status400BadRequest));
        }

        entity.MachineryNumber = trimmedNumber;
        entity.MachineryTypeId = request.MachineryTypeId;
        entity.OwnershipType = request.OwnershipType;
        entity.UsageType = request.UsageType;
        entity.BillingMode = request.BillingMode;
        entity.BaseRate = decimal.Round(request.BaseRate, 2);
        entity.DeductDiesel = request.DeductDiesel;
        entity.Status = NormalizeStatus(request.Status);
        entity.IsActive = !string.Equals(entity.Status, "Inactive", StringComparison.OrdinalIgnoreCase);
        entity.UpdatedAt = DateTime.UtcNow;

        ApplyOwnershipFields(entity, request, regDate, insDate, pucDate, taxDate);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetMachineryByIdAsync(machineryId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result> DeleteMachineryAsync(
        int machineryId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Machinery
            .FirstOrDefaultAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        entity.IsActive = false;
        entity.Status = "Inactive";
        entity.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result<MachineryDetailResponse>> UploadPhotoAsync(
        int machineryId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Machinery
            .FirstOrDefaultAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result<MachineryDetailResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        var stored = await fileStorageService.SaveAsync(file, "machinery-photos", cancellationToken).ConfigureAwait(false);
        var oldKey = entity.PhotoStorageKey;

        try
        {
            entity.PhotoStorageKey = stored.StorageKey;
            entity.PhotoContentType = stored.ContentType;
            entity.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            fileStorageService.DeleteIfExists(stored.StorageKey);
            throw;
        }

        fileStorageService.DeleteIfExists(oldKey);
        return await GetMachineryByIdAsync(machineryId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<StoredFileStreamResult>> GetPhotoAsync(
        int machineryId,
        CancellationToken cancellationToken = default)
    {
        var row = await dbContext.Machinery
            .AsNoTracking()
            .Where(m => m.MachineryId == machineryId)
            .Select(m => new { m.PhotoStorageKey, m.PhotoContentType })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        if (string.IsNullOrWhiteSpace(row.PhotoStorageKey))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.photo_not_found", "No photo has been uploaded for this machinery.", StatusCodes.Status404NotFound));
        }

        var safePath = fileStorageService.ResolveSafePath(row.PhotoStorageKey);
        if (!File.Exists(safePath))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.photo_not_found", "Machinery photo file was not found on storage.", StatusCodes.Status404NotFound));
        }

        var contentType = string.IsNullOrWhiteSpace(row.PhotoContentType)
            ? "image/png"
            : row.PhotoContentType;

        return Result<StoredFileStreamResult>.Success(
            new StoredFileStreamResult(safePath, contentType, Path.GetFileName(safePath)));
    }

    public async Task<IReadOnlyList<MachineryTypeResponse>> GetTypesAsync(
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.MachineryTypes.AsNoTracking();
        if (isActive.HasValue)
        {
            query = query.Where(t => t.IsActive == isActive.Value);
        }

        var rows = await query
            .OrderBy(t => t.TypeName)
            .ThenBy(t => t.MachineryTypeId)
            .Select(t => new
            {
                t.MachineryTypeId,
                t.TypeName,
                t.IsActive,
                MachineryCount = t.Machinery.Count,
                t.CreatedAt
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.Select(t => new MachineryTypeResponse(
            t.MachineryTypeId,
            t.TypeName,
            t.IsActive,
            t.MachineryCount,
            ToUtcOffset(t.CreatedAt))).ToList();
    }

    public async Task<Result<MachineryTypeResponse>> CreateTypeAsync(
        UpsertMachineryTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var trimmed = request.TypeName.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return Result<MachineryTypeResponse>.Failure(
                new ApiError("machinery.invalid_type_name", "TypeName is required.", StatusCodes.Status400BadRequest));
        }

        var lower = trimmed.ToLowerInvariant();
        var duplicate = await dbContext.MachineryTypes
            .AsNoTracking()
            .AnyAsync(t => t.TypeName.ToLower() == lower, cancellationToken)
            .ConfigureAwait(false);

        if (duplicate)
        {
            return Result<MachineryTypeResponse>.Failure(
                new ApiError("machinery.duplicate_type", $"Machinery type '{trimmed}' already exists.", StatusCodes.Status409Conflict));
        }

        var entity = new MachineryType
        {
            TypeName = trimmed,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.MachineryTypes.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<MachineryTypeResponse>.Success(
            new MachineryTypeResponse(
                entity.MachineryTypeId,
                entity.TypeName,
                entity.IsActive,
                0,
                ToUtcOffset(entity.CreatedAt)));
    }

    public async Task<Result<MachineryTypeResponse>> UpdateTypeAsync(
        int typeId,
        UpsertMachineryTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.MachineryTypes
            .Include(t => t.Machinery)
            .FirstOrDefaultAsync(t => t.MachineryTypeId == typeId, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result<MachineryTypeResponse>.Failure(
                new ApiError("machinery.type_not_found", $"Machinery type {typeId} was not found.", StatusCodes.Status404NotFound));
        }

        var trimmed = request.TypeName.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return Result<MachineryTypeResponse>.Failure(
                new ApiError("machinery.invalid_type_name", "TypeName is required.", StatusCodes.Status400BadRequest));
        }

        var lower = trimmed.ToLowerInvariant();
        var duplicate = await dbContext.MachineryTypes
            .AsNoTracking()
            .AnyAsync(t => t.MachineryTypeId != typeId && t.TypeName.ToLower() == lower, cancellationToken)
            .ConfigureAwait(false);

        if (duplicate)
        {
            return Result<MachineryTypeResponse>.Failure(
                new ApiError("machinery.duplicate_type", $"Another machinery type '{trimmed}' already exists.", StatusCodes.Status409Conflict));
        }

        entity.TypeName = trimmed;
        entity.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<MachineryTypeResponse>.Success(
            new MachineryTypeResponse(
                entity.MachineryTypeId,
                entity.TypeName,
                entity.IsActive,
                entity.Machinery.Count,
                ToUtcOffset(entity.CreatedAt)));
    }

    public async Task<Result> DeleteTypeAsync(
        int typeId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.MachineryTypes
            .FirstOrDefaultAsync(t => t.MachineryTypeId == typeId, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result.Failure(
                new ApiError("machinery.type_not_found", $"Machinery type {typeId} was not found.", StatusCodes.Status404NotFound));
        }

        var isReferenced = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryTypeId == typeId, cancellationToken)
            .ConfigureAwait(false);

        if (isReferenced)
        {
            return Result.Failure(
                new ApiError(
                    "machinery.type_in_use",
                    "Cannot delete machinery type because one or more machines reference it.",
                    StatusCodes.Status409Conflict));
        }

        dbContext.MachineryTypes.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result<MachineryInProgressResponse>> GetInProgressSessionAsync(
        int machineryId,
        CancellationToken cancellationToken = default)
    {
        var machineExists = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (!machineExists)
        {
            return Result<MachineryInProgressResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        var activeSession = await ProjectLogItems(
                dbContext.MachineryLogSessions
                    .AsNoTracking()
                    .Where(s => s.MachineryId == machineryId &&
                                s.LogStatus == MachineryLogStatus.Working &&
                                s.EndTime == null)
                    .OrderByDescending(s => s.SessionId))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<MachineryInProgressResponse>.Success(
            new MachineryInProgressResponse(activeSession is not null, activeSession));
    }

    public async Task<Result<IReadOnlyList<MachineryOperatorOptionResponse>>> GetOperatorsAsync(
        int machineryId,
        int? siteId,
        CancellationToken cancellationToken = default)
    {
        var machineExists = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (!machineExists)
        {
            return Result<IReadOnlyList<MachineryOperatorOptionResponse>>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        var recentOperators = await dbContext.MachineryLogSessions
            .AsNoTracking()
            .Where(s => s.MachineryId == machineryId && s.OperatorName != null && s.OperatorName != string.Empty)
            .OrderByDescending(s => s.SessionId)
            .Select(s => new { s.OperatorWorkerId, OperatorName = s.OperatorName! })
            .Take(50)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var workersQuery = dbContext.Workers
            .AsNoTracking()
            .Where(w => w.IsActive);

        if (siteId.HasValue)
        {
            workersQuery = workersQuery.Where(w => w.SiteAssignments.Any(sa => sa.SiteId == siteId.Value));
        }
        else
        {
            workersQuery = workersQuery.Where(w =>
                w.SiteAssignments.Any(sa =>
                    dbContext.MachineryLogSessions.Any(ls => ls.MachineryId == machineryId && ls.SiteId == sa.SiteId)));
        }

        var siteWorkers = await workersQuery
            .OrderBy(w => w.Name)
            .Select(w => new { w.WorkerId, w.Name })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var results = new List<MachineryOperatorOptionResponse>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var op in recentOperators)
        {
            var trimmed = op.OperatorName.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            var dedupKey = $"{op.OperatorWorkerId?.ToString(CultureInfo.InvariantCulture) ?? "none"}|{trimmed}";
            if (seen.Add(dedupKey))
            {
                results.Add(new MachineryOperatorOptionResponse(op.OperatorWorkerId, trimmed, "RecentLog"));
            }
        }

        foreach (var worker in siteWorkers)
        {
            var trimmed = worker.Name.Trim();
            var dedupKey = $"{worker.WorkerId.ToString(CultureInfo.InvariantCulture)}|{trimmed}";
            if (seen.Add(dedupKey))
            {
                results.Add(new MachineryOperatorOptionResponse(worker.WorkerId, trimmed, "SiteWorker"));
            }
        }

        return Result<IReadOnlyList<MachineryOperatorOptionResponse>>.Success(results);
    }

    public async Task<Result<MachineryLogItemResponse>> StartSessionAsync(
        int machineryId,
        string userId,
        string role,
        StartMachinerySessionRequest request,
        IFormFile? photo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("auth.unauthorized", "User identity missing.", StatusCodes.Status401Unauthorized));
        }

        var machine = await dbContext.Machinery
            .AsNoTracking()
            .Where(m => m.MachineryId == machineryId)
            .Select(m => new { m.MachineryId, m.UsageType, m.IsActive, m.Status })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (machine is null)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!machine.IsActive || string.Equals(machine.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.inactive", "Cannot start a log session on an inactive machine.", StatusCodes.Status400BadRequest));
        }

        var site = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.SiteId == request.SiteId)
            .Select(s => new { s.SiteId, s.IsActive })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.not_found", $"Site {request.SiteId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!site.IsActive)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.inactive", $"Site {request.SiteId} is inactive.", StatusCodes.Status400BadRequest));
        }

        if (!await HasSiteAccessAsync(userId, role, request.SiteId, cancellationToken).ConfigureAwait(false))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.forbidden", "You are not assigned to this site.", StatusCodes.Status403Forbidden));
        }

        var hasOpenSession = await dbContext.MachineryLogSessions
            .AsNoTracking()
            .AnyAsync(
                s => s.MachineryId == machineryId &&
                     s.LogStatus == MachineryLogStatus.Working &&
                     s.EndTime == null,
                cancellationToken)
            .ConfigureAwait(false);

        if (hasOpenSession)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.session_already_in_progress", "A working session is already in progress for this machine.", StatusCodes.Status409Conflict));
        }

        string? resolvedOperatorName = TrimOrNull(request.OperatorName);
        if (request.OperatorWorkerId.HasValue)
        {
            var worker = await dbContext.Workers
                .AsNoTracking()
                .Where(w => w.WorkerId == request.OperatorWorkerId.Value)
                .Select(w => new { w.WorkerId, w.Name, w.IsActive })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (worker is null)
            {
                return Result<MachineryLogItemResponse>.Failure(
                    new ApiError("worker.not_found", $"Operator worker {request.OperatorWorkerId.Value} was not found.", StatusCodes.Status404NotFound));
            }

            if (!worker.IsActive)
            {
                return Result<MachineryLogItemResponse>.Failure(
                    new ApiError("worker.inactive", "Selected operator worker is inactive.", StatusCodes.Status400BadRequest));
            }

            resolvedOperatorName ??= worker.Name;
        }

        if (string.IsNullOrWhiteSpace(resolvedOperatorName))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.operator_required", "OperatorName or OperatorWorkerId is required.", StatusCodes.Status400BadRequest));
        }

        if (machine.UsageType == UsageType.HoursBased && !request.StartReading.HasValue)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.start_reading_required", "StartReading is required for hours-based machinery.", StatusCodes.Status400BadRequest));
        }

        if (request.StartReading.HasValue && request.StartReading.Value < 0m)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_reading", "StartReading cannot be negative.", StatusCodes.Status400BadRequest));
        }

        var startUtc = request.StartTime?.UtcDateTime ?? DateTime.UtcNow;
        if (!TryParseOptionalDateOnly(request.LogDate, out var parsedDate))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_date", "LogDate must use yyyy-MM-dd format.", StatusCodes.Status400BadRequest));
        }

        var logDate = parsedDate ?? DateOnly.FromDateTime(startUtc);

        StoredFileResult? storedPhoto = null;
        if (photo is not null)
        {
            var photoSaveResult = await SaveOptionalLogPhotoAsync(photo, cancellationToken).ConfigureAwait(false);
            if (!photoSaveResult.IsSuccess)
            {
                return Result<MachineryLogItemResponse>.Failure(photoSaveResult.Error!);
            }

            storedPhoto = photoSaveResult.Value;
        }

        var entity = new MachineryLogSession
        {
            MachineryId = machineryId,
            SiteId = request.SiteId,
            OperatorWorkerId = request.OperatorWorkerId,
            OperatorName = resolvedOperatorName,
            LogDate = logDate,
            LogStatus = MachineryLogStatus.Working,
            WorkDescription = TrimOrNull(request.WorkDescription),
            StartReading = request.StartReading,
            StartTime = startUtc,
            PhotoStorageKey = storedPhoto?.StorageKey,
            PhotoContentType = storedPhoto?.ContentType,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            dbContext.MachineryLogSessions.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            fileStorageService.DeleteIfExists(storedPhoto?.StorageKey);
            throw;
        }

        var created = await GetLogByIdAsync(entity.SessionId, cancellationToken).ConfigureAwait(false);
        return Result<MachineryLogItemResponse>.Success(created!);
    }

    public async Task<Result<MachineryLogItemResponse>> EndSessionAsync(
        int sessionId,
        string userId,
        string role,
        EndMachinerySessionRequest request,
        IFormFile? photo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("auth.unauthorized", "User identity missing.", StatusCodes.Status401Unauthorized));
        }

        var entity = await dbContext.MachineryLogSessions
            .Include(s => s.Machinery)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.log_not_found", $"Machinery log session {sessionId} was not found.", StatusCodes.Status404NotFound));
        }

        if (entity.LogStatus != MachineryLogStatus.Working || entity.EndTime.HasValue)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.session_already_ended", "This machinery session is already completed or is not an active working session.", StatusCodes.Status409Conflict));
        }

        if (!await HasSiteAccessAsync(userId, role, entity.SiteId, cancellationToken).ConfigureAwait(false))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.forbidden", "You are not assigned to the site of this machinery session.", StatusCodes.Status403Forbidden));
        }

        if (entity.Machinery.UsageType == UsageType.HoursBased && !request.EndReading.HasValue)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.end_reading_required", "EndReading is required to close an hours-based machinery session.", StatusCodes.Status400BadRequest));
        }

        if (request.EndReading.HasValue && request.EndReading.Value < 0m)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_reading", "EndReading cannot be negative.", StatusCodes.Status400BadRequest));
        }

        if (request.EndReading.HasValue &&
            entity.StartReading.HasValue &&
            request.EndReading.Value < entity.StartReading.Value)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_reading", "EndReading cannot be less than StartReading.", StatusCodes.Status400BadRequest));
        }

        if ((request.DieselAddedLiters.HasValue && request.DieselAddedLiters.Value < 0m) ||
            (request.DieselCost.HasValue && request.DieselCost.Value < 0m))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_diesel", "DieselAddedLiters and DieselCost must be zero or positive.", StatusCodes.Status400BadRequest));
        }

        var endUtc = request.EndTime?.UtcDateTime ?? DateTime.UtcNow;
        if (entity.StartTime.HasValue && endUtc < entity.StartTime.Value)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_time_range", "EndTime cannot be earlier than StartTime.", StatusCodes.Status400BadRequest));
        }

        StoredFileResult? storedPhoto = null;
        if (photo is not null)
        {
            var photoSaveResult = await SaveOptionalLogPhotoAsync(photo, cancellationToken).ConfigureAwait(false);
            if (!photoSaveResult.IsSuccess)
            {
                return Result<MachineryLogItemResponse>.Failure(photoSaveResult.Error!);
            }

            storedPhoto = photoSaveResult.Value;
        }

        var oldEndKey = entity.EndPhotoStorageKey;
        try
        {
            entity.EndReading = request.EndReading;
            entity.EndTime = endUtc;
            entity.DieselAddedLiters = request.DieselAddedLiters;
            entity.DieselCost = request.DieselCost;

            var desc = TrimOrNull(request.WorkDescription);
            if (desc is not null)
            {
                entity.WorkDescription = desc;
            }

            if (storedPhoto is not null)
            {
                entity.EndPhotoStorageKey = storedPhoto.StorageKey;
                entity.EndPhotoContentType = storedPhoto.ContentType;
            }

            entity.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            fileStorageService.DeleteIfExists(storedPhoto?.StorageKey);
            throw;
        }

        if (storedPhoto is not null)
        {
            fileStorageService.DeleteIfExists(oldEndKey);
        }

        var updated = await GetLogByIdAsync(entity.SessionId, cancellationToken).ConfigureAwait(false);
        return Result<MachineryLogItemResponse>.Success(updated!);
    }

    public async Task<Result<MachineryLogItemResponse>> LogDayStatusAsync(
        int machineryId,
        string userId,
        string role,
        LogMachineryDayStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("auth.unauthorized", "User identity missing.", StatusCodes.Status401Unauthorized));
        }

        if (request.LogStatus == MachineryLogStatus.Working)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_day_status", "Use /logs/start to begin a Working session.", StatusCodes.Status400BadRequest));
        }

        var machine = await dbContext.Machinery
            .AsNoTracking()
            .Where(m => m.MachineryId == machineryId)
            .Select(m => new { m.MachineryId, m.IsActive, m.Status })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (machine is null)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!machine.IsActive || string.Equals(machine.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.inactive", "Cannot log status for an inactive machine.", StatusCodes.Status400BadRequest));
        }

        var site = await dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.SiteId == request.SiteId)
            .Select(s => new { s.SiteId, s.IsActive })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (site is null)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.not_found", $"Site {request.SiteId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!site.IsActive)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.inactive", $"Site {request.SiteId} is inactive.", StatusCodes.Status400BadRequest));
        }

        if (!await HasSiteAccessAsync(userId, role, request.SiteId, cancellationToken).ConfigureAwait(false))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("site.forbidden", "You are not assigned to this site.", StatusCodes.Status403Forbidden));
        }

        var hasOpenSession = await dbContext.MachineryLogSessions
            .AsNoTracking()
            .AnyAsync(
                s => s.MachineryId == machineryId &&
                     s.LogStatus == MachineryLogStatus.Working &&
                     s.EndTime == null,
                cancellationToken)
            .ConfigureAwait(false);

        if (hasOpenSession)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.session_already_in_progress", "Close the active Working session before logging Idle, NoWork, or Transfer.", StatusCodes.Status409Conflict));
        }

        if (request.LogStatus == MachineryLogStatus.Transfer)
        {
            if (!request.DestinationSiteId.HasValue)
            {
                return Result<MachineryLogItemResponse>.Failure(
                    new ApiError("machinery.destination_site_required", "DestinationSiteId is required for Transfer logs.", StatusCodes.Status400BadRequest));
            }

            if (request.DestinationSiteId.Value == request.SiteId)
            {
                return Result<MachineryLogItemResponse>.Failure(
                    new ApiError("machinery.invalid_destination_site", "DestinationSiteId must differ from SiteId.", StatusCodes.Status400BadRequest));
            }

            var destinationSite = await dbContext.ConstructionSites
                .AsNoTracking()
                .Where(s => s.SiteId == request.DestinationSiteId.Value)
                .Select(s => new { s.SiteId, s.IsActive })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (destinationSite is null)
            {
                return Result<MachineryLogItemResponse>.Failure(
                    new ApiError("site.not_found", $"Destination site {request.DestinationSiteId.Value} was not found.", StatusCodes.Status404NotFound));
            }

            if (!destinationSite.IsActive)
            {
                return Result<MachineryLogItemResponse>.Failure(
                    new ApiError("site.inactive", $"Destination site {request.DestinationSiteId.Value} is inactive.", StatusCodes.Status400BadRequest));
            }
        }
        else if (request.DestinationSiteId.HasValue)
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_destination_site", "DestinationSiteId is only valid for Transfer logs.", StatusCodes.Status400BadRequest));
        }

        if ((request.DieselAddedLiters.HasValue && request.DieselAddedLiters.Value < 0m) ||
            (request.DieselCost.HasValue && request.DieselCost.Value < 0m))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_diesel", "DieselAddedLiters and DieselCost must be zero or positive.", StatusCodes.Status400BadRequest));
        }

        if (!TryParseOptionalDateOnly(request.LogDate, out var parsedDate))
        {
            return Result<MachineryLogItemResponse>.Failure(
                new ApiError("machinery.invalid_date", "LogDate must use yyyy-MM-dd format.", StatusCodes.Status400BadRequest));
        }

        var entity = new MachineryLogSession
        {
            MachineryId = machineryId,
            SiteId = request.SiteId,
            DestinationSiteId = request.DestinationSiteId,
            LogDate = parsedDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            LogStatus = request.LogStatus,
            WorkDescription = TrimOrNull(request.WorkDescription),
            DieselAddedLiters = request.DieselAddedLiters,
            DieselCost = request.DieselCost,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.MachineryLogSessions.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var created = await GetLogByIdAsync(entity.SessionId, cancellationToken).ConfigureAwait(false);
        return Result<MachineryLogItemResponse>.Success(created!);
    }

    public async Task<Result<StoredFileStreamResult>> GetLogPhotoAsync(
        int sessionId,
        string? kind,
        CancellationToken cancellationToken = default)
    {
        var normalizedKind = TrimOrNull(kind)?.ToLowerInvariant();
        if (normalizedKind is not null && normalizedKind is not ("start" or "end"))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.invalid_photo_kind", "Photo kind must be 'start' or 'end'.", StatusCodes.Status400BadRequest));
        }

        var row = await dbContext.MachineryLogSessions
            .AsNoTracking()
            .Where(s => s.SessionId == sessionId)
            .Select(s => new
            {
                s.PhotoStorageKey,
                s.PhotoContentType,
                s.EndPhotoStorageKey,
                s.EndPhotoContentType
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.log_not_found", $"Machinery log session {sessionId} was not found.", StatusCodes.Status404NotFound));
        }

        string? storageKey;
        string? contentType;
        if (normalizedKind == "end")
        {
            storageKey = row.EndPhotoStorageKey;
            contentType = row.EndPhotoContentType;
        }
        else if (normalizedKind == "start")
        {
            storageKey = row.PhotoStorageKey;
            contentType = row.PhotoContentType;
        }
        else
        {
            storageKey = !string.IsNullOrWhiteSpace(row.PhotoStorageKey) ? row.PhotoStorageKey : row.EndPhotoStorageKey;
            contentType = !string.IsNullOrWhiteSpace(row.PhotoStorageKey) ? row.PhotoContentType : row.EndPhotoContentType;
        }

        if (string.IsNullOrWhiteSpace(storageKey))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.log_photo_not_found", "No photo has been attached to this machinery log session.", StatusCodes.Status404NotFound));
        }

        var safePath = fileStorageService.ResolveSafePath(storageKey);
        if (!File.Exists(safePath))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("machinery.log_photo_not_found", "Machinery log photo file was not found on storage.", StatusCodes.Status404NotFound));
        }

        return Result<StoredFileStreamResult>.Success(
            new StoredFileStreamResult(
                safePath,
                string.IsNullOrWhiteSpace(contentType) ? "image/png" : contentType,
                Path.GetFileName(safePath)));
    }

    public async Task<Result<PagedResult<MachineryLogItemResponse>>> GetLogsAsync(
        int machineryId,
        string userId,
        string role,
        int page,
        int pageSize,
        int? siteId,
        MachineryLogStatus? status,
        string? fromDate,
        string? toDate,
        CancellationToken cancellationToken = default)
    {
        var machineExists = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (!machineExists)
        {
            return Result<PagedResult<MachineryLogItemResponse>>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!TryParseOptionalDateOnly(fromDate, out var parsedFrom))
        {
            return Result<PagedResult<MachineryLogItemResponse>>.Failure(
                new ApiError("machinery.invalid_date", "fromDate must use yyyy-MM-dd format.", StatusCodes.Status400BadRequest));
        }

        if (!TryParseOptionalDateOnly(toDate, out var parsedTo))
        {
            return Result<PagedResult<MachineryLogItemResponse>>.Failure(
                new ApiError("machinery.invalid_date", "toDate must use yyyy-MM-dd format.", StatusCodes.Status400BadRequest));
        }

        if (parsedFrom.HasValue && parsedTo.HasValue && parsedFrom.Value > parsedTo.Value)
        {
            return Result<PagedResult<MachineryLogItemResponse>>.Failure(
                new ApiError("machinery.invalid_date_range", "fromDate cannot be later than toDate.", StatusCodes.Status400BadRequest));
        }

        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.MachineryLogSessions
            .AsNoTracking()
            .Where(s => s.MachineryId == machineryId);

        if (IsSupervisorRole(role))
        {
            query = query.Where(s =>
                s.Site.SupervisorId == userId ||
                dbContext.UserSiteAssignments.Any(ua => ua.UserId == userId && ua.SiteId == s.SiteId));
        }
        else if (IsManagerRole(role))
        {
            query = query.Where(s =>
                dbContext.UserSiteAssignments.Any(ua => ua.UserId == userId && ua.SiteId == s.SiteId));
        }

        if (siteId.HasValue)
        {
            query = query.Where(s => s.SiteId == siteId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(s => s.LogStatus == status.Value);
        }

        if (parsedFrom.HasValue)
        {
            var startDate = parsedFrom.Value;
            query = query.Where(s => s.LogDate >= startDate);
        }

        if (parsedTo.HasValue)
        {
            var endExclusive = parsedTo.Value.AddDays(1);
            query = query.Where(s => s.LogDate < endExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var items = await ProjectLogItems(
                query.OrderByDescending(s => s.LogDate)
                    .ThenByDescending(s => s.SessionId)
                    .Skip((normalizedPage - 1) * normalizedPageSize)
                    .Take(normalizedPageSize))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<PagedResult<MachineryLogItemResponse>>.Success(
            new PagedResult<MachineryLogItemResponse>(items, totalCount, normalizedPage, normalizedPageSize));
    }

    public async Task<Result<IReadOnlyList<MachinerySettlementAdjustmentResponse>>> GetSettlementAdjustmentsAsync(
        int machineryId,
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var machineExists = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (!machineExists)
        {
            return Result<IReadOnlyList<MachinerySettlementAdjustmentResponse>>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        if (month.HasValue && month.Value is < 1 or > 12)
        {
            return Result<IReadOnlyList<MachinerySettlementAdjustmentResponse>>.Failure(
                new ApiError("machinery.invalid_month", "month must be between 1 and 12.", StatusCodes.Status400BadRequest));
        }

        var query = dbContext.MachinerySettlementAdjustments
            .AsNoTracking()
            .Where(a => a.MachineryId == machineryId);

        if (year.HasValue)
        {
            query = query.Where(a => a.BillingYear == year.Value);
        }

        if (month.HasValue)
        {
            query = query.Where(a => a.BillingMonth == month.Value);
        }

        var rows = await query
            .OrderByDescending(a => a.BillingYear)
            .ThenByDescending(a => a.BillingMonth)
            .ThenByDescending(a => a.AdjustmentId)
            .Select(a => new
            {
                a.AdjustmentId,
                a.MachineryId,
                a.BillingYear,
                a.BillingMonth,
                a.Title,
                a.AmountDelta,
                a.Notes,
                a.CreatedByUserId,
                CreatedByName = a.CreatedByUser.FullName,
                a.CreatedAt
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows
            .Select(a => new MachinerySettlementAdjustmentResponse(
                a.AdjustmentId,
                a.MachineryId,
                a.BillingYear,
                a.BillingMonth,
                a.Title,
                a.AmountDelta,
                a.Notes,
                a.CreatedByUserId,
                a.CreatedByName,
                ToUtcOffset(a.CreatedAt)))
            .ToList();

        return Result<IReadOnlyList<MachinerySettlementAdjustmentResponse>>.Success(items);
    }

    public async Task<Result<MachinerySettlementAdjustmentResponse>> CreateSettlementAdjustmentAsync(
        int machineryId,
        string userId,
        CreateMachinerySettlementAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<MachinerySettlementAdjustmentResponse>.Failure(
                new ApiError("auth.unauthorized", "User identity missing.", StatusCodes.Status401Unauthorized));
        }

        var machineExists = await dbContext.Machinery
            .AsNoTracking()
            .AnyAsync(m => m.MachineryId == machineryId, cancellationToken)
            .ConfigureAwait(false);

        if (!machineExists)
        {
            return Result<MachinerySettlementAdjustmentResponse>.Failure(
                new ApiError("machinery.not_found", $"Machinery {machineryId} was not found.", StatusCodes.Status404NotFound));
        }

        var trimmedTitle = request.Title.Trim();
        if (trimmedTitle.Length == 0)
        {
            return Result<MachinerySettlementAdjustmentResponse>.Failure(
                new ApiError("machinery.invalid_adjustment", "Title is required.", StatusCodes.Status400BadRequest));
        }

        if (request.AmountDelta == 0m)
        {
            return Result<MachinerySettlementAdjustmentResponse>.Failure(
                new ApiError("machinery.invalid_adjustment", "AmountDelta must be non-zero.", StatusCodes.Status400BadRequest));
        }

        var entity = new MachinerySettlementAdjustment
        {
            MachineryId = machineryId,
            BillingYear = request.BillingYear,
            BillingMonth = request.BillingMonth,
            Title = trimmedTitle,
            AmountDelta = request.AmountDelta,
            Notes = TrimOrNull(request.Notes),
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.MachinerySettlementAdjustments.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var createdByName = await dbContext.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<MachinerySettlementAdjustmentResponse>.Success(
            new MachinerySettlementAdjustmentResponse(
                entity.AdjustmentId,
                entity.MachineryId,
                entity.BillingYear,
                entity.BillingMonth,
                entity.Title,
                entity.AmountDelta,
                entity.Notes,
                entity.CreatedByUserId,
                createdByName,
                ToUtcOffset(entity.CreatedAt)));
    }

    public async Task<Result> DeleteSettlementAdjustmentAsync(
        int machineryId,
        int adjustmentId,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.MachinerySettlementAdjustments
            .FirstOrDefaultAsync(
                a => a.AdjustmentId == adjustmentId && a.MachineryId == machineryId,
                cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            return Result.Failure(
                new ApiError("machinery.adjustment_not_found", $"Settlement adjustment {adjustmentId} was not found for machinery {machineryId}.", StatusCodes.Status404NotFound));
        }

        dbContext.MachinerySettlementAdjustments.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<MachineryLogItemResponse?> GetLogByIdAsync(
        int sessionId,
        CancellationToken cancellationToken) =>
        await ProjectLogItems(
                dbContext.MachineryLogSessions
                    .AsNoTracking()
                    .Where(s => s.SessionId == sessionId))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

    private static IQueryable<MachineryLogItemResponse> ProjectLogItems(IQueryable<MachineryLogSession> query) =>
        query.Select(s => new MachineryLogItemResponse(
            s.SessionId,
            s.MachineryId,
            s.Machinery.MachineryNumber,
            s.Machinery.UsageType,
            s.SiteId,
            s.Site.SiteName,
            s.DestinationSiteId,
            s.DestinationSite != null ? s.DestinationSite.SiteName : null,
            s.OperatorWorkerId,
            s.OperatorName,
            s.LogDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            s.LogStatus,
            s.WorkDescription,
            s.StartReading,
            s.EndReading,
            s.StartReading.HasValue && s.EndReading.HasValue
                ? s.EndReading.Value - s.StartReading.Value
                : null,
            s.StartTime.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(s.StartTime.Value, DateTimeKind.Utc)) : null,
            s.EndTime.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(s.EndTime.Value, DateTimeKind.Utc)) : null,
            s.DieselAddedLiters,
            s.DieselCost,
            !string.IsNullOrEmpty(s.PhotoStorageKey),
            !string.IsNullOrEmpty(s.EndPhotoStorageKey),
            s.CreatedByUserId,
            s.CreatedByUser.FullName,
            new DateTimeOffset(DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc)),
            s.UpdatedAt.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(s.UpdatedAt.Value, DateTimeKind.Utc)) : null));

    private async Task<Result<StoredFileResult>> SaveOptionalLogPhotoAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(file.ContentType) ||
            !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return Result<StoredFileResult>.Failure(
                new ApiError("machinery.invalid_photo", "Only image files (.jpg, .jpeg, .png, .webp) are allowed for machinery log photos.", StatusCodes.Status400BadRequest));
        }

        try
        {
            var stored = await fileStorageService.SaveAsync(file, "machinery-logs", cancellationToken).ConfigureAwait(false);
            return Result<StoredFileResult>.Success(stored);
        }
        catch (ArgumentException ex)
        {
            return Result<StoredFileResult>.Failure(
                new ApiError("machinery.invalid_photo", ex.Message, StatusCodes.Status400BadRequest));
        }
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

        if (IsSupervisorRole(role))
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

    private static bool IsManagerRole(string role) =>
        string.Equals(role, nameof(UserRole.Manager), StringComparison.OrdinalIgnoreCase);

    private static bool IsSupervisorRole(string role) =>
        string.Equals(role, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase);

    private static void ApplyOwnershipFields(
        Machinery entity,
        UpsertMachineryRequest request,
        DateOnly? regDate,
        DateOnly? insDate,
        DateOnly? pucDate,
        DateOnly? taxDate)
    {
        if (request.OwnershipType == OwnershipType.Our)
        {
            entity.EngineNumber = TrimOrNull(request.EngineNumber);
            entity.ChassisNumber = TrimOrNull(request.ChassisNumber);
            entity.RCBookNumber = TrimOrNull(request.RCBookNumber);
            entity.RegistrationDate = regDate;
            entity.InsuranceExpiryDate = insDate;
            entity.InsuranceProvider = TrimOrNull(request.InsuranceProvider);
            entity.PUCExpiryDate = pucDate;
            entity.TaxPaidTill = taxDate;

            entity.OwnerName = null;
            entity.OwnerPhoneNumber = null;
        }
        else
        {
            entity.OwnerName = TrimOrNull(request.OwnerName);
            entity.OwnerPhoneNumber = TrimOrNull(request.OwnerPhoneNumber);

            entity.EngineNumber = null;
            entity.ChassisNumber = null;
            entity.RCBookNumber = null;
            entity.RegistrationDate = null;
            entity.InsuranceExpiryDate = null;
            entity.InsuranceProvider = null;
            entity.PUCExpiryDate = null;
            entity.TaxPaidTill = null;
        }
    }

    private static string NormalizeStatus(string? status)
    {
        if (string.Equals(status?.Trim(), "Inactive", StringComparison.OrdinalIgnoreCase))
        {
            return "Inactive";
        }

        if (string.Equals(status?.Trim(), "Maintenance", StringComparison.OrdinalIgnoreCase))
        {
            return "Maintenance";
        }

        return "Active";
    }

    private static bool TryParseOptionalDateOnly(string? value, out DateOnly? date)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            date = null;
            return true;
        }

        if (DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        date = null;
        return false;
    }

    private static string? FormatNullableDateOnly(DateOnly? date) =>
        date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
}
