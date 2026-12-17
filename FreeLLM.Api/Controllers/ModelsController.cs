using FreeLLM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreeLLM.Api.Controllers;

/// <summary>
/// Models controller
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ModelsController : ControllerBase
{
    private readonly ProcessManager _processManager;

    public ModelsController(ProcessManager processManager)
    {
        _processManager = processManager;
    }

    /// <summary>
    /// Get available models
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        // For now, return a static list of models
        // In a real implementation, this would query free-llm API
        var models = new[]
        {
            new
            {
                id = "gpt-3.5-turbo",
                name = "GPT-3.5 Turbo",
                description = "Fast and capable model",
                created = DateTime.UtcNow,
                owned_by = "openai"
            },
            new
            {
                id = "gpt-4",
                name = "GPT-4",
                description = "Most capable model",
                created = DateTime.UtcNow,
                owned_by = "openai"
            },
            new
            {
                id = "llama-2-7b",
                name = "Llama 2 7B",
                description = "Meta's open-source model",
                created = DateTime.UtcNow,
                owned_by = "meta"
            }
        };

        return Ok(new
        {
            @object = "list",
            data = models
        });
    }
}