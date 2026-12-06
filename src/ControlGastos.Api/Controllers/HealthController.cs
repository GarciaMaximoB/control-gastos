using ControlGastos.Core.Health;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ControlGastos.Api.Controllers;

public sealed record HealthResponse(string Status, string Database);

// The status page checks it before anyone has logged in.
[AllowAnonymous]
[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    private readonly HealthService _healthService;

    public HealthController(HealthService healthService)
    {
        _healthService = healthService;
    }

    [HttpGet]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var report = await _healthService.CheckAsync(cancellationToken);

        var response = new HealthResponse(
            Status: report.IsHealthy ? "healthy" : "unhealthy",
            Database: report.DatabaseReachable ? "reachable" : "unreachable");

        return report.IsHealthy
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}
