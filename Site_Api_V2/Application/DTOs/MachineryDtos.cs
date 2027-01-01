using System.ComponentModel.DataAnnotations;
using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Application.DTOs;

/// <summary>Machinery equipment type DTO.</summary>
public sealed record MachineryTypeResponse(
    int MachineryTypeId,
    string TypeName,
    bool IsActive,
    int MachineryCount,
    DateTimeOffset CreatedAt);

/// <summary>Payload for POST and PUT /api/v2/machinery/types.</summary>
public sealed record UpsertMachineryTypeRequest
{
    [Required, MaxLength(100)]
    public required string TypeName { get; init; }

    public bool IsActive { get; init; } = true;
}

/// <summary>Paginated machinery summary item returned by GET /api/v2/machinery.</summary>
public sealed record MachineryListItemResponse(
    int MachineryId,
    string MachineryNumber,
    int MachineryTypeId,
    string MachineryTypeName,
    OwnershipType OwnershipType,
    UsageType UsageType,
    BillingMode BillingMode,
    decimal BaseRate,
    bool DeductDiesel,
    string Status,
    string? OwnerName,
    bool HasPhoto,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Full machinery catalog details returned by GET/POST/PUT machinery endpoints.</summary>
public sealed record MachineryDetailResponse(
    int MachineryId,
    string MachineryNumber,
    int MachineryTypeId,
    string MachineryTypeName,
    OwnershipType OwnershipType,
    UsageType UsageType,
    BillingMode BillingMode,
    decimal BaseRate,
    bool DeductDiesel,
    string Status,
    string? EngineNumber,
    string? ChassisNumber,
    string? RCBookNumber,
    string? RegistrationDate,
    string? InsuranceExpiryDate,
    string? InsuranceProvider,
    string? PUCExpiryDate,
    string? TaxPaidTill,
    string? OwnerName,
    string? OwnerPhoneNumber,
    bool HasPhoto,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

/// <summary>Payload for POST and PUT /api/v2/machinery.</summary>
public sealed record UpsertMachineryRequest
{
    [Required, MaxLength(100)]
    public required string MachineryNumber { get; init; }

    [Range(1, int.MaxValue)]
    public required int MachineryTypeId { get; init; }

    [Required]
    public required OwnershipType OwnershipType { get; init; }

    [Required]
    public required UsageType UsageType { get; init; }

    public BillingMode BillingMode { get; init; } = BillingMode.Hourly;

    [Range(0, 100_000_000)]
    public decimal BaseRate { get; init; }

    public bool DeductDiesel { get; init; }

    [MaxLength(30)]
    public string Status { get; init; } = "Active";

    // Own fields
    [MaxLength(100)]
    public string? EngineNumber { get; init; }

    [MaxLength(100)]
    public string? ChassisNumber { get; init; }

    [MaxLength(100)]
    public string? RCBookNumber { get; init; }

    [MaxLength(20)]
    public string? RegistrationDate { get; init; }

    [MaxLength(20)]
    public string? InsuranceExpiryDate { get; init; }

    [MaxLength(150)]
    public string? InsuranceProvider { get; init; }

    [MaxLength(20)]
    public string? PUCExpiryDate { get; init; }

    [MaxLength(20)]
    public string? TaxPaidTill { get; init; }

    // Rental fields
    [MaxLength(150)]
    public string? OwnerName { get; init; }

    [MaxLength(30)]
    public string? OwnerPhoneNumber { get; init; }
}
