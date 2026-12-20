namespace Site_Api_V2.Domain.Entities;

/// <summary>Structured application log entry persisted by Serilog in dbo.Logs.</summary>
public sealed class AppLog
{
    public int Id { get; set; }
    public string? Message { get; set; }
    public string? MessageTemplate { get; set; }
    public string? Level { get; set; }
    public DateTime TimeStamp { get; set; }
    public string? Exception { get; set; }
    public string? Properties { get; set; }
}
