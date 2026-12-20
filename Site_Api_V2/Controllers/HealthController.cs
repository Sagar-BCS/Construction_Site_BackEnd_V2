using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Controllers;

/// <summary>Provides service liveness and status endpoints.</summary>
[ApiController]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    /// <summary>Returns service health status.</summary>
    [HttpGet("/health")]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    public ActionResult<HealthResponse> GetHealth() =>
        Ok(new HealthResponse("Healthy", "Site_Api_V2", DateTimeOffset.UtcNow));
}
