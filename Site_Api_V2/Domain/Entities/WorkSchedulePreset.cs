namespace Site_Api_V2.Domain.Entities;

/// <summary>Reusable shift preset persisted in dbo.WorkSchedulePresets.</summary>
public sealed class WorkSchedulePreset
{
    public int PresetId { get; set; }
    public required string Label { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? UserId { get; set; }
    public int? SiteId { get; set; }
    public bool IsDefault { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public UserDetail? User { get; set; }
    public ConstructionSite? Site { get; set; }
}
