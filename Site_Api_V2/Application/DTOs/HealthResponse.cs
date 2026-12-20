namespace Site_Api_V2.Application.DTOs;

/// <summary>Health check response returned by GET /health.</summary>
public sealed record HealthResponse(
    string Status,
    string Service,
    DateTimeOffset Timestamp);
