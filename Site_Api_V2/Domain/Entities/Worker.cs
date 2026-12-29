using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Domain.Entities;

/// <summary>Site worker entity persisted in dbo.Workers.</summary>
public sealed class Worker
{
    public int WorkerId { get; set; }
    public required string Name { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public required string PhoneNumber { get; set; }
    public WorkerCategory WorkerCategory { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public string? BankAccountNumber { get; set; }
    public string? BankIfscCode { get; set; }
    public string? BankName { get; set; }
    public int? ContractorId { get; set; }
    public int? SubcategoryId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Contractor? Contractor { get; set; }
    public WorkerSubcategory? Subcategory { get; set; }
    public ICollection<WorkerDocument> Documents { get; set; } = [];
    public ICollection<WorkerSiteAssignment> SiteAssignments { get; set; } = [];
}
