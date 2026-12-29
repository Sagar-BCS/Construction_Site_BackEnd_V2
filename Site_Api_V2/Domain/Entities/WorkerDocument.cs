namespace Site_Api_V2.Domain.Entities;

/// <summary>KYC / identification document stored outside wwwroot for a worker.</summary>
public sealed class WorkerDocument
{
    public int DocumentId { get; set; }
    public int WorkerId { get; set; }
    public required string DocumentType { get; set; }
    public required string FileName { get; set; }
    public required string StorageKey { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Worker Worker { get; set; } = null!;
}
