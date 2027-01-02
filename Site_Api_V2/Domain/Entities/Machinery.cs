using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Domain.Entities;

/// <summary>Machinery catalog item persisted in dbo.Machinery with billing configuration.</summary>
public sealed class Machinery
{
    public int MachineryId { get; set; }
    public required string MachineryNumber { get; set; }
    public int MachineryTypeId { get; set; }
    public OwnershipType OwnershipType { get; set; }
    public UsageType UsageType { get; set; }
    public BillingMode BillingMode { get; set; } = BillingMode.Hourly;
    public decimal BaseRate { get; set; }
    public bool DeductDiesel { get; set; }
    public string Status { get; set; } = "Active";

    // Own properties
    public string? EngineNumber { get; set; }
    public string? ChassisNumber { get; set; }
    public string? RCBookNumber { get; set; }
    public DateOnly? RegistrationDate { get; set; }
    public DateOnly? InsuranceExpiryDate { get; set; }
    public string? InsuranceProvider { get; set; }
    public DateOnly? PUCExpiryDate { get; set; }
    public DateOnly? TaxPaidTill { get; set; }

    // Rental properties
    public string? OwnerName { get; set; }
    public string? OwnerPhoneNumber { get; set; }

    // Authorized outside-wwwroot photo
    public string? PhotoStorageKey { get; set; }
    public string? PhotoContentType { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public MachineryType MachineryType { get; set; } = null!;
    public ICollection<MachineryLogSession> LogSessions { get; set; } = new List<MachineryLogSession>();
    public ICollection<MachinerySettlementAdjustment> SettlementAdjustments { get; set; } = new List<MachinerySettlementAdjustment>();
}
