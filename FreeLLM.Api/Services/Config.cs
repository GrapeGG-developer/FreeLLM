using System.Diagnostics;
using System.Text.Json;

namespace FreeLLM.Api.Services;

/// <summary>
/// Configuration service for FreeLLM API
/// </summary>
public class Config
{
    private static Config? _instance;

    public string? FreeLlmPath { get; private set; }
    public string WorkDir { get; private set; } = Environment.CurrentDirectory;
    public string Host { get; private set; } = "127.0.0.1";
    public int Port { get; private set; } = 4000;

    public string DashboardUrl => $"http://{Host}:{Port}";
    public string HealthUrl => $"{DashboardUrl}/health";

    private Config()
    {
        LoadConfig();
    }

    public static Config GetConfig()
    {
        if (_instance == null)
        {
            _instance = new Config();
        }
        return _instance;
    }

    private void LoadConfig()
    {
        try
        {
            FreeLlmPath = FindFreeLlm();

            var configPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".free-llm", "config.json");

            if (File.Exists(configPath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
                var root = doc.RootElement;

                if (root.TryGetProperty("host", out var hostEl) && hostEl.ValueKind == JsonValueKind.String)
                    Host = hostEl.GetString() ?? Host;

                if (root.TryGetProperty("port", out var portEl) && portEl.ValueKind == JsonValueKind.Number)
                    Port = portEl.GetInt32();
            }
        }
        catch
        {
            // Use defaults if config loading fails
        }
    }

    private string? FindFreeLlm()
    {
        // Fast, non-blocking PATH scan (no child process).
        var exts = new[] { ".cmd", ".bat", ".exe", "" };
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var rawDir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var dir = rawDir.Trim().Trim('"');
            if (dir.Length == 0) continue;
            foreach (var ext in exts)
            {
                try
                {
                    var candidate = Path.Combine(dir, "free-llm" + ext);
                    if (File.Exists(candidate))
                        return candidate;
                }
                catch { }
            }
        }

        const string fallback = @"C:\npm-global\free-llm.cmd";
        if (File.Exists(fallback))
            return fallback;

        return null;
    }
}
