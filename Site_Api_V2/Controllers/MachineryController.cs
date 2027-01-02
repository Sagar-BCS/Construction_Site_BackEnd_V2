using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Controllers;

/// <summary>Machinery catalog, equipment types, billing configuration, and authorized photo endpoints.</summary>
[ApiController]
[Route("api/v2/machinery")]
[Authorize]
public sealed class MachineryController(
    IMachineryService machineryService,
    ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Returns paginated machinery filtered by active status, type, billing mode, or search text.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<MachineryListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MachineryListItemResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? isActive = null,
        [FromQuery] int? typeId = null,
        [FromQuery] BillingMode? billingMode = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetMachineryAsync(
            page,
            pageSize,
            isActive,
            typeId,
            billingMode,
            search,
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns full machinery details including billing configuration.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<MachineryDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MachineryDetailResponse>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetMachineryByIdAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a machinery item with billing mode and rate configuration (Admin / SuperAdmin).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<MachineryDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryDetailResponse>> Create(
        [FromBody] UpsertMachineryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.CreateMachineryAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.MachineryId }, result.Value);
    }

    /// <summary>Updates a machinery item and its billing configuration (Admin / SuperAdmin).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<MachineryDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryDetailResponse>> Update(
        int id,
        [FromBody] UpsertMachineryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.UpdateMachineryAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Soft-deactivates a machinery item (Admin / SuperAdmin).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.DeleteMachineryAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Uploads or replaces a machinery photo outside wwwroot (Admin / SuperAdmin).</summary>
    [HttpPost("{id:int}/photo")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<MachineryDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MachineryDetailResponse>> UploadPhoto(
        int id,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.UploadPhotoAsync(id, file, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Streams an authorized machinery photo from outside-wwwroot storage.</summary>
    [HttpGet("{id:int}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPhoto(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetPhotoAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return PhysicalFile(result.Value!.PhysicalPath, result.Value.ContentType);
    }

    /// <summary>Lists machinery equipment types.</summary>
    [HttpGet("types")]
    [ProducesResponseType<IReadOnlyList<MachineryTypeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MachineryTypeResponse>>> GetTypes(
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var types = await machineryService.GetTypesAsync(isActive, cancellationToken);
        return Ok(types);
    }

    /// <summary>Creates a machinery type with case-insensitive duplicate conflict check (Admin / SuperAdmin).</summary>
    [HttpPost("types")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<MachineryTypeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryTypeResponse>> CreateType(
        [FromBody] UpsertMachineryTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.CreateTypeAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetTypes), new { id = result.Value!.MachineryTypeId }, result.Value);
    }

    /// <summary>Updates a machinery type (Admin / SuperAdmin).</summary>
    [HttpPut("types/{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType<MachineryTypeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryTypeResponse>> UpdateType(
        int id,
        [FromBody] UpsertMachineryTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.UpdateTypeAsync(id, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Deletes an unreferenced machinery type, returning 409 Conflict if in use (Admin / SuperAdmin).</summary>
    [HttpDelete("types/{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteType(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.DeleteTypeAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Returns the currently open Working session for a machine, if any.</summary>
    [HttpGet("{id:int}/in-progress")]
    [ProducesResponseType<MachineryInProgressResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MachineryInProgressResponse>> GetInProgress(
        int id,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetInProgressSessionAsync(id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Returns distinct operator autocomplete suggestions from recent logs and site workers.</summary>
    [HttpGet("{id:int}/operators")]
    [ProducesResponseType<IReadOnlyList<MachineryOperatorOptionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MachineryOperatorOptionResponse>>> GetOperators(
        int id,
        [FromQuery] int? siteId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetOperatorsAsync(id, siteId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Starts an open Working machinery log session with optional meter reading and start photo (Supervisor / Manager / Admin / SuperAdmin).</summary>
    [HttpPost("{id:int}/logs/start")]
    [Authorize(Roles = "Supervisor,Manager,Admin,SuperAdmin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<MachineryLogItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryLogItemResponse>> StartSession(
        int id,
        [FromForm] StartMachinerySessionRequest request,
        IFormFile? photo = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await machineryService.StartSessionAsync(id, userId, role, request, photo, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetLogs), new { id }, result.Value);
    }

    /// <summary>Ends an open Working machinery log session with reading validation, diesel cost, and optional end photo (Supervisor / Manager / Admin / SuperAdmin).</summary>
    [HttpPut("logs/{sessionId:int}/end")]
    [Authorize(Roles = "Supervisor,Manager,Admin,SuperAdmin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<MachineryLogItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryLogItemResponse>> EndSession(
        int sessionId,
        [FromForm] EndMachinerySessionRequest request,
        IFormFile? photo = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await machineryService.EndSessionAsync(sessionId, userId, role, request, photo, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Logs an Idle, NoWork, or site Transfer day status for a machine (Supervisor / Manager / Admin / SuperAdmin).</summary>
    [HttpPost("{id:int}/logs/day-status")]
    [Authorize(Roles = "Supervisor,Manager,Admin,SuperAdmin")]
    [ProducesResponseType<MachineryLogItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MachineryLogItemResponse>> LogDayStatus(
        int id,
        [FromBody] LogMachineryDayStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await machineryService.LogDayStatusAsync(id, userId, role, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(nameof(GetLogs), new { id }, result.Value);
    }

    /// <summary>Streams an authorized start or end photo attached to a machinery log session from outside-wwwroot storage.</summary>
    [HttpGet("logs/{sessionId:int}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLogPhoto(
        int sessionId,
        [FromQuery] string? kind = null,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetLogPhotoAsync(sessionId, kind, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return PhysicalFile(result.Value!.PhysicalPath, result.Value.ContentType);
    }

    /// <summary>Returns paginated log sessions for a machine with SARGable date filtering.</summary>
    [HttpGet("{id:int}/logs")]
    [ProducesResponseType<PagedResult<MachineryLogItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<MachineryLogItemResponse>>> GetLogs(
        int id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? siteId = null,
        [FromQuery] MachineryLogStatus? status = null,
        [FromQuery] string? fromDate = null,
        [FromQuery] string? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var role = currentUser.Role ?? string.Empty;
        var result = await machineryService.GetLogsAsync(
            id,
            userId,
            role,
            page,
            pageSize,
            siteId,
            status,
            fromDate,
            toDate,
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Lists monthly bonus or deduction settlement adjustments for a machine.</summary>
    [HttpGet("{id:int}/settlement-adjustments")]
    [ProducesResponseType<IReadOnlyList<MachinerySettlementAdjustmentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MachinerySettlementAdjustmentResponse>>> GetSettlementAdjustments(
        int id,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.GetSettlementAdjustmentsAsync(id, year, month, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Creates a monthly settlement bonus or deduction adjustment (Manager / Admin / SuperAdmin).</summary>
    [HttpPost("{id:int}/settlement-adjustments")]
    [Authorize(Roles = "Manager,Admin,SuperAdmin")]
    [ProducesResponseType<MachinerySettlementAdjustmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MachinerySettlementAdjustmentResponse>> CreateSettlementAdjustment(
        int id,
        [FromBody] CreateMachinerySettlementAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? string.Empty;
        var result = await machineryService.CreateSettlementAdjustmentAsync(id, userId, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return ToProblem(result.Error!);
        }

        return CreatedAtAction(
            nameof(GetSettlementAdjustments),
            new { id, year = result.Value!.BillingYear, month = result.Value.BillingMonth },
            result.Value);
    }

    /// <summary>Deletes a monthly settlement adjustment (Manager / Admin / SuperAdmin).</summary>
    [HttpDelete("{id:int}/settlement-adjustments/{adjustmentId:int}")]
    [Authorize(Roles = "Manager,Admin,SuperAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSettlementAdjustment(
        int id,
        int adjustmentId,
        CancellationToken cancellationToken = default)
    {
        var result = await machineryService.DeleteSettlementAdjustmentAsync(id, adjustmentId, cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    private ActionResult ToProblem(ApiError error) =>
        Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: error.StatusCode,
            instance: HttpContext.Request.Path);
}
