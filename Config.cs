using System.Diagnostics;
using System.Text.Json;

namespace FreeLLM;

/// <summary>
/// Discovers free-llm (where / C:\npm-global) and reads host/port from
/// ~/.free-llm/config.json. No hardcoded paths beyond the well-known npm-global.
/// </summary>
internal static class Config
{
    // Single source of truth for repository / update URLs.
    public const string GitHubOwner = "GrapeGG-developer";
    public const string GitHubRepo = "FreeLLM";
    public static string GitHubRepoUrl => $"https://github.com/{GitHubOwner}/{GitHubRepo}";
    public static string GitHubReleasesApiUrl => $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
    public static string GitHubReleasesUrl => $"{GitHubRepoUrl}/releases/latest";

    private static string? _freeLlmPath;
    private static string? _host;
    private static int? _port;

    public static string? FreeLlmPath
    {
        get
        {
            if (_freeLlmPath != null) return _freeLlmPath;
            _freeLlmPath = FindFreeLlm();
            return _freeLlmPath;
        }
    }

    public static string? WorkDir =>
        FreeLlmPath != null ? System.IO.Path.GetDirectoryName(FreeLlmPath) : Environment.CurrentDirectory;

    public static string Host
    {
        get
        {
            if (_host != null) return _host;
            _host = ReadCfg("host") ?? "127.0.0.1";
            return _host;
        }
    }

    public static int Port
    {
        get
        {
            if (_port != null) return _port.Value;
            _port = ReadCfgInt("port") ?? 4000;
            return _port.Value;
        }
    }

    public static string DashboardUrl => $"http://{Host}:{Port}";
    public static string HealthUrl => $"{DashboardUrl}/health";

    private static string? FindFreeLlm()
    {
        // Fast path: check PATH directories directly instead of spawning where.exe
        // (no child process, no blocking wait on the UI thread).
        var exts = new[] { ".cmd", ".bat", ".exe", "" };
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var rawDir in pathEnv.Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var dir = rawDir.Trim().Trim('"');
            if (dir.Length == 0) continue;
            foreach (var ext in exts)
            {
                try
                {
                    var candidate = System.IO.Path.Combine(dir, "free-llm" + ext);
                    if (System.IO.File.Exists(candidate))
                        return candidate;
                }
                catch { }
            }
        }

        const string fallback = @"C:\npm-global\free-llm.cmd";
        if (System.IO.File.Exists(fallback))
            return fallback;

        return null;
    }

    private static string? ReadCfg(string key)
    {
        try
        {
            var path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".free-llm", "config.json");
            if (!System.IO.File.Exists(path)) return null;
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(path));
            return doc.RootElement.TryGetProperty(key, out var el) && el.ValueKind == JsonValueKind.String
                ? el.GetString() : null;
        }
        catch { return null; }
    }

    private static int? ReadCfgInt(string key)
    {
        try
        {
            var path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".free-llm", "config.json");
            if (!System.IO.File.Exists(path)) return null;
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty(key, out var el) && el.ValueKind == JsonValueKind.Number)
                return el.GetInt32();
            return null;
        }
        catch { return null; }
    }
}
