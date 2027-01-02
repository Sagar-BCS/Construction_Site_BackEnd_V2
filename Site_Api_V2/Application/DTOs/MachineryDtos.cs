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

/// <summary>Machinery daily work, idle, no-work, or transfer session DTO.</summary>
public sealed record MachineryLogItemResponse(
    int SessionId,
    int MachineryId,
    string MachineryNumber,
    UsageType UsageType,
    int SiteId,
    string SiteName,
    int? DestinationSiteId,
    string? DestinationSiteName,
    int? OperatorWorkerId,
    string? OperatorName,
    string LogDate,
    MachineryLogStatus LogStatus,
    string? WorkDescription,
    decimal? StartReading,
    decimal? EndReading,
    decimal? LoggedHours,
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime,
    decimal? DieselAddedLiters,
    decimal? DieselCost,
    bool HasStartPhoto,
    bool HasEndPhoto,
    string CreatedByUserId,
    string? CreatedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

/// <summary>Wrapper returned by GET /api/v2/machinery/{id}/in-progress.</summary>
public sealed record MachineryInProgressResponse(
    bool HasActiveSession,
    MachineryLogItemResponse? Session);

/// <summary>Operator autocomplete option from site workers or recent sessions.</summary>
public sealed record MachineryOperatorOptionResponse(
    int? OperatorWorkerId,
    string OperatorName,
    string Source);

/// <summary>Multipart form fields for POST /api/v2/machinery/{id}/logs/start.</summary>
public sealed record StartMachinerySessionRequest
{
    [Range(1, int.MaxValue)]
    public int SiteId { get; init; }

    public int? OperatorWorkerId { get; init; }

    [MaxLength(150)]
    public string? OperatorName { get; init; }

    public decimal? StartReading { get; init; }

    public DateTimeOffset? StartTime { get; init; }

    [MaxLength(20)]
    public string? LogDate { get; init; }

    [MaxLength(500)]
    public string? WorkDescription { get; init; }
}

/// <summary>Multipart form fields for PUT /api/v2/machinery/logs/{sessionId}/end.</summary>
public sealed record EndMachinerySessionRequest
{
    public decimal? EndReading { get; init; }

    public DateTimeOffset? EndTime { get; init; }

    public decimal? DieselAddedLiters { get; init; }

    public decimal? DieselCost { get; init; }

    [MaxLength(500)]
    public string? WorkDescription { get; init; }
}

/// <summary>JSON payload for POST /api/v2/machinery/{id}/logs/day-status.</summary>
public sealed record LogMachineryDayStatusRequest
{
    [Range(1, int.MaxValue)]
    public int SiteId { get; init; }

    [Required]
    public MachineryLogStatus LogStatus { get; init; }

    public int? DestinationSiteId { get; init; }

    [MaxLength(20)]
    public string? LogDate { get; init; }

    [MaxLength(500)]
    public string? WorkDescription { get; init; }

    public decimal? DieselAddedLiters { get; init; }

    public decimal? DieselCost { get; init; }
}

/// <summary>Monthly settlement bonus or deduction adjustment DTO.</summary>
public sealed record MachinerySettlementAdjustmentResponse(
    int AdjustmentId,
    int MachineryId,
    int BillingYear,
    int BillingMonth,
    string Title,
    decimal AmountDelta,
    string? Notes,
    string CreatedByUserId,
    string? CreatedByName,
    DateTimeOffset CreatedAt);

/// <summary>JSON payload for POST /api/v2/machinery/{id}/settlement-adjustments.</summary>
public sealed record CreateMachinerySettlementAdjustmentRequest
{
    [Range(2000, 2100)]
    public int BillingYear { get; init; }

    [Range(1, 12)]
    public int BillingMonth { get; init; }

    [Required, MaxLength(150)]
    public required string Title { get; init; }

    [Range(-100_000_000, 100_000_000)]
    public decimal AmountDelta { get; init; }

    [MaxLength(300)]
    public string? Notes { get; init; }
}
