namespace Site_Api_V2.Domain.Entities;

/// <summary>Join entity linking users to construction sites in dbo.UserSiteAssignments.</summary>
public sealed class UserSiteAssignment
{
    public required string UserId { get; set; }
    public int SiteId { get; set; }
    public DateTime AssignedOn { get; set; } = DateTime.UtcNow;

    public UserDetail User { get; set; } = null!;
    public ConstructionSite Site { get; set; } = null!;
}
