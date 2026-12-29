namespace Site_Api_V2.Domain.Entities;

/// <summary>Trade / skill subcategory persisted in dbo.WorkerSubcategories.</summary>
public sealed class WorkerSubcategory
{
    public int SubcategoryId { get; set; }
    public required string SubcategoryName { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Worker> Workers { get; set; } = [];
}
