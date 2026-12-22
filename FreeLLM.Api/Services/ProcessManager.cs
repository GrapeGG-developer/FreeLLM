using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json;
using FreeLLM.Api.Hubs;
using FreeLLM.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace FreeLLM.Api.Services;

/// <summary>
/// Manages free-llm process lifecycle. All methods avoid blocking waits on
/// request threads and report real status/error lines to the console and to
/// connected dashboard clients.
/// </summary>
public class ProcessManager
{
    private readonly ILogger<ProcessManager> _logger;
    private readonly IHubContext<StatusHub> _hubContext;
    private Process? _process;
    private DateTime _startTime;
    private DateTime _noRestartUntil = DateTime.MinValue;
    private int _restartCount = 0;
    private string? _lastError;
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
                _lastError = "free-llm не найден в PATH или C:\\npm-global";
                _logger.LogError("{Error}", _lastError);
                await BroadcastLogAsync(_lastError);
                return false;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{config.FreeLlmPath}\"\" start",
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

            _logger.LogInformation("Запуск free-llm: \"{Path}\" start (каталог {WorkDir})",
                config.FreeLlmPath, config.WorkDir);
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            _startTime = DateTime.UtcNow;
            _lastError = null;
            int pid = _process.Id;

            _logger.LogInformation("Процесс free-llm запущен, PID: {Pid}", pid);
            await BroadcastLogAsync($"Процесс free-llm запущен (PID {pid})");

            await UpdateStatusAsync();
            return true;
        }
        catch (Exception ex)
        {
            _lastError = ex.Message;
            _logger.LogError(ex, "Не удалось запустить процесс free-llm");
            await BroadcastLogAsync("Ошибка запуска free-llm: " + ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Stop free-llm process. Non-blocking: kills the process tree and
    /// refreshes status asynchronously.
    /// </summary>
    public void StopProcess(bool silent = false)
    {
        if (!silent) _noRestartUntil = DateTime.UtcNow.AddSeconds(3);

        var p = _process;
        _process = null;
        if (p == null) return;

        try
        {
            if (!p.HasExited)
            {
                p.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Не удалось остановить процесс: {Message}", ex.Message);
        }
        finally
        {
            try { p.Dispose(); } catch { }
        }

        _logger.LogInformation("Процесс free-llm остановлен");
        _ = BroadcastLogAsync("Процесс free-llm остановлен");
        _ = UpdateStatusAsync();
    }

    /// <summary>
    /// Restart free-llm process
    /// </summary>
    public async Task<bool> RestartAsync()
    {
        StopProcess(silent: true);
        _noRestartUntil = DateTime.MinValue;
        _restartCount = 0;
        _lastError = null;

        _logger.LogInformation("Перезапуск процесса free-llm…");
        await BroadcastLogAsync("Перезапуск free-llm…");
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
            using var response = await _httpClient.GetAsync(config.HealthUrl);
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
            var cfg = Config.GetConfig();
            using var c = new TcpClient();
            using var cts = new CancellationTokenSource(500);
            await c.ConnectAsync(cfg.Host, cfg.Port, cts.Token);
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
            LastError = _lastError,
            ConnectedClients = StatusHub.GetConnectionCount()
        };
    }

    private void OnProcessOutput(object sender, DataReceivedEventArgs e)
    {
        if (e.Data == null) return;
        _logger.LogInformation("free-llm: {Output}", e.Data);
        _ = BroadcastLogAsync("free-llm: " + e.Data);
    }

    private void OnProcessError(object sender, DataReceivedEventArgs e)
    {
        if (e.Data == null) return;
        _lastError = e.Data;
        _logger.LogError("free-llm error: {Error}", e.Data);
        _ = BroadcastLogAsync("ошибка free-llm: " + e.Data);
    }

    private void OnProcessExited(object? sender, EventArgs e)
    {
        int code = -1;
        try { code = (sender as Process)?.ExitCode ?? -1; } catch { }

        _logger.LogInformation("Процесс free-llm завершился (код {Code})", code);
        _ = BroadcastLogAsync($"Процесс free-llm завершился (код {code})");

        // Auto-restart after an unexpected exit (but not right after a manual stop).
        if (!_noRestartUntil.Equals(DateTime.MinValue) && DateTime.UtcNow >= _noRestartUntil)
        {
            if (_restartCount < 5)
            {
                _restartCount++;
                _logger.LogInformation("Перезапуск free-llm через 2 с (попытка {Attempt}/5)", _restartCount);
                _ = BroadcastLogAsync($"Перезапуск free-llm (попытка {_restartCount}/5)");
                _ = RestartAfterDelayAsync();
            }
        }

        _ = UpdateStatusAsync();
    }

    private async Task RestartAfterDelayAsync()
    {
        await Task.Delay(2000);
        if (DateTime.UtcNow >= _noRestartUntil)
            await StartAsync();
    }

    private async Task BroadcastLogAsync(string message)
    {
        await StatusHub.BroadcastLog(_hubContext, message);
    }

    private async Task UpdateStatusAsync()
    {
        try
        {
            var status = await GetStatusAsync();
            await StatusHub.BroadcastStatusUpdate(_hubContext, status);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Не удалось обновить статус: {Message}", ex.Message);
        }
    }
}
