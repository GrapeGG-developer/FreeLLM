using FreeLLM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreeLLM.Api.Controllers;

/// <summary>
/// Process management controller
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProcessController : ControllerBase
{
    private readonly ProcessManager _processManager;
    private readonly ILogger<ProcessController> _logger;

    public ProcessController(ProcessManager processManager, ILogger<ProcessController> logger)
    {
        _processManager = processManager;
        _logger = logger;
    }

    /// <summary>
    /// Get process status
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetStatus()
    {
        var status = await _processManager.GetStatusAsync();
        return Ok(status);
    }

    /// <summary>
    /// Start free-llm process
    /// </summary>
    [HttpPost("start")]
    public async Task<IActionResult> Start()
    {
        _logger.LogInformation("Starting free-llm process");
        var success = await _processManager.StartAsync();
        return success ? Ok(new { message = "Process started successfully" }) : BadRequest(new { error = "Failed to start process" });
    }

    /// <summary>
    /// Stop free-llm process
    /// </summary>
    [HttpPost("stop")]
    public IActionResult Stop()
    {
        _logger.LogInformation("Stopping free-llm process");
        _processManager.StopProcess();
        return Ok(new { message = "Process stopped successfully" });
    }

    /// <summary>
    /// Restart free-llm process
    /// </summary>
    [HttpPost("restart")]
    public async Task<IActionResult> Restart()
    {
        _logger.LogInformation("Restarting free-llm process");
        var success = await _processManager.RestartAsync();
        return success ? Ok(new { message = "Process restarted successfully" }) : BadRequest(new { error = "Failed to restart process" });
    }
}