using System.ComponentModel.DataAnnotations;
using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Application.DTOs;

/// <summary>Paginated user list item returned by GET /api/v2/workforce/users.</summary>
public sealed record UserListItemResponse(
    string Id,
    string FullName,
    string Email,
    string Role,
    string ContactNumber,
    string Status,
    IReadOnlyList<int> SiteIds,
    IReadOnlyList<string> SiteNames,
    bool HasPhoto,
    bool HasAadharPhoto,
    DateTimeOffset CreatedAt);

/// <summary>Full user profile returned by GET/POST/PUT user endpoints.</summary>
public sealed record UserDetailResponse(
    string Id,
    string FullName,
    string? Gender,
    string ContactNumber,
    string? EmergencyContact,
    string Email,
    string Role,
    string? DateOfBirth,
    string? Address,
    string? JoiningDate,
    string? AadharNumber,
    string? PanNumber,
    string? BloodGroup,
    string? LicenseNumber,
    string? LicenseValidity,
    int? DrivingExperience,
    string? Remarks,
    string Status,
    IReadOnlyList<int> SiteIds,
    IReadOnlyList<string> SiteNames,
    bool HasPhoto,
    bool HasAadharPhoto,
    DateTimeOffset CreatedAt);

/// <summary>Form payload for POST /api/v2/workforce/users.</summary>
public sealed record CreateUserRequest
{
    [Required, MaxLength(150)]
    public required string FullName { get; init; }

    [MaxLength(20)]
    public string? Gender { get; init; }

    [Required, MaxLength(30)]
    public required string ContactNumber { get; init; }

    [MaxLength(30)]
    public string? EmergencyContact { get; init; }

    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(30)]
    public required string Role { get; init; }

    public string? DateOfBirth { get; init; }

    [MaxLength(500)]
    public string? Address { get; init; }

    public string? JoiningDate { get; init; }

    [MaxLength(20)]
    public string? AadharNumber { get; init; }

    [MaxLength(20)]
    public string? PanNumber { get; init; }

    [MaxLength(10)]
    public string? BloodGroup { get; init; }

    [MaxLength(50)]
    public string? LicenseNumber { get; init; }

    public string? LicenseValidity { get; init; }

    [Range(0, 80)]
    public int? DrivingExperience { get; init; }

    [MaxLength(500)]
    public string? Remarks { get; init; }

    [MaxLength(20)]
    public string Status { get; init; } = "Active";

    /// <summary>Optional initial password (min 8 chars + letter + digit). When omitted, a secure random password is generated.</summary>
    [MaxLength(128)]
    public string? Password { get; init; }
}

/// <summary>Form payload for PUT /api/v2/workforce/users/{id}.</summary>
public sealed record UpdateUserRequest
{
    [Required, MaxLength(150)]
    public required string FullName { get; init; }

    [MaxLength(20)]
    public string? Gender { get; init; }

    [Required, MaxLength(30)]
    public required string ContactNumber { get; init; }

    [MaxLength(30)]
    public string? EmergencyContact { get; init; }

    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(30)]
    public required string Role { get; init; }

    public string? DateOfBirth { get; init; }

    [MaxLength(500)]
    public string? Address { get; init; }

    public string? JoiningDate { get; init; }

    [MaxLength(20)]
    public string? AadharNumber { get; init; }

    [MaxLength(20)]
    public string? PanNumber { get; init; }

    [MaxLength(10)]
    public string? BloodGroup { get; init; }

    [MaxLength(50)]
    public string? LicenseNumber { get; init; }

    public string? LicenseValidity { get; init; }

    [Range(0, 80)]
    public int? DrivingExperience { get; init; }

    [MaxLength(500)]
    public string? Remarks { get; init; }

    [Required, MaxLength(20)]
    public required string Status { get; init; }
}

/// <summary>Resolved file stream payload for authorized photo/document endpoints.</summary>
public sealed record StoredFileStreamResult(
    string PhysicalPath,
    string ContentType,
    string FileName);

/// <summary>Contractor DTO returned by contractor endpoints.</summary>
public sealed record ContractorResponse(
    int ContractorId,
    string ContractorName,
    string? Company,
    string? PhoneNumber,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Payload for POST and PUT /api/v2/workforce/contractors.</summary>
public sealed record UpsertContractorRequest
{
    [Required, MaxLength(150)]
    public required string ContractorName { get; init; }

    [MaxLength(200)]
    public string? Company { get; init; }

    [MaxLength(30)]
    public string? PhoneNumber { get; init; }
}

/// <summary>Worker subcategory DTO.</summary>
public sealed record SubcategoryResponse(
    int SubcategoryId,
    string SubcategoryName);

/// <summary>Payload for POST /api/v2/workforce/subcategories/find-or-create.</summary>
public sealed record FindOrCreateSubcategoryRequest
{
    [Required, MaxLength(100)]
    public required string SubcategoryName { get; init; }
}

/// <summary>Result wrapper indicating whether a subcategory already existed or was created.</summary>
public sealed record FindOrCreateSubcategoryResult(
    SubcategoryResponse Subcategory,
    bool Created);

/// <summary>Paginated worker summary item returned by GET /api/v2/workforce/workers.</summary>
public sealed record WorkerListItemResponse(
    int WorkerId,
    string Name,
    string DateOfBirth,
    int Age,
    string PhoneNumber,
    WorkerCategory WorkerCategory,
    int? ContractorId,
    string? ContractorName,
    int? SubcategoryId,
    string? SubcategoryName,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Full worker details returned by GET/POST/PUT worker endpoints.</summary>
public sealed record WorkerDetailResponse(
    int WorkerId,
    string Name,
    string DateOfBirth,
    int Age,
    string PhoneNumber,
    WorkerCategory WorkerCategory,
    string? IdProofType,
    string? IdProofNumber,
    string? BankAccountNumber,
    string? BankIfscCode,
    string? BankName,
    int? ContractorId,
    string? ContractorName,
    int? SubcategoryId,
    string? SubcategoryName,
    IReadOnlyList<int> AssignedSiteIds,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Payload for POST and PUT /api/v2/workforce/workers.</summary>
public sealed record UpsertWorkerRequest
{
    [Required, MaxLength(150)]
    public required string Name { get; init; }

    /// <summary>Date of birth in yyyy-MM-dd format.</summary>
    [Required, MaxLength(20)]
    public required string DateOfBirth { get; init; }

    [Required, MaxLength(30)]
    public required string PhoneNumber { get; init; }

    [Required]
    public required WorkerCategory WorkerCategory { get; init; }

    [MaxLength(50)]
    public string? IdProofType { get; init; }

    [MaxLength(50)]
    public string? IdProofNumber { get; init; }

    [MaxLength(50)]
    public string? BankAccountNumber { get; init; }

    [MaxLength(20)]
    public string? BankIfscCode { get; init; }

    [MaxLength(100)]
    public string? BankName { get; init; }

    public int? ContractorId { get; init; }

    public int? SubcategoryId { get; init; }

    [MaxLength(100)]
    public string? SubcategoryName { get; init; }
}

/// <summary>Worker document metadata returned by document endpoints (never exposes physical paths).</summary>
public sealed record WorkerDocumentResponse(
    int DocumentId,
    int WorkerId,
    string DocumentType,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt);
