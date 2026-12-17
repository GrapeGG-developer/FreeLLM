using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json;
using FreeLLM.Api.Hubs;
using FreeLLM.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FreeLLM.Api.Services;

/// <summary>
/// Manages free-llm process lifecycle
/// </summary>
public class ProcessManager
{
    private readonly ILogger<ProcessManager> _logger;
    private readonly IHubContext<StatusHub> _hubContext;
    private Process? _process;
    private DateTime _startTime;
    private DateTime _noRestartUntil = DateTime.MinValue;
    private int _restartCount = 0;
    private readonly HttpClient _httpClient;

    public int? ProcessId => _process?.Id;
    public bool IsRunning => _process != null && !_process.HasExited;
    public double Uptime => IsRunning ? (DateTime.UtcNow - _startTime).TotalSeconds : 0;

    public ProcessManager(ILogger<ProcessManager> logger, IHubContext<StatusHub> hubContext)
    {
        _logger = logger;
        _hubContext = hubContext;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    }

    /// <summary>
    /// Start free-llm process
    /// </summary>
    public async Task<bool> StartAsync()
    {
        if (IsRunning) return true;

        StopProcess(silent: true);

        try
        {
            var config = Config.GetConfig();
            if (string.IsNullOrEmpty(config.FreeLlmPath))
            {
                _logger.LogError("free-llm not found");
                return false;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{config.FreeLlmPath}\" start",
                WorkingDirectory = config.WorkDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
            };

            _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _process.OutputDataReceived += OnProcessOutput;
            _process.ErrorDataReceived += OnProcessError;
            _process.Exited += OnProcessExited;

            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            _startTime = DateTime.UtcNow;

            _logger.LogInformation("Started free-llm process with PID: {Pid}", _process.Id);

            await UpdateStatusAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start free-llm process");
            return false;
        }
    }

    /// <summary>
    /// Stop free-llm process
    /// </summary>
    public void StopProcess(bool silent = false)
    {
        if (!silent) _noRestartUntil = DateTime.UtcNow.AddSeconds(3);

        var p = _process;
        _process = null;

        try
        {
            if (p != null && !p.HasExited)
            {
                try
                {
                    var kill = new ProcessStartInfo("taskkill.exe", $"/PID {p.Id} /T /F")
                    { UseShellExecute = false, CreateNoWindow = true };
                    using (var kp = Process.Start(kill)!) kp.WaitForExit(2000);
                }
                catch { p.Kill(); }
            }
        }
        catch { }

        _logger.LogInformation("Stopped free-llm process");
        UpdateStatusAsync().Wait();
    }

    /// <summary>
    /// Restart free-llm process
    /// </summary>
    public async Task<bool> RestartAsync()
    {
        StopProcess(silent: true);
        _noRestartUntil = DateTime.MinValue;
        _restartCount = 0;

        _logger.LogInformation("Restarting free-llm process...");
        await UpdateStatusAsync();

        await Task.Delay(1000);
        return await StartAsync();
    }

    /// <summary>
    /// Check if server is running
    /// </summary>
    public async Task<bool> IsServerRunningAsync()
    {
        try
        {
            var config = Config.GetConfig();
            var response = await _httpClient.GetAsync(config.HealthUrl);
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                return doc.RootElement.TryGetProperty("ok", out var ok) && ok.GetBoolean();
            }
        }
        catch { }

        try
        {
            using var c = new TcpClient();
            var t = c.ConnectAsync("127.0.0.1", Config.GetConfig().Port);
            if (!t.Wait(TimeSpan.FromMilliseconds(500))) return false;
            return c.Connected;
        }
        catch { return false; }
    }

    /// <summary>
    /// Get server status
    /// </summary>
    public async Task<ServerStatus> GetStatusAsync()
    {
        var config = Config.GetConfig();
        var isServerUp = await IsServerRunningAsync();

        return new ServerStatus
        {
            IsOk = isServerUp,
            Status = IsRunning ? "running" : "offline",
            Port = config.Port,
            DashboardUrl = config.DashboardUrl,
            ProcessId = ProcessId,
            Uptime = Uptime,
            RestartCount = _restartCount,
            LastError = GetLastError(),
            ConnectedClients = StatusHub.GetConnectionCount()
        };
    }

    private void OnProcessOutput(object sender, DataReceivedEventArgs e)
    {
        if (e.Data != null)
        {
            _logger.LogInformation("free-llm: {Output}", e.Data);
        }
    }

    private void OnProcessError(object sender, DataReceivedEventArgs e)
    {
        if (e.Data != null)
        {
            _logger.LogError("free-llm error: {Error}", e.Data);
        }
    }

    private void OnProcessExited(object sender, EventArgs e)
    {
        _logger.LogInformation("free-llm process exited");

        if (!_noRestartUntil.Equals(DateTime.MinValue) && DateTime.UtcNow >= _noRestartUntil)
        {
            if (_restartCount < 5)
            {
                _restartCount++;
                _logger.LogInformation("Restarting free-llm (attempt {Attempt}/5)", _restartCount);

                Task.Delay(2000).ContinueWith(_ =>
                {
                    StartAsync().Wait();
                });
            }
        }

        UpdateStatusAsync().Wait();
    }

    private string? GetLastError()
    {
        // Could be enhanced to track last error
        return null;
    }

    private async Task UpdateStatusAsync()
    {
        var status = await GetStatusAsync();
        await StatusHub.BroadcastStatusUpdate(_hubContext, status);
    }
}