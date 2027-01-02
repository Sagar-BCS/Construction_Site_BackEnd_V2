using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Domain.Entities;

/// <summary>Daily working, idle, no-work, or transfer session logged for a machine.</summary>
public sealed class MachineryLogSession
{
    public int SessionId { get; set; }
    public int MachineryId { get; set; }
    public int SiteId { get; set; }
    public int? DestinationSiteId { get; set; }
    public int? OperatorWorkerId { get; set; }
    public string? OperatorName { get; set; }
    public DateOnly LogDate { get; set; }
    public MachineryLogStatus LogStatus { get; set; }
    public string? WorkDescription { get; set; }
    public decimal? StartReading { get; set; }
    public decimal? EndReading { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public decimal? DieselAddedLiters { get; set; }
    public decimal? DieselCost { get; set; }
    public string? PhotoStorageKey { get; set; }
    public string? PhotoContentType { get; set; }
    public string? EndPhotoStorageKey { get; set; }
    public string? EndPhotoContentType { get; set; }
    public required string CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Machinery Machinery { get; set; } = null!;
    public ConstructionSite Site { get; set; } = null!;
    public ConstructionSite? DestinationSite { get; set; }
    public Worker? OperatorWorker { get; set; }
    public UserDetail CreatedByUser { get; set; } = null!;
}
