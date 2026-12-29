namespace Site_Api_V2.Domain.Entities;

/// <summary>Labor contractor entity persisted in dbo.Contractors.</summary>
public sealed class Contractor
{
    public int ContractorId { get; set; }
    public required string ContractorName { get; set; }
    public string? Company { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Worker> Workers { get; set; } = [];
}
