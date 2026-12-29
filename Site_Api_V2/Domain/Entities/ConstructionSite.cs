namespace Site_Api_V2.Domain.Entities;

/// <summary>Construction site entity persisted in dbo.ConstructionSites.</summary>
public sealed class ConstructionSite
{
    public int SiteId { get; set; }
    public required string SiteName { get; set; }
    public required string Location { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? Description { get; set; }
    public string? SupervisorId { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public bool IsActive { get; set; } = true;

    public UserDetail? Supervisor { get; set; }
    public ICollection<UserSiteAssignment> UserAssignments { get; set; } = [];
    public ICollection<WorkerSiteAssignment> WorkerAssignments { get; set; } = [];
    public ICollection<WorkSchedule> WorkSchedules { get; set; } = [];
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
}
