using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Manages construction sites and user/worker site assignments.</summary>
public interface ISitesService
{
    Task<PagedResult<SiteListItemResponse>> GetSitesAsync(
        int page,
        int pageSize,
        bool? isActive,
        string? search,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssignedSiteResponse>> GetMyAssignedSitesAsync(
        string userId,
        string role,
        CancellationToken cancellationToken = default);

    Task<Result<SiteDetailResponse>> GetSiteByIdAsync(int siteId, CancellationToken cancellationToken = default);

    Task<Result<SiteDetailResponse>> CreateSiteAsync(
        CreateSiteRequest request,
        string createdByUserId,
        CancellationToken cancellationToken = default);

    Task<Result<SiteDetailResponse>> UpdateSiteAsync(
        int siteId,
        UpdateSiteRequest request,
        string modifiedByUserId,
        CancellationToken cancellationToken = default);

    Task<Result<SiteDetailResponse>> UpdateSiteStatusAsync(
        int siteId,
        bool? isActive,
        string modifiedByUserId,
        CancellationToken cancellationToken = default);

    Task<Result<SiteUserAssignmentsResponse>> GetSiteUsersAsync(
        int siteId,
        CancellationToken cancellationToken = default);

    Task<Result<SiteUserAssignmentsResponse>> UpdateSiteUsersAsync(
        int siteId,
        UpdateSiteUsersRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<SiteWorkerAssignmentsResponse>> GetSiteWorkersAsync(
        int siteId,
        CancellationToken cancellationToken = default);

    Task<Result<SiteWorkerAssignmentsResponse>> UpdateSiteWorkersAsync(
        int siteId,
        UpdateSiteWorkersRequest request,
        CancellationToken cancellationToken = default);
}
