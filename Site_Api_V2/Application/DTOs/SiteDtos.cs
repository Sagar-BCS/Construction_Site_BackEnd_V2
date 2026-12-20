using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Application.DTOs;

/// <summary>Summary item returned in paginated GET /api/v2/sites responses.</summary>
public sealed record SiteListItemResponse(
    int SiteId,
    string SiteName,
    string Location,
    string? SupervisorId,
    string? SupervisorName,
    string? ManagerId,
    string? ManagerName,
    int AssignedUserCount,
    int AssignedWorkerCount,
    bool IsActive,
    DateTimeOffset CreatedAt);

/// <summary>Lightweight site option returned by GET /api/v2/sites/my-assigned.</summary>
public sealed record AssignedSiteResponse(
    int SiteId,
    string SiteName,
    string Location,
    bool IsActive);

/// <summary>Full site details returned by GET /api/v2/sites/{id} and create/update endpoints.</summary>
public sealed record SiteDetailResponse(
    int SiteId,
    string SiteName,
    string Location,
    string? GoogleMapsUrl,
    decimal? Latitude,
    decimal? Longitude,
    string? Description,
    string? SupervisorId,
    string? SupervisorName,
    string? ManagerId,
    string? ManagerName,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

/// <summary>Payload for POST /api/v2/sites.</summary>
public sealed record CreateSiteRequest
{
    [Required, MaxLength(200)]
    public required string SiteName { get; init; }

    [Required, MaxLength(300)]
    public required string Location { get; init; }

    [MaxLength(1000)]
    public string? GoogleMapsUrl { get; init; }

    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    [MaxLength(50)]
    public string? SupervisorId { get; init; }
}

/// <summary>Payload for PUT /api/v2/sites/{id}.</summary>
public sealed record UpdateSiteRequest
{
    [Required, MaxLength(200)]
    public required string SiteName { get; init; }

    [Required, MaxLength(300)]
    public required string Location { get; init; }

    [MaxLength(1000)]
    public string? GoogleMapsUrl { get; init; }

    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    [MaxLength(50)]
    public string? SupervisorId { get; init; }
}

/// <summary>Optional explicit status payload for PATCH /api/v2/sites/{id}/status.</summary>
public sealed record UpdateSiteStatusRequest
{
    /// <summary>When null, toggles the current active status.</summary>
    public bool? IsActive { get; init; }
}

/// <summary>User entry shown in site assignment dual-list responses.</summary>
public sealed record SiteAssignedUserResponse(
    string Id,
    string FullName,
    string Email,
    string Role,
    string? CurrentSiteName,
    IReadOnlyList<string> CurrentSiteNames);

/// <summary>Assigned and available users for a site.</summary>
public sealed record SiteUserAssignmentsResponse(
    int SiteId,
    IReadOnlyList<SiteAssignedUserResponse> AssignedUsers,
    IReadOnlyList<SiteAssignedUserResponse> AvailableUsers);

/// <summary>Payload for PUT /api/v2/sites/{siteId}/users.</summary>
public sealed record UpdateSiteUsersRequest
{
    [Required]
    public required IReadOnlyList<string> UserIds { get; init; }
}

/// <summary>Worker summary placeholder for site-worker assignments (populated in CP2.4).</summary>
public sealed record SiteWorkerSummaryResponse(
    int WorkerId,
    string FullName,
    string Category,
    string? SubcategoryName);

/// <summary>Assigned and available workers for a site.</summary>
public sealed record SiteWorkerAssignmentsResponse(
    int SiteId,
    IReadOnlyList<int> AssignedWorkerIds,
    IReadOnlyList<SiteWorkerSummaryResponse> AssignedWorkers,
    IReadOnlyList<SiteWorkerSummaryResponse> AvailableWorkers);

/// <summary>Payload for PUT /api/v2/sites/{siteId}/workers.</summary>
public sealed record UpdateSiteWorkersRequest
{
    [Required]
    public required IReadOnlyList<int> WorkerIds { get; init; }
}
