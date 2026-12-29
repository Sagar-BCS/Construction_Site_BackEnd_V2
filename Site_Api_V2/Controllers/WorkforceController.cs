using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Controllers;

/// <summary>Workforce endpoints covering Users, Workers and KYC Documents, Subcategories, and Contractors.</summary>
[ApiController]
[Route("api/v2/workforce")]
[Authorize]
public sealed class WorkforceController(
    IWorkforceService workforceService,
    ICurrentUserService currentUser) : ControllerBase
{
    // =========================================================================
    // Users
    // =========================================================================

    /// <summary>Returns paginated users filtered by role, assigned site, or search query (Admin / SuperAdmin).</summary>
    [HttpGet("users")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<PagedResult<UserListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserListItemResponse>>> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? role = null,
        [FromQuery] int? siteId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetUsersAsync(
            currentUser.Role ?? string.Empty,
            page,
            pageSize,
            role,
            siteId,
            search,
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns full details for a single user (Admin / SuperAdmin).</summary>
    [HttpGet("users/{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailResponse>> GetUserById(
        string id,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetUserByIdAsync(currentUser.Role ?? string.Empty, id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a user with a unique GUID-based ID and optional profile/Aadhar photos stored outside wwwroot.</summary>
    [HttpPost("users")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailResponse>> CreateUser(
        [FromForm] CreateUserRequest request,
        IFormFile? userPhoto = null,
        IFormFile? aadharPhoto = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.CreateUserAsync(
            currentUser.UserId ?? string.Empty,
            currentUser.Role ?? string.Empty,
            request,
            userPhoto,
            aadharPhoto,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetUserById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Updates an existing user profile and optional photos (returns 404 when missing, 409 on email collision).</summary>
    [HttpPut("users/{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailResponse>> UpdateUser(
        string id,
        [FromForm] UpdateUserRequest request,
        IFormFile? userPhoto = null,
        IFormFile? aadharPhoto = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.UpdateUserAsync(
            currentUser.Role ?? string.Empty,
            id,
            request,
            userPhoto,
            aadharPhoto,
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Streams an authorized user profile or Aadhar photo from outside-wwwroot storage.</summary>
    [HttpGet("users/{id}/photos/{kind}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserPhoto(
        string id,
        string kind,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetUserPhotoAsync(
            currentUser.UserId ?? string.Empty,
            currentUser.Role ?? string.Empty,
            id,
            kind,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return PhysicalFile(result.Value!.PhysicalPath, result.Value.ContentType);
    }

    // =========================================================================
    // Workers & Documents
    // =========================================================================

    /// <summary>Returns paginated workers (Supervisor/Manager scoped to their assigned sites).</summary>
    [HttpGet("workers")]
    [ProducesResponseType<PagedResult<WorkerListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<WorkerListItemResponse>>> GetWorkers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? siteId = null,
        [FromQuery] int? subcategoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetWorkersAsync(
            currentUser.UserId ?? string.Empty,
            currentUser.Role ?? string.Empty,
            page,
            pageSize,
            siteId,
            subcategoryId,
            search,
            isActive,
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns full details for a worker (site-scoped for Supervisor/Manager).</summary>
    [HttpGet("workers/{id:int}")]
    [ProducesResponseType<WorkerDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkerDetailResponse>> GetWorkerById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetWorkerByIdAsync(
            currentUser.UserId ?? string.Empty,
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a new worker (Admin / SuperAdmin).</summary>
    [HttpPost("workers")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<WorkerDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkerDetailResponse>> CreateWorker(
        [FromBody] UpsertWorkerRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.CreateWorkerAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetWorkerById), new { id = result.Value!.WorkerId }, result.Value);
    }

    /// <summary>Updates an existing worker (Admin / SuperAdmin).</summary>
    [HttpPut("workers/{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<WorkerDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkerDetailResponse>> UpdateWorker(
        int id,
        [FromBody] UpsertWorkerRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.UpdateWorkerAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Soft-deactivates a worker (Admin / SuperAdmin).</summary>
    [HttpDelete("workers/{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteWorker(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.DeleteWorkerAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Uploads a KYC document for a worker outside wwwroot (Admin / SuperAdmin).</summary>
    [HttpPost("workers/{id:int}/documents")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<WorkerDocumentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkerDocumentResponse>> UploadWorkerDocument(
        int id,
        IFormFile file,
        [FromForm] string documentType,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.UploadWorkerDocumentAsync(id, documentType, file, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(
            nameof(DownloadWorkerDocument),
            new { documentId = result.Value!.DocumentId },
            result.Value);
    }

    /// <summary>Lists document metadata for a worker (site-scoped for Supervisor/Manager).</summary>
    [HttpGet("workers/{id:int}/documents")]
    [ProducesResponseType<IReadOnlyList<WorkerDocumentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<WorkerDocumentResponse>>> GetWorkerDocuments(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetWorkerDocumentsAsync(
            currentUser.UserId ?? string.Empty,
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Downloads an authorized worker document via verified outside-wwwroot storage path.</summary>
    [HttpGet("workers/documents/{documentId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadWorkerDocument(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.DownloadWorkerDocumentAsync(
            currentUser.UserId ?? string.Empty,
            currentUser.Role ?? string.Empty,
            documentId,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return PhysicalFile(result.Value!.PhysicalPath, result.Value.ContentType, result.Value.FileName);
    }

    /// <summary>Deletes a worker document record and its stored file (Admin / SuperAdmin).</summary>
    [HttpDelete("workers/documents/{documentId:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteWorkerDocument(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.DeleteWorkerDocumentAsync(documentId, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    // =========================================================================
    // Subcategories
    // =========================================================================

    /// <summary>Returns active trade subcategories (all active items when search is empty).</summary>
    [HttpGet("subcategories")]
    [ProducesResponseType<IReadOnlyList<SubcategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubcategoryResponse>>> GetSubcategories(
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var items = await workforceService.GetSubcategoriesAsync(search, cancellationToken);
        return Ok(items);
    }

    /// <summary>Finds or creates a trade subcategory, trimming whitespace and rejecting wildcard values.</summary>
    [HttpPost("subcategories/find-or-create")]
    [ProducesResponseType<SubcategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<SubcategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubcategoryResponse>> FindOrCreateSubcategory(
        [FromBody] FindOrCreateSubcategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.FindOrCreateSubcategoryAsync(request.SubcategoryName, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return result.Value!.Created
            ? StatusCode(StatusCodes.Status201Created, result.Value.Subcategory)
            : Ok(result.Value.Subcategory);
    }

    // =========================================================================
    // Contractors
    // =========================================================================

    /// <summary>Returns paginated labor contractors.</summary>
    [HttpGet("contractors")]
    [ProducesResponseType<PagedResult<ContractorResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ContractorResponse>>> GetContractors(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetContractorsAsync(page, pageSize, search, isActive, cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns a single contractor by ID.</summary>
    [HttpGet("contractors/{id:int}")]
    [ProducesResponseType<ContractorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractorResponse>> GetContractorById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.GetContractorByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a contractor (Admin / SuperAdmin).</summary>
    [HttpPost("contractors")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<ContractorResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ContractorResponse>> CreateContractor(
        [FromBody] UpsertContractorRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.CreateContractorAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetContractorById), new { id = result.Value!.ContractorId }, result.Value);
    }

    /// <summary>Updates a contractor (Admin / SuperAdmin).</summary>
    [HttpPut("contractors/{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<ContractorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractorResponse>> UpdateContractor(
        int id,
        [FromBody] UpsertContractorRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.UpdateContractorAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Soft-deactivates a contractor (Admin / SuperAdmin).</summary>
    [HttpDelete("contractors/{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteContractor(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await workforceService.DeleteContractorAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    private ActionResult ToProblem(ApiError error) =>
        Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: error.StatusCode,
            instance: HttpContext.Request.Path);
}
