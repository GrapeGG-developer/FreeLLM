using System.Text.Json.Serialization;

namespace FreeLLM.Api.Models;

/// <summary>
/// Server status response
/// </summary>
public class ServerStatus
{
    [JsonPropertyName("ok")]
    public bool IsOk { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "offline";

    [JsonPropertyName("port")]
    public int Port { get; set; }

    [JsonPropertyName("dashboard_url")]
    public string DashboardUrl { get; set; } = "";

    [JsonPropertyName("pid")]
    public int? ProcessId { get; set; }

    [JsonPropertyName("uptime")]
    public double Uptime { get; set; }

    [JsonPropertyName("restart_count")]
    public int RestartCount { get; set; }

    [JsonPropertyName("last_error")]
    public string? LastError { get; set; }

    [JsonPropertyName("connected_clients")]
    public int ConnectedClients { get; set; }
}