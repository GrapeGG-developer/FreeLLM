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
        _logger.LogInformation("Запрос: запуск free-llm");
        var success = await _processManager.StartAsync();
        if (success) return Ok(new { message = "Процесс запущен" });
        _logger.LogWarning("Не удалось запустить free-llm");
        return BadRequest(new { error = "Не удалось запустить процесс" });
    }

    /// <summary>
    /// Stop free-llm process
    /// </summary>
    [HttpPost("stop")]
    public IActionResult Stop()
    {
        _logger.LogInformation("Запрос: остановка free-llm");
        _processManager.StopProcess();
        return Ok(new { message = "Процесс остановлен" });
    }

    /// <summary>
    /// Restart free-llm process
    /// </summary>
    [HttpPost("restart")]
    public async Task<IActionResult> Restart()
    {
        _logger.LogInformation("Запрос: перезапуск free-llm");
        var success = await _processManager.RestartAsync();
        if (success) return Ok(new { message = "Процесс перезапущен" });
        _logger.LogWarning("Не удалось перезапустить free-llm");
        return BadRequest(new { error = "Не удалось перезапустить процесс" });
    }
}
