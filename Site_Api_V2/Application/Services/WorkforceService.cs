using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Implements Users, Workers + Documents, Subcategories, and Contractors management.</summary>
public sealed class WorkforceService(
    AppDbContext dbContext,
    IPasswordHasher passwordHasher,
    IFileStorageService fileStorageService) : IWorkforceService
{
    private static readonly HashSet<string> WildcardSubcategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Any", "NA", "N/A", "None"
    };

    // =========================================================================
    // Users
    // =========================================================================

    public async Task<PagedResult<UserListItemResponse>> GetUsersAsync(
        string currentUserRole,
        int page,
        int pageSize,
        string? role,
        int? siteId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.UserDetails.AsNoTracking();

        if (!string.Equals(currentUserRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase))
        {
            // Admin never views SuperAdmin accounts
            query = query.Where(u => u.Role != nameof(UserRole.SuperAdmin));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var trimmedRole = role.Trim();
            query = query.Where(u => u.Role == trimmedRole);
        }

        if (siteId.HasValue)
        {
            query = query.Where(u => u.SiteAssignments.Any(sa => sa.SiteId == siteId.Value));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                u.Email.Contains(term) ||
                u.ContactNumber.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Role,
                u.ContactNumber,
                u.Status,
                u.UserPhotoPath,
                u.UserAdharPhotoPath,
                u.CreatedDateTime,
                Sites = u.SiteAssignments
                    .Select(sa => new { sa.SiteId, sa.Site.SiteName })
                    .ToList()
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows.Select(u => new UserListItemResponse(
            u.Id,
            u.FullName,
            u.Email,
            u.Role,
            u.ContactNumber,
            u.Status,
            u.Sites.Select(s => s.SiteId).ToList(),
            u.Sites.Select(s => s.SiteName).ToList(),
            !string.IsNullOrWhiteSpace(u.UserPhotoPath),
            !string.IsNullOrWhiteSpace(u.UserAdharPhotoPath),
            ToUtcOffset(u.CreatedDateTime))).ToList();

        return new PagedResult<UserListItemResponse>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    public async Task<Result<UserDetailResponse>> GetUserByIdAsync(
        string currentUserRole,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Gender,
                u.ContactNumber,
                u.EmergencyContact,
                u.Email,
                u.Role,
                u.DOB,
                u.Address,
                u.JoiningDate,
                u.AadharNumber,
                u.PanNumber,
                u.BloodGroup,
                u.LicenseNumber,
                u.LicenseValidity,
                u.DrivingExperience,
                u.Remarks,
                u.Status,
                u.UserPhotoPath,
                u.UserAdharPhotoPath,
                u.CreatedDateTime,
                Sites = u.SiteAssignments
                    .Select(sa => new { sa.SiteId, sa.Site.SiteName })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.user_not_found", $"User '{userId}' was not found.", StatusCodes.Status404NotFound));
        }

        if (!string.Equals(currentUserRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(user.Role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.forbidden_role", "Admin cannot access SuperAdmin user records.", StatusCodes.Status403Forbidden));
        }

        return Result<UserDetailResponse>.Success(new UserDetailResponse(
            user.Id,
            user.FullName,
            user.Gender,
            user.ContactNumber,
            user.EmergencyContact,
            user.Email,
            user.Role,
            FormatNullableDate(user.DOB),
            user.Address,
            FormatNullableDate(user.JoiningDate),
            user.AadharNumber,
            user.PanNumber,
            user.BloodGroup,
            user.LicenseNumber,
            FormatNullableDate(user.LicenseValidity),
            user.DrivingExperience,
            user.Remarks,
            user.Status,
            user.Sites.Select(s => s.SiteId).ToList(),
            user.Sites.Select(s => s.SiteName).ToList(),
            !string.IsNullOrWhiteSpace(user.UserPhotoPath),
            !string.IsNullOrWhiteSpace(user.UserAdharPhotoPath),
            ToUtcOffset(user.CreatedDateTime)));
    }

    public async Task<Result<UserDetailResponse>> CreateUserAsync(
        string creatorUserId,
        string creatorRole,
        CreateUserRequest request,
        IFormFile? userPhoto,
        IFormFile? aadharPhoto,
        CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeRole(request.Role, out var normalizedRole))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.invalid_role", $"Invalid role '{request.Role}'.", StatusCodes.Status400BadRequest));
        }

        if (!string.Equals(creatorRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(normalizedRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.forbidden_role", "Only SuperAdmin can create SuperAdmin users.", StatusCodes.Status403Forbidden));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var duplicateEmail = await dbContext.UserDetails
            .AsNoTracking()
            .AnyAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken)
            .ConfigureAwait(false);

        if (duplicateEmail)
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.duplicate_email", "A user with this email already exists.", StatusCodes.Status409Conflict));
        }

        if (!TryParseOptionalDate(request.DateOfBirth, out var dob) ||
            !TryParseOptionalDate(request.JoiningDate, out var joiningDate) ||
            !TryParseOptionalDate(request.LicenseValidity, out var licenseValidity))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.invalid_date", "Optional date fields must be valid yyyy-MM-dd or ISO dates.", StatusCodes.Status400BadRequest));
        }

        var rawPassword = string.IsNullOrWhiteSpace(request.Password)
            ? GenerateTemporaryPassword()
            : request.Password;

        if (!string.IsNullOrWhiteSpace(request.Password) && !IsStrongPassword(rawPassword))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.weak_password", "Password must be at least 8 characters and include a letter and a digit.", StatusCodes.Status400BadRequest));
        }

        string? photoKey = null;
        string? aadharKey = null;

        try
        {
            if (userPhoto is not null)
            {
                var stored = await fileStorageService.SaveAsync(userPhoto, "user-photos", cancellationToken).ConfigureAwait(false);
                photoKey = stored.StorageKey;
            }

            if (aadharPhoto is not null)
            {
                var stored = await fileStorageService.SaveAsync(aadharPhoto, "user-photos", cancellationToken).ConfigureAwait(false);
                aadharKey = stored.StorageKey;
            }

            var user = new UserDetail
            {
                Id = $"USR-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
                FullName = request.FullName.Trim(),
                Gender = TrimOrNull(request.Gender),
                ContactNumber = request.ContactNumber.Trim(),
                EmergencyContact = TrimOrNull(request.EmergencyContact),
                Email = normalizedEmail,
                Role = normalizedRole,
                DOB = dob,
                Address = TrimOrNull(request.Address),
                JoiningDate = joiningDate,
                AadharNumber = TrimOrNull(request.AadharNumber),
                PanNumber = TrimOrNull(request.PanNumber),
                BloodGroup = TrimOrNull(request.BloodGroup),
                LicenseNumber = TrimOrNull(request.LicenseNumber),
                LicenseValidity = licenseValidity,
                DrivingExperience = request.DrivingExperience,
                Remarks = TrimOrNull(request.Remarks),
                UserPhotoPath = photoKey,
                UserAdharPhotoPath = aadharKey,
                Status = NormalizeStatus(request.Status),
                Password = passwordHasher.HashPassword(rawPassword),
                CreatedDateTime = DateTime.UtcNow,
                CreatedBy = creatorUserId
            };

            dbContext.UserDetails.Add(user);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return await GetUserByIdAsync(creatorRole, user.Id, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            fileStorageService.DeleteIfExists(photoKey);
            fileStorageService.DeleteIfExists(aadharKey);
            throw;
        }
    }

    public async Task<Result<UserDetailResponse>> UpdateUserAsync(
        string currentUserRole,
        string userId,
        UpdateUserRequest request,
        IFormFile? userPhoto,
        IFormFile? aadharPhoto,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.UserDetails
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.user_not_found", $"User '{userId}' was not found.", StatusCodes.Status404NotFound));
        }

        if (!TryNormalizeRole(request.Role, out var normalizedRole))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.invalid_role", $"Invalid role '{request.Role}'.", StatusCodes.Status400BadRequest));
        }

        var isCallerSuperAdmin = string.Equals(currentUserRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);
        if (!isCallerSuperAdmin &&
            (string.Equals(user.Role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase) ||
             string.Equals(normalizedRole, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase)))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.forbidden_role", "Only SuperAdmin can modify or assign SuperAdmin accounts.", StatusCodes.Status403Forbidden));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var duplicateEmail = await dbContext.UserDetails
            .AsNoTracking()
            .AnyAsync(u => u.Id != userId && u.Email.ToLower() == normalizedEmail, cancellationToken)
            .ConfigureAwait(false);

        if (duplicateEmail)
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.duplicate_email", "Another user with this email already exists.", StatusCodes.Status409Conflict));
        }

        if (!TryParseOptionalDate(request.DateOfBirth, out var dob) ||
            !TryParseOptionalDate(request.JoiningDate, out var joiningDate) ||
            !TryParseOptionalDate(request.LicenseValidity, out var licenseValidity))
        {
            return Result<UserDetailResponse>.Failure(
                new ApiError("workforce.invalid_date", "Optional date fields must be valid yyyy-MM-dd or ISO dates.", StatusCodes.Status400BadRequest));
        }

        string? newPhotoKey = null;
        string? newAadharKey = null;

        try
        {
            if (userPhoto is not null)
            {
                var stored = await fileStorageService.SaveAsync(userPhoto, "user-photos", cancellationToken).ConfigureAwait(false);
                newPhotoKey = stored.StorageKey;
            }

            if (aadharPhoto is not null)
            {
                var stored = await fileStorageService.SaveAsync(aadharPhoto, "user-photos", cancellationToken).ConfigureAwait(false);
                newAadharKey = stored.StorageKey;
            }

            var oldPhotoKey = user.UserPhotoPath;
            var oldAadharKey = user.UserAdharPhotoPath;

            user.FullName = request.FullName.Trim();
            user.Gender = TrimOrNull(request.Gender);
            user.ContactNumber = request.ContactNumber.Trim();
            user.EmergencyContact = TrimOrNull(request.EmergencyContact);
            user.Email = normalizedEmail;
            user.Role = normalizedRole;
            user.DOB = dob;
            user.Address = TrimOrNull(request.Address);
            user.JoiningDate = joiningDate;
            user.AadharNumber = TrimOrNull(request.AadharNumber);
            user.PanNumber = TrimOrNull(request.PanNumber);
            user.BloodGroup = TrimOrNull(request.BloodGroup);
            user.LicenseNumber = TrimOrNull(request.LicenseNumber);
            user.LicenseValidity = licenseValidity;
            user.DrivingExperience = request.DrivingExperience;
            user.Remarks = TrimOrNull(request.Remarks);
            user.Status = NormalizeStatus(request.Status);

            if (newPhotoKey is not null)
            {
                user.UserPhotoPath = newPhotoKey;
            }

            if (newAadharKey is not null)
            {
                user.UserAdharPhotoPath = newAadharKey;
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            if (newPhotoKey is not null) fileStorageService.DeleteIfExists(oldPhotoKey);
            if (newAadharKey is not null) fileStorageService.DeleteIfExists(oldAadharKey);

            return await GetUserByIdAsync(currentUserRole, userId, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            fileStorageService.DeleteIfExists(newPhotoKey);
            fileStorageService.DeleteIfExists(newAadharKey);
            throw;
        }
    }

    public async Task<Result<StoredFileStreamResult>> GetUserPhotoAsync(
        string requesterId,
        string requesterRole,
        string targetUserId,
        string kind,
        CancellationToken cancellationToken = default)
    {
        var isAdmin = IsAdminRole(requesterRole);
        if (!isAdmin && !string.Equals(requesterId, targetUserId, StringComparison.Ordinal))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.photo_forbidden", "You do not have permission to view this user's photo.", StatusCodes.Status403Forbidden));
        }

        var normalizedKind = kind.Trim().ToLowerInvariant();
        if (normalizedKind is not ("profile" or "aadhar"))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.invalid_photo_kind", "Photo kind must be 'profile' or 'aadhar'.", StatusCodes.Status400BadRequest));
        }

        var user = await dbContext.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == targetUserId)
            .Select(u => new { u.UserPhotoPath, u.UserAdharPhotoPath })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.user_not_found", $"User '{targetUserId}' was not found.", StatusCodes.Status404NotFound));
        }

        var storageKey = normalizedKind == "profile" ? user.UserPhotoPath : user.UserAdharPhotoPath;
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.photo_not_found", "Requested photo has not been uploaded.", StatusCodes.Status404NotFound));
        }

        var safePath = fileStorageService.ResolveSafePath(storageKey);
        if (!File.Exists(safePath))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.photo_not_found", "Requested photo file was not found.", StatusCodes.Status404NotFound));
        }

        var contentType = GuessContentTypeFromExtension(Path.GetExtension(safePath));
        return Result<StoredFileStreamResult>.Success(
            new StoredFileStreamResult(safePath, contentType, Path.GetFileName(safePath)));
    }

    // =========================================================================
    // Workers & Documents
    // =========================================================================

    public async Task<Result<PagedResult<WorkerListItemResponse>>> GetWorkersAsync(
        string requesterId,
        string requesterRole,
        int page,
        int pageSize,
        int? siteId,
        int? subcategoryId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.Workers.AsNoTracking();

        var activeFilter = isActive ?? true;
        query = query.Where(w => w.IsActive == activeFilter);

        if (!IsAdminRole(requesterRole))
        {
            var accessibleSiteIds = await GetAccessibleSiteIdsAsync(requesterId, requesterRole, cancellationToken)
                .ConfigureAwait(false);

            if (siteId.HasValue && !accessibleSiteIds.Contains(siteId.Value))
            {
                return Result<PagedResult<WorkerListItemResponse>>.Failure(
                    new ApiError("workforce.site_forbidden", "You do not have access to workers on this site.", StatusCodes.Status403Forbidden));
            }

            if (accessibleSiteIds.Count == 0)
            {
                return Result<PagedResult<WorkerListItemResponse>>.Success(
                    new PagedResult<WorkerListItemResponse>([], 0, normalizedPage, normalizedPageSize));
            }

            var targetSites = siteId.HasValue ? [siteId.Value] : accessibleSiteIds;
            query = query.Where(w => w.SiteAssignments.Any(sa => targetSites.Contains(sa.SiteId)));
        }
        else if (siteId.HasValue)
        {
            query = query.Where(w => w.SiteAssignments.Any(sa => sa.SiteId == siteId.Value));
        }

        if (subcategoryId.HasValue)
        {
            query = query.Where(w => w.SubcategoryId == subcategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(w => w.Name.Contains(term) || w.PhoneNumber.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderBy(w => w.Name)
            .ThenBy(w => w.WorkerId)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(w => new
            {
                w.WorkerId,
                w.Name,
                w.DateOfBirth,
                w.PhoneNumber,
                w.WorkerCategory,
                w.ContractorId,
                ContractorName = w.Contractor != null ? w.Contractor.ContractorName : null,
                w.SubcategoryId,
                SubcategoryName = w.Subcategory != null ? w.Subcategory.SubcategoryName : null,
                w.IsActive,
                w.CreatedAt
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var items = rows.Select(w => new WorkerListItemResponse(
            w.WorkerId,
            w.Name,
            FormatDateOnly(w.DateOfBirth),
            CalculateAge(w.DateOfBirth, today),
            w.PhoneNumber,
            w.WorkerCategory,
            w.ContractorId,
            w.ContractorName,
            w.SubcategoryId,
            w.SubcategoryName,
            w.IsActive,
            ToUtcOffset(w.CreatedAt))).ToList();

        return Result<PagedResult<WorkerListItemResponse>>.Success(
            new PagedResult<WorkerListItemResponse>(items, totalCount, normalizedPage, normalizedPageSize));
    }

    public async Task<Result<WorkerDetailResponse>> GetWorkerByIdAsync(
        string requesterId,
        string requesterRole,
        int workerId,
        CancellationToken cancellationToken = default)
    {
        var worker = await dbContext.Workers
            .AsNoTracking()
            .Where(w => w.WorkerId == workerId)
            .Select(w => new
            {
                w.WorkerId,
                w.Name,
                w.DateOfBirth,
                w.PhoneNumber,
                w.WorkerCategory,
                w.IdProofType,
                w.IdProofNumber,
                w.BankAccountNumber,
                w.BankIfscCode,
                w.BankName,
                w.ContractorId,
                ContractorName = w.Contractor != null ? w.Contractor.ContractorName : null,
                w.SubcategoryId,
                SubcategoryName = w.Subcategory != null ? w.Subcategory.SubcategoryName : null,
                AssignedSiteIds = w.SiteAssignments.Select(sa => sa.SiteId).ToList(),
                w.IsActive,
                w.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (worker is null)
        {
            return Result<WorkerDetailResponse>.Failure(
                new ApiError("workforce.worker_not_found", $"Worker {workerId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!IsAdminRole(requesterRole))
        {
            var accessibleSites = await GetAccessibleSiteIdsAsync(requesterId, requesterRole, cancellationToken)
                .ConfigureAwait(false);
            if (!worker.AssignedSiteIds.Any(id => accessibleSites.Contains(id)))
            {
                return Result<WorkerDetailResponse>.Failure(
                    new ApiError("workforce.worker_forbidden", "You do not have access to this worker.", StatusCodes.Status403Forbidden));
            }
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Result<WorkerDetailResponse>.Success(new WorkerDetailResponse(
            worker.WorkerId,
            worker.Name,
            FormatDateOnly(worker.DateOfBirth),
            CalculateAge(worker.DateOfBirth, today),
            worker.PhoneNumber,
            worker.WorkerCategory,
            worker.IdProofType,
            worker.IdProofNumber,
            worker.BankAccountNumber,
            worker.BankIfscCode,
            worker.BankName,
            worker.ContractorId,
            worker.ContractorName,
            worker.SubcategoryId,
            worker.SubcategoryName,
            worker.AssignedSiteIds,
            worker.IsActive,
            ToUtcOffset(worker.CreatedAt)));
    }

    public async Task<Result<WorkerDetailResponse>> CreateWorkerAsync(
        UpsertWorkerRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseDateOnly(request.DateOfBirth, out var dob) || dob > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return Result<WorkerDetailResponse>.Failure(
                new ApiError("workforce.invalid_dob", "DateOfBirth must be a valid past/present yyyy-MM-dd date.", StatusCodes.Status400BadRequest));
        }

        var contractorCheck = await ValidateContractorAsync(request.ContractorId, cancellationToken).ConfigureAwait(false);
        if (!contractorCheck.IsSuccess)
        {
            return Result<WorkerDetailResponse>.Failure(contractorCheck.Error!);
        }

        var subcategoryResolution = await ResolveWorkerSubcategoryIdAsync(request.SubcategoryId, request.SubcategoryName, cancellationToken).ConfigureAwait(false);
        if (!subcategoryResolution.IsSuccess)
        {
            return Result<WorkerDetailResponse>.Failure(subcategoryResolution.Error!);
        }

        var worker = new Worker
        {
            Name = request.Name.Trim(),
            DateOfBirth = dob,
            PhoneNumber = request.PhoneNumber.Trim(),
            WorkerCategory = request.WorkerCategory,
            IdProofType = TrimOrNull(request.IdProofType),
            IdProofNumber = TrimOrNull(request.IdProofNumber),
            BankAccountNumber = TrimOrNull(request.BankAccountNumber),
            BankIfscCode = TrimOrNull(request.BankIfscCode),
            BankName = TrimOrNull(request.BankName),
            ContractorId = request.ContractorId,
            SubcategoryId = subcategoryResolution.Value,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Workers.Add(worker);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetWorkerByIdAsync(string.Empty, nameof(UserRole.SuperAdmin), worker.WorkerId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result<WorkerDetailResponse>> UpdateWorkerAsync(
        int workerId,
        UpsertWorkerRequest request,
        CancellationToken cancellationToken = default)
    {
        var worker = await dbContext.Workers
            .FirstOrDefaultAsync(w => w.WorkerId == workerId, cancellationToken)
            .ConfigureAwait(false);

        if (worker is null)
        {
            return Result<WorkerDetailResponse>.Failure(
                new ApiError("workforce.worker_not_found", $"Worker {workerId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!TryParseDateOnly(request.DateOfBirth, out var dob) || dob > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return Result<WorkerDetailResponse>.Failure(
                new ApiError("workforce.invalid_dob", "DateOfBirth must be a valid past/present yyyy-MM-dd date.", StatusCodes.Status400BadRequest));
        }

        var contractorCheck = await ValidateContractorAsync(request.ContractorId, cancellationToken).ConfigureAwait(false);
        if (!contractorCheck.IsSuccess)
        {
            return Result<WorkerDetailResponse>.Failure(contractorCheck.Error!);
        }

        var subcategoryResolution = await ResolveWorkerSubcategoryIdAsync(request.SubcategoryId, request.SubcategoryName, cancellationToken).ConfigureAwait(false);
        if (!subcategoryResolution.IsSuccess)
        {
            return Result<WorkerDetailResponse>.Failure(subcategoryResolution.Error!);
        }

        worker.Name = request.Name.Trim();
        worker.DateOfBirth = dob;
        worker.PhoneNumber = request.PhoneNumber.Trim();
        worker.WorkerCategory = request.WorkerCategory;
        worker.IdProofType = TrimOrNull(request.IdProofType);
        worker.IdProofNumber = TrimOrNull(request.IdProofNumber);
        worker.BankAccountNumber = TrimOrNull(request.BankAccountNumber);
        worker.BankIfscCode = TrimOrNull(request.BankIfscCode);
        worker.BankName = TrimOrNull(request.BankName);
        worker.ContractorId = request.ContractorId;
        worker.SubcategoryId = subcategoryResolution.Value;

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return await GetWorkerByIdAsync(string.Empty, nameof(UserRole.SuperAdmin), workerId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Result> DeleteWorkerAsync(int workerId, CancellationToken cancellationToken = default)
    {
        var worker = await dbContext.Workers
            .FirstOrDefaultAsync(w => w.WorkerId == workerId, cancellationToken)
            .ConfigureAwait(false);

        if (worker is null)
        {
            return Result.Failure(
                new ApiError("workforce.worker_not_found", $"Worker {workerId} was not found.", StatusCodes.Status404NotFound));
        }

        worker.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result<WorkerDocumentResponse>> UploadWorkerDocumentAsync(
        int workerId,
        string documentType,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documentType))
        {
            return Result<WorkerDocumentResponse>.Failure(
                new ApiError("workforce.invalid_document_type", "DocumentType is required.", StatusCodes.Status400BadRequest));
        }

        var workerExists = await dbContext.Workers
            .AsNoTracking()
            .AnyAsync(w => w.WorkerId == workerId, cancellationToken)
            .ConfigureAwait(false);

        if (!workerExists)
        {
            return Result<WorkerDocumentResponse>.Failure(
                new ApiError("workforce.worker_not_found", $"Worker {workerId} was not found.", StatusCodes.Status404NotFound));
        }

        var stored = await fileStorageService.SaveAsync(file, "worker-documents", cancellationToken).ConfigureAwait(false);
        var doc = new WorkerDocument
        {
            WorkerId = workerId,
            DocumentType = documentType.Trim(),
            FileName = stored.OriginalFileName,
            StorageKey = stored.StorageKey,
            ContentType = stored.ContentType,
            SizeBytes = stored.SizeBytes,
            UploadedAt = DateTime.UtcNow
        };

        try
        {
            dbContext.WorkerDocuments.Add(doc);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            fileStorageService.DeleteIfExists(stored.StorageKey);
            throw;
        }

        return Result<WorkerDocumentResponse>.Success(new WorkerDocumentResponse(
            doc.DocumentId,
            doc.WorkerId,
            doc.DocumentType,
            doc.FileName,
            doc.ContentType,
            doc.SizeBytes,
            ToUtcOffset(doc.UploadedAt)));
    }

    public async Task<Result<IReadOnlyList<WorkerDocumentResponse>>> GetWorkerDocumentsAsync(
        string requesterId,
        string requesterRole,
        int workerId,
        CancellationToken cancellationToken = default)
    {
        var worker = await dbContext.Workers
            .AsNoTracking()
            .Where(w => w.WorkerId == workerId)
            .Select(w => new
            {
                w.WorkerId,
                AssignedSiteIds = w.SiteAssignments.Select(sa => sa.SiteId).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (worker is null)
        {
            return Result<IReadOnlyList<WorkerDocumentResponse>>.Failure(
                new ApiError("workforce.worker_not_found", $"Worker {workerId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!IsAdminRole(requesterRole))
        {
            var accessibleSites = await GetAccessibleSiteIdsAsync(requesterId, requesterRole, cancellationToken)
                .ConfigureAwait(false);
            if (!worker.AssignedSiteIds.Any(id => accessibleSites.Contains(id)))
            {
                return Result<IReadOnlyList<WorkerDocumentResponse>>.Failure(
                    new ApiError("workforce.worker_forbidden", "You do not have access to this worker's documents.", StatusCodes.Status403Forbidden));
            }
        }

        var docs = await dbContext.WorkerDocuments
            .AsNoTracking()
            .Where(d => d.WorkerId == workerId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new WorkerDocumentResponse(
                d.DocumentId,
                d.WorkerId,
                d.DocumentType,
                d.FileName,
                d.ContentType,
                d.SizeBytes,
                ToUtcOffset(d.UploadedAt)))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<IReadOnlyList<WorkerDocumentResponse>>.Success(docs);
    }

    public async Task<Result<StoredFileStreamResult>> DownloadWorkerDocumentAsync(
        string requesterId,
        string requesterRole,
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var doc = await dbContext.WorkerDocuments
            .AsNoTracking()
            .Where(d => d.DocumentId == documentId)
            .Select(d => new
            {
                d.DocumentId,
                d.FileName,
                d.StorageKey,
                d.ContentType,
                AssignedSiteIds = d.Worker.SiteAssignments.Select(sa => sa.SiteId).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (doc is null)
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.document_not_found", $"Document {documentId} was not found.", StatusCodes.Status404NotFound));
        }

        if (!IsAdminRole(requesterRole))
        {
            var accessibleSites = await GetAccessibleSiteIdsAsync(requesterId, requesterRole, cancellationToken)
                .ConfigureAwait(false);
            if (!doc.AssignedSiteIds.Any(id => accessibleSites.Contains(id)))
            {
                return Result<StoredFileStreamResult>.Failure(
                    new ApiError("workforce.document_forbidden", "You do not have permission to download this document.", StatusCodes.Status403Forbidden));
            }
        }

        var safePath = fileStorageService.ResolveSafePath(doc.StorageKey);
        if (!File.Exists(safePath))
        {
            return Result<StoredFileStreamResult>.Failure(
                new ApiError("workforce.document_not_found", "Document file was not found on storage.", StatusCodes.Status404NotFound));
        }

        return Result<StoredFileStreamResult>.Success(
            new StoredFileStreamResult(safePath, doc.ContentType, doc.FileName));
    }

    public async Task<Result> DeleteWorkerDocumentAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var doc = await dbContext.WorkerDocuments
            .FirstOrDefaultAsync(d => d.DocumentId == documentId, cancellationToken)
            .ConfigureAwait(false);

        if (doc is null)
        {
            return Result.Failure(
                new ApiError("workforce.document_not_found", $"Document {documentId} was not found.", StatusCodes.Status404NotFound));
        }

        var storageKey = doc.StorageKey;
        dbContext.WorkerDocuments.Remove(doc);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        fileStorageService.DeleteIfExists(storageKey);
        return Result.Success();
    }

    // =========================================================================
    // Subcategories
    // =========================================================================

    public async Task<IReadOnlyList<SubcategoryResponse>> GetSubcategoriesAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.WorkerSubcategories
            .AsNoTracking()
            .Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.SubcategoryName.Contains(term));
        }

        return await query
            .OrderBy(s => s.SubcategoryName)
            .Select(s => new SubcategoryResponse(s.SubcategoryId, s.SubcategoryName))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Result<FindOrCreateSubcategoryResult>> FindOrCreateSubcategoryAsync(
        string subcategoryName,
        CancellationToken cancellationToken = default)
    {
        var trimmed = subcategoryName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || WildcardSubcategories.Contains(trimmed))
        {
            return Result<FindOrCreateSubcategoryResult>.Failure(
                new ApiError(
                    "workforce.invalid_subcategory",
                    "Subcategory name cannot be empty or a wildcard value ('Any', 'NA', 'N/A', 'None').",
                    StatusCodes.Status400BadRequest));
        }

        var lower = trimmed.ToLowerInvariant();
        var existing = await dbContext.WorkerSubcategories
            .FirstOrDefaultAsync(s => s.SubcategoryName.ToLower() == lower, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            if (!existing.IsActive)
            {
                existing.IsActive = true;
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }

            return Result<FindOrCreateSubcategoryResult>.Success(
                new FindOrCreateSubcategoryResult(
                    new SubcategoryResponse(existing.SubcategoryId, existing.SubcategoryName),
                    Created: false));
        }

        var entity = new WorkerSubcategory
        {
            SubcategoryName = trimmed,
            IsActive = true
        };

        dbContext.WorkerSubcategories.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<FindOrCreateSubcategoryResult>.Success(
            new FindOrCreateSubcategoryResult(
                new SubcategoryResponse(entity.SubcategoryId, entity.SubcategoryName),
                Created: true));
    }

    // =========================================================================
    // Contractors
    // =========================================================================

    public async Task<PagedResult<ContractorResponse>> GetContractorsAsync(
        int page,
        int pageSize,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = dbContext.Contractors.AsNoTracking();
        var activeFilter = isActive ?? true;
        query = query.Where(c => c.IsActive == activeFilter);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.ContractorName.Contains(term) ||
                (c.Company != null && c.Company.Contains(term)) ||
                (c.PhoneNumber != null && c.PhoneNumber.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken).ConfigureAwait(false);

        var rows = await query
            .OrderBy(c => c.ContractorName)
            .ThenBy(c => c.ContractorId)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(c => new
            {
                c.ContractorId,
                c.ContractorName,
                c.Company,
                c.PhoneNumber,
                c.IsActive,
                c.CreatedAt
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var items = rows.Select(c => new ContractorResponse(
            c.ContractorId,
            c.ContractorName,
            c.Company,
            c.PhoneNumber,
            c.IsActive,
            ToUtcOffset(c.CreatedAt))).ToList();

        return new PagedResult<ContractorResponse>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    public async Task<Result<ContractorResponse>> GetContractorByIdAsync(
        int contractorId,
        CancellationToken cancellationToken = default)
    {
        var row = await dbContext.Contractors
            .AsNoTracking()
            .Where(c => c.ContractorId == contractorId)
            .Select(c => new
            {
                c.ContractorId,
                c.ContractorName,
                c.Company,
                c.PhoneNumber,
                c.IsActive,
                c.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
        {
            return Result<ContractorResponse>.Failure(
                new ApiError("workforce.contractor_not_found", $"Contractor {contractorId} was not found.", StatusCodes.Status404NotFound));
        }

        return Result<ContractorResponse>.Success(new ContractorResponse(
            row.ContractorId,
            row.ContractorName,
            row.Company,
            row.PhoneNumber,
            row.IsActive,
            ToUtcOffset(row.CreatedAt)));
    }

    public async Task<Result<ContractorResponse>> CreateContractorAsync(
        UpsertContractorRequest request,
        CancellationToken cancellationToken = default)
    {
        var contractor = new Contractor
        {
            ContractorName = request.ContractorName.Trim(),
            Company = TrimOrNull(request.Company),
            PhoneNumber = TrimOrNull(request.PhoneNumber),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Contractors.Add(contractor);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ContractorResponse>.Success(new ContractorResponse(
            contractor.ContractorId,
            contractor.ContractorName,
            contractor.Company,
            contractor.PhoneNumber,
            contractor.IsActive,
            ToUtcOffset(contractor.CreatedAt)));
    }

    public async Task<Result<ContractorResponse>> UpdateContractorAsync(
        int contractorId,
        UpsertContractorRequest request,
        CancellationToken cancellationToken = default)
    {
        var contractor = await dbContext.Contractors
            .FirstOrDefaultAsync(c => c.ContractorId == contractorId, cancellationToken)
            .ConfigureAwait(false);

        if (contractor is null)
        {
            return Result<ContractorResponse>.Failure(
                new ApiError("workforce.contractor_not_found", $"Contractor {contractorId} was not found.", StatusCodes.Status404NotFound));
        }

        contractor.ContractorName = request.ContractorName.Trim();
        contractor.Company = TrimOrNull(request.Company);
        contractor.PhoneNumber = TrimOrNull(request.PhoneNumber);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<ContractorResponse>.Success(new ContractorResponse(
            contractor.ContractorId,
            contractor.ContractorName,
            contractor.Company,
            contractor.PhoneNumber,
            contractor.IsActive,
            ToUtcOffset(contractor.CreatedAt)));
    }

    public async Task<Result> DeleteContractorAsync(
        int contractorId,
        CancellationToken cancellationToken = default)
    {
        var contractor = await dbContext.Contractors
            .FirstOrDefaultAsync(c => c.ContractorId == contractorId, cancellationToken)
            .ConfigureAwait(false);

        if (contractor is null)
        {
            return Result.Failure(
                new ApiError("workforce.contractor_not_found", $"Contractor {contractorId} was not found.", StatusCodes.Status404NotFound));
        }

        contractor.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private async Task<List<int>> GetAccessibleSiteIdsAsync(
        string requesterId,
        string requesterRole,
        CancellationToken cancellationToken)
    {
        var activeSites = dbContext.ConstructionSites
            .AsNoTracking()
            .Where(s => s.IsActive);

        if (string.Equals(requesterRole, nameof(UserRole.Supervisor), StringComparison.OrdinalIgnoreCase))
        {
            return await activeSites
                .Where(s => s.SupervisorId == requesterId || s.UserAssignments.Any(ua => ua.UserId == requesterId))
                .Select(s => s.SiteId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        return await activeSites
            .Where(s => s.UserAssignments.Any(ua => ua.UserId == requesterId))
            .Select(s => s.SiteId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<Result> ValidateContractorAsync(int? contractorId, CancellationToken cancellationToken)
    {
        if (!contractorId.HasValue)
        {
            return Result.Success();
        }

        var exists = await dbContext.Contractors
            .AsNoTracking()
            .AnyAsync(c => c.ContractorId == contractorId.Value && c.IsActive, cancellationToken)
            .ConfigureAwait(false);

        return exists
            ? Result.Success()
            : Result.Failure(new ApiError("workforce.contractor_not_found", $"Active contractor {contractorId.Value} was not found.", StatusCodes.Status400BadRequest));
    }

    private async Task<Result<int?>> ResolveWorkerSubcategoryIdAsync(
        int? subcategoryId,
        string? subcategoryName,
        CancellationToken cancellationToken)
    {
        if (subcategoryId.HasValue)
        {
            var exists = await dbContext.WorkerSubcategories
                .AsNoTracking()
                .AnyAsync(s => s.SubcategoryId == subcategoryId.Value && s.IsActive, cancellationToken)
                .ConfigureAwait(false);

            return exists
                ? Result<int?>.Success(subcategoryId.Value)
                : Result<int?>.Failure(new ApiError("workforce.subcategory_not_found", $"Subcategory {subcategoryId.Value} was not found.", StatusCodes.Status400BadRequest));
        }

        if (string.IsNullOrWhiteSpace(subcategoryName))
        {
            return Result<int?>.Success(null);
        }

        var trimmed = subcategoryName.Trim();
        if (WildcardSubcategories.Contains(trimmed))
        {
            return Result<int?>.Success(null);
        }

        var result = await FindOrCreateSubcategoryAsync(trimmed, cancellationToken).ConfigureAwait(false);
        return result.IsSuccess
            ? Result<int?>.Success(result.Value!.Subcategory.SubcategoryId)
            : Result<int?>.Failure(result.Error!);
    }

    public static int CalculateAge(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age))
        {
            age--;
        }

        return Math.Max(0, age);
    }

    private static bool IsAdminRole(string role) =>
        string.Equals(role, nameof(UserRole.Admin), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role, nameof(UserRole.SuperAdmin), StringComparison.OrdinalIgnoreCase);

    private static bool TryNormalizeRole(string input, out string canonicalRole)
    {
        if (Enum.TryParse<UserRole>(input?.Trim(), ignoreCase: true, out var parsed) &&
            Enum.IsDefined(parsed))
        {
            canonicalRole = parsed.ToString();
            return true;
        }

        canonicalRole = string.Empty;
        return false;
    }

    private static string NormalizeStatus(string? status) =>
        string.Equals(status?.Trim(), "Inactive", StringComparison.OrdinalIgnoreCase)
            ? "Inactive"
            : "Active";

    private static bool TryParseOptionalDate(string? value, out DateTime? parsed)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            parsed = null;
            return true;
        }

        if (DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            parsed = d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            return true;
        }

        if (DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto))
        {
            parsed = dto.UtcDateTime;
            return true;
        }

        parsed = null;
        return false;
    }

    private static bool TryParseDateOnly(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string FormatDateOnly(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? FormatNullableDate(DateTime? dt) =>
        dt.HasValue ? dt.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string GenerateTemporaryPassword()
    {
        Span<byte> bytes = stackalloc byte[12];
        RandomNumberGenerator.Fill(bytes);
        return $"Tmp{Convert.ToHexString(bytes)}9";
    }

    private static bool IsStrongPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return false;
        }

        var hasLetter = false;
        var hasDigit = false;

        foreach (var ch in password)
        {
            if (char.IsLetter(ch)) hasLetter = true;
            else if (char.IsDigit(ch)) hasDigit = true;

            if (hasLetter && hasDigit)
            {
                return true;
            }
        }

        return false;
    }

    private static string GuessContentTypeFromExtension(string ext) =>
        ext.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".pdf" => "application/pdf",
            _ => "application/octet-stream"
        };
}
