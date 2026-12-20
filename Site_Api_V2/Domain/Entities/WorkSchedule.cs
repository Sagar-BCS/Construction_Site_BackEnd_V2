namespace Site_Api_V2.Domain.Entities;

/// <summary>Daily shift schedule persisted in dbo.WorkSchedules.</summary>
public sealed class WorkSchedule
{
    public int ScheduleId { get; set; }
    public int SiteId { get; set; }
    public DateOnly ScheduleDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ConstructionSite Site { get; set; } = null!;
}
