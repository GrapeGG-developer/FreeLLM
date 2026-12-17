using FreeLLM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreeLLM.Api.Controllers;

/// <summary>
/// Health check controller
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly ProcessManager _processManager;
    private readonly Config _config;

    public HealthController(ProcessManager processManager, Config config)
    {
        _processManager = processManager;
        _config = config;
    }

    /// <summary>
    /// Get health status
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var isServerUp = await _processManager.IsServerRunningAsync();

        var response = new
        {
            ok = isServerUp,
            status = isServerUp ? "running" : "offline",
            port = _config.Port,
            dashboard_url = _config.DashboardUrl,
            timestamp = DateTime.UtcNow
        };

        return Ok(response);
    }
}