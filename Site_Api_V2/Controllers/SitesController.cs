using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Controllers;

/// <summary>Construction site CRUD and user/worker assignment endpoints.</summary>
[ApiController]
[Route("api/v2/sites")]
[Authorize]
public sealed class SitesController(
    ISitesService sitesService,
    ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Returns paginated construction sites with optional active-status and search filters.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<SiteListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<SiteListItemResponse>>> GetSites(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await sitesService.GetSitesAsync(page, pageSize, isActive, search, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns active sites accessible to the authenticated user based on their role and assignments.</summary>
    [HttpGet("my-assigned")]
    [ProducesResponseType<IReadOnlyList<AssignedSiteResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AssignedSiteResponse>>> GetMyAssigned(
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var sites = await sitesService.GetMyAssignedSitesAsync(userId, role, cancellationToken);
        return Ok(sites);
    }

    /// <summary>Returns full details for a single construction site.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<SiteDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteDetailResponse>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await sitesService.GetSiteByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a new construction site (Admin / SuperAdmin only).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<SiteDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SiteDetailResponse>> Create(
        [FromBody] CreateSiteRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var result = await sitesService.CreateSiteAsync(request, userId, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.SiteId }, result.Value);
    }

    /// <summary>Updates an existing construction site (Admin / SuperAdmin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<SiteDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteDetailResponse>> Update(
        int id,
        [FromBody] UpdateSiteRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var result = await sitesService.UpdateSiteAsync(id, request, userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Toggles or explicitly updates a site's IsActive status (Admin / SuperAdmin only).</summary>
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<SiteDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteDetailResponse>> UpdateStatus(
        int id,
        [FromBody] UpdateSiteStatusRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var result = await sitesService.UpdateSiteStatusAsync(id, request?.IsActive, userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Lists users currently assigned to the site and eligible available users.</summary>
    [HttpGet("{siteId:int}/users")]
    [Authorize(Roles = "Admin,SuperAdmin,Manager")]
    [ProducesResponseType<SiteUserAssignmentsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteUserAssignmentsResponse>> GetSiteUsers(
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var result = await sitesService.GetSiteUsersAsync(siteId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Updates user assignments for a site, enforcing max 1 Supervisor and max 1 Manager per site while allowing multi-site Managers.</summary>
    [HttpPut("{siteId:int}/users")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<SiteUserAssignmentsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SiteUserAssignmentsResponse>> UpdateSiteUsers(
        int siteId,
        [FromBody] UpdateSiteUsersRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await sitesService.UpdateSiteUsersAsync(siteId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Lists worker assignments for a site.</summary>
    [HttpGet("{siteId:int}/workers")]
    [Authorize(Roles = "Admin,SuperAdmin,Manager,Supervisor")]
    [ProducesResponseType<SiteWorkerAssignmentsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteWorkerAssignmentsResponse>> GetSiteWorkers(
        int siteId,
        CancellationToken cancellationToken = default)
    {
        var result = await sitesService.GetSiteWorkersAsync(siteId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Replaces worker assignments for a site using validated, deduplicated worker IDs.</summary>
    [HttpPut("{siteId:int}/workers")]
    [Authorize(Roles = "Admin,SuperAdmin,Manager")]
    [ProducesResponseType<SiteWorkerAssignmentsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteWorkerAssignmentsResponse>> UpdateSiteWorkers(
        int siteId,
        [FromBody] UpdateSiteWorkersRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await sitesService.UpdateSiteWorkersAsync(siteId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    private ActionResult ToProblem(ApiError error) =>
        Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: error.StatusCode,
            instance: HttpContext.Request.Path);
}
