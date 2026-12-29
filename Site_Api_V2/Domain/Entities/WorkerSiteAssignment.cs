namespace Site_Api_V2.Domain.Entities;

/// <summary>Join entity linking workers to construction sites in dbo.WorkerSiteAssignments.</summary>
public sealed class WorkerSiteAssignment
{
    public int WorkerId { get; set; }
    public int SiteId { get; set; }
    public DateTime AssignedOn { get; set; } = DateTime.UtcNow;

    public Worker Worker { get; set; } = null!;
    public ConstructionSite Site { get; set; } = null!;
}
