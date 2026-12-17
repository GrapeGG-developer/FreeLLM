using FreeLLM.Api.Models;
using FreeLLM.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreeLLM.Api.Controllers;

/// <summary>
/// Completions controller
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CompletionsController : ControllerBase
{
    private readonly ProcessManager _processManager;
    private readonly ILogger<CompletionsController> _logger;

    public CompletionsController(ProcessManager processManager, ILogger<CompletionsController> logger)
    {
        _processManager = processManager;
        _logger = logger;
    }

    /// <summary>
    /// Create completion
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateCompletion([FromBody] CompletionRequest request)
    {
        if (!await _processManager.IsServerRunningAsync())
        {
            return BadRequest(new { error = "free-llm server is not running" });
        }

        try
        {
            // For now, return a mock response
            // In a real implementation, this would call free-llm API
            var response = new CompletionResponse
            {
                Id = $"cmpl-{Guid.NewGuid().ToString().Substring(0, 8)}",
                Created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Model = request.Model,
                Choices = new List<CompletionResponse.Choice>
                {
                    new CompletionResponse.Choice
                    {
                        Index = 0,
                        Text = "This is a mock response from the FreeLLM API.",
                        FinishReason = "stop"
                    }
                },
                Usage = new CompletionResponse.CompletionUsage
                {
                    PromptTokens = request.Prompt.Length,
                    CompletionTokens = 10,
                    TotalTokens = request.Prompt.Length + 10
                }
            };

            _logger.LogInformation("Created completion for model: {Model}", request.Model);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating completion");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}