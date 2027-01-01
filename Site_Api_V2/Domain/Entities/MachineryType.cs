namespace Site_Api_V2.Domain.Entities;

/// <summary>Machinery equipment category persisted in dbo.MachineryTypes.</summary>
public sealed class MachineryType
{
    public int MachineryTypeId { get; set; }
    public required string TypeName { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Machinery> Machinery { get; set; } = [];
}
