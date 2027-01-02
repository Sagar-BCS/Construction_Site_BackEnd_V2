namespace Site_Api_V2.Domain.Entities;

/// <summary>Monthly bonus or deduction adjustment applied during machinery settlement.</summary>
public sealed class MachinerySettlementAdjustment
{
    public int AdjustmentId { get; set; }
    public int MachineryId { get; set; }
    public int BillingYear { get; set; }
    public int BillingMonth { get; set; }
    public required string Title { get; set; }
    public decimal AmountDelta { get; set; }
    public string? Notes { get; set; }
    public required string CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Machinery Machinery { get; set; } = null!;
    public UserDetail CreatedByUser { get; set; } = null!;
}
