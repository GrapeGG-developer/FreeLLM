using System.Text.Json.Serialization;

namespace FreeLLM.Api.Models;

/// <summary>
/// Completion request model
/// </summary>
public class CompletionRequest
{
    [JsonPropertyName("model")]
    public required string Model { get; set; }

    [JsonPropertyName("prompt")]
    public required string Prompt { get; set; }

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; } = 100;

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; } = 0.7;

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = false;
}