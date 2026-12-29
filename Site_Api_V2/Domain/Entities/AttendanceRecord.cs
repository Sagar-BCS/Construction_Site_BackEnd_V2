namespace Site_Api_V2.Domain.Entities;

/// <summary>Daily attendance check-in/check-out record persisted in dbo.AttendanceRecords.</summary>
public sealed class AttendanceRecord
{
    public int AttendanceId { get; set; }
    public required string UserId { get; set; }
    public int SiteId { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public string Status { get; set; } = "Checked In";
    public int? WorkedMinutes { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public UserDetail User { get; set; } = null!;
    public ConstructionSite Site { get; set; } = null!;
}
