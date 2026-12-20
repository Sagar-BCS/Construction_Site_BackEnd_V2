namespace Site_Api_V2.Domain.Entities;

/// <summary>Dynamic navigation menu item persisted in dbo.MenuItems.</summary>
public sealed class MenuItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Route { get; set; }
    public required string Icon { get; set; }
    public required string Roles { get; set; }
    public int DisplayOrder { get; set; }
    public string? GroupName { get; set; }
    public bool IsActive { get; set; } = true;
}
