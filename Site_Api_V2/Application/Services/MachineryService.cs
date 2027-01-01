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
