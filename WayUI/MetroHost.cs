using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace FreeLLM.WayUI;

/// <summary>
/// Application host: borderless Metro window, category navigation on top,
/// terminal log, embedded WebView2 dashboard, About with integrated
/// Settings, tray icon, auto-start and server process management.
/// </summary>
internal static class MetroHost
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "FreeLLM";

    private static MetroWindow? _window;
    private static MetroContentHost? _content;
    private static TerminalView? _term;
    private static WebView2? _web;
    private static TerminalBuffer? _buf;
    private static Process? _process;
    private static NotifyIcon? _tray;
    private static System.Windows.Forms.Timer? _poll;
    private static bool _quitting;
    private static DateTime _noRestartUntil = DateTime.MinValue;
    private static int _restartCount;
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(2) };
    private static bool _pollBusy;
    private static bool? _lastServerUp;
    private static string? _updateNotifiedTag;
    private static bool _webInitStarted;
    private static bool _webReady;
    private static bool _startHidden;
    private static Control? _autoStartBox;
    private static bool _syncingAutoStart;
    private static ToolStripMenuItem? _trayAutoItem;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static void Run(bool startHidden)
    {
        _startHidden = startHidden;

        _window = new MetroWindow
        {
            Text = "FreeLLM",
            ShowIcon = false,
            ShowInTaskbar = !startHidden,
        };

        _content = _window.Content;
        _term = new TerminalView { Dock = DockStyle.Fill };
        _buf = new TerminalBuffer(100, 30);
        _term.Attach(_buf);
        _web = new WebView2 { Dock = DockStyle.Fill };

        // Category pages: Terminal (default), Dashboard, About (with Settings inside).
        _content.AddPage(MetroCaptionBar.CategoryTerminal, _term);

        var dashboardPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface,
        };
        dashboardPanel.Controls.Add(_web);
        _web.Dock = DockStyle.Fill;
        _content.AddPage(MetroCaptionBar.CategoryDashboard, dashboardPanel);

        _content.AddPage(MetroCaptionBar.CategoryAbout, CreateAboutPanel());

        // Caption categories <-> content pages.
        _window.Caption.CategorySelected += category => _content.ShowCategory(category);
        _content.CategoryChanged += category => _window!.Caption.SetActiveCategory(category);

        // Start on the Terminal page (no tile home / no duplicated navigation).
        _content.ShowCategory(MetroCaptionBar.CategoryTerminal);

        _window.Caption.Minimize = MinimizeToTray;
        _window.Caption.Close = QuitApp;

        _window.Shown += (s, e) => InitWebViewOnce();
        _window.VisibleChanged += (s, e) =>
        {
            if (_window.Visible && !_startHidden) InitWebViewOnce();
        };

        _tray = new NotifyIcon
        {
            Icon = CreateTrayIcon(),
            Text = "FreeLLM",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(),
        };
        _tray.DoubleClick += (s, e) => _window!.RestoreFromTray();

        _window.FormClosing += (s, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing && !_quitting)
            {
                e.Cancel = true;
                MinimizeToTray();
                _tray?.ShowBalloonTip(700, "FreeLLM", "Приложение свёрнуто в системный трей.", ToolTipIcon.Info);
            }
        };

        if (startHidden)
        {
            _window.Hide();
            _window.ShowInTaskbar = false;
        }

        StartServer(showErrors: !startHidden);

        _poll = new System.Windows.Forms.Timer { Interval = 2500 };
        _poll.Tick += async (s, e) =>
        {
            if (_quitting) return;
            try { await PollAsync(); }
            catch { }
        };
        _poll.Start();

        // Silent background update check: only reports a newer version to the terminal.
        _ = CheckForUpdatesOnStartupAsync();

        Application.Run(_window);
    }

    private static string AppVersion()
    {
        try
        {
            return System.Reflection.Assembly.GetExecutingAssembly()
                .GetName().Version?.ToString() ?? "1.0.0.0";
        }
        catch { return "1.0.0.0"; }
    }

    private static void MinimizeToTray()
    {
        if (_window == null) return;
        _window.Hide();
        _window.ShowInTaskbar = false;
    }

    // ══════════════════════════════════════════════
    //  ABOUT + SETTINGS
    // ══════════════════════════════════════════════

    private static Control CreateAboutPanel()
    {
        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = WayPalette.Surface,
            Padding = new Padding(32, 24, 32, 24),
        };

        // Title
        layout.Controls.Add(new Label
        {
            Text = "FreeLLM",
            Font = WayFonts.ThinFont(34f),
            ForeColor = WayPalette.Text,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 2),
        });

        // Version
        layout.Controls.Add(new Label
        {
            Text = $"Версия {AppVersion()}",
            Font = WayFonts.UI,
            ForeColor = WayPalette.TextSecondary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12),
        });

        // Description
        layout.Controls.Add(new Label
        {
            Text = "FreeLLM — лёгкая локальная панель управления LLM.\nПостроено на движке WayUI от GrapeScript.",
            Font = WayFonts.UI,
            ForeColor = WayPalette.TextSecondary,
            AutoSize = true,
            MaximumSize = new Size(720, 0),
            Margin = new Padding(0, 0, 0, 16),
        });

        // Separator
        layout.Controls.Add(new Panel
        {
            Width = 620,
            Height = 1,
            BackColor = WayPalette.Line,
            Margin = new Padding(0, 0, 0, 14),
        });

        // ── Settings section (moved inside About) ──
        layout.Controls.Add(new Label
        {
            Text = "Настройки",
            Font = WayFonts.ThinFont(24f),
            ForeColor = WayPalette.Text,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8),
        });

        var autoStartCheck = new CheckBox
        {
            Text = "Запускать FreeLLM вместе с Windows",
            Font = WayFonts.UI,
            ForeColor = WayPalette.Text,
            BackColor = WayPalette.Surface,
            AutoSize = true,
            Checked = IsAutoStartEnabled(),
            Margin = new Padding(0, 0, 0, 14),
        };
        autoStartCheck.CheckedChanged += (s, e) =>
        {
            if (_syncingAutoStart) return;
            if (!SetAutoStart(autoStartCheck.Checked))
            {
                _syncingAutoStart = true;
                autoStartCheck.Checked = IsAutoStartEnabled();
                _syncingAutoStart = false;
            }
            if (_trayAutoItem != null) _trayAutoItem.Checked = IsAutoStartEnabled();
        };
        _autoStartBox = autoStartCheck;
        layout.Controls.Add(autoStartCheck);

        // Update check
        var updateStatus = new Label
        {
            Text = "",
            Font = WayFonts.UI,
            ForeColor = WayPalette.TextSecondary,
            AutoSize = true,
            MaximumSize = new Size(720, 0),
            Margin = new Padding(0, 4, 0, 4),
        };

        var updateBtn = new Button
        {
            Text = "Проверить обновления",
            Font = WayFonts.UI,
            FlatStyle = FlatStyle.Flat,
            AutoSize = true,
            BackColor = WayPalette.Tile,
            ForeColor = WayPalette.Text,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 0, 6),
        };
        updateBtn.FlatAppearance.BorderSize = 0;
        updateBtn.FlatAppearance.MouseOverBackColor = WayPalette.TileHover;
        updateBtn.FlatAppearance.MouseDownBackColor = WayPalette.TilePress;
        updateBtn.Click += async (s, e) => await CheckForUpdatesAsync(updateBtn, updateStatus);
        layout.Controls.Add(updateBtn);
        layout.Controls.Add(updateStatus);

        // Copyright with the current year
        layout.Controls.Add(new Label
        {
            Text = $"© {DateTime.Now.Year} GrapeScript",
            Font = WayFonts.UI,
            ForeColor = WayPalette.TextMuted,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 16),
        });

        // Bottom row: company logo (Logo2.png) next to the WayUI engine logo.
        var bottomLogos = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = WayPalette.Surface,
            Margin = new Padding(0, 6, 0, 0),
        };

        var companyLogo = new PictureBox
        {
            Image = AssetLoader.LoadImage("Logo2.png"),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(196, 92),
            BackColor = WayPalette.Surface,
            Margin = new Padding(0, 0, 20, 0),
        };
        bottomLogos.Controls.Add(companyLogo);

        // Square 1:1 box with Zoom so the engine mark is never stretched.
        var wayLogo = new PictureBox
        {
            Image = AssetLoader.LoadImage("WayUILogo.png"),
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(92, 92),
            BackColor = WayPalette.Surface,
            Margin = new Padding(0, 0, 0, 0),
        };
        bottomLogos.Controls.Add(wayLogo);

        layout.Controls.Add(bottomLogos);

        return layout;
    }

    /// <summary>Silent startup check: writes to the terminal only when a newer version exists.</summary>
    private static async Task CheckForUpdatesOnStartupAsync()
    {
        try
        {
            await Task.Delay(1800);
            var (tag, _) = await FetchLatestReleaseAsync();
            if (string.IsNullOrWhiteSpace(tag)) return;

            if (IsNewerVersion(tag, AppVersion()))
                NotifyUpdateAvailable(tag);
        }
        catch { }
    }

    /// <summary>Manual check from the About page (button + status label).</summary>
    private static async Task CheckForUpdatesAsync(Button btn, Label statusLabel)
    {
        btn.Enabled = false;
        var oldText = btn.Text;
        btn.Text = "Проверяем…";
        statusLabel.ForeColor = WayPalette.TextSecondary;
        statusLabel.Text = "Запрос к GitHub Releases…";

        var (tag, error) = await FetchLatestReleaseAsync();

        if (!string.IsNullOrWhiteSpace(tag))
        {
            if (IsNewerVersion(tag, AppVersion()))
            {
                statusLabel.ForeColor = WayPalette.Warn;
                statusLabel.Text = $"Доступна новая версия: {tag}";
                NotifyUpdateAvailable(tag);
                MessageBox.Show(
                    $"Доступна новая версия: {tag}\n\nСкачайте её с GitHub Releases.",
                    "FreeLLM — Обновление",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                statusLabel.ForeColor = WayPalette.Ok;
                statusLabel.Text = "Установлена последняя версия";
            }
        }
        else
        {
            statusLabel.ForeColor = WayPalette.Error;
            statusLabel.Text = error == null
                ? "Не удалось проверить обновления"
                : $"Не удалось проверить обновления ({error})";
        }

        btn.Text = oldText;
        btn.Enabled = true;
    }

    /// <summary>
    /// Fetch the latest release tag from GitHub. Returns (tag, null) on success
    /// or (null, error) on HTTP/network failure. Never throws.
    /// </summary>
    private static async Task<(string? tag, string? error)> FetchLatestReleaseAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.Add(
                new System.Net.Http.Headers.ProductInfoHeaderValue("FreeLLM", AppVersion()));
            using var response = await client.GetAsync(Config.GitHubReleasesApiUrl);

            if (!response.IsSuccessStatusCode)
                return (null, $"HTTP {(int)response.StatusCode}");

            var content = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(content);
            var tagName = doc.RootElement.TryGetProperty("tag_name", out var tagEl)
                ? tagEl.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(tagName))
                return (null, "нет тега релиза");
            return (tagName, null);
        }
        catch (Exception ex)
        {
            var msg = ex is TaskCanceledException ? "таймаут" : "нет подключения";
            return (null, msg);
        }
    }

    private static void NotifyUpdateAvailable(string tag)
    {
        if (string.Equals(_updateNotifiedTag, tag, StringComparison.OrdinalIgnoreCase)) return;
        _updateNotifiedTag = tag;
        AppendTerminal($"Доступна новая версия: {tag}\r\n");
    }

    private static bool IsNewerVersion(string latest, string current)
    {
        static Version Parse(string s)
        {
            var clean = s.Trim().TrimStart('v', 'V');
            int dash = clean.IndexOf('-');
            if (dash >= 0) clean = clean.Substring(0, dash);
            if (!Version.TryParse(clean, out var v)) return new Version(0, 0);
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
        }
        return Parse(latest) > Parse(current);
    }

    // ══════════════════════════════════════════════
    //  AUTO-START
    // ══════════════════════════════════════════════

    private static bool IsAutoStartEnabled()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            return k?.GetValue(RunValue) is string v && v.Length > 0;
        }
        catch { return false; }
    }

    private static bool SetAutoStart(bool enabled)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey, true)
                ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
                k.SetValue(RunValue, $"\"{Application.ExecutablePath}\" --hidden");
            else
                k.DeleteValue(RunValue, false);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось изменить автозапуск.\n\n" + ex.Message,
                "FreeLLM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    // ══════════════════════════════════════════════
    //  TRAY
    // ══════════════════════════════════════════════

    private static ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip
        {
            BackColor = WayPalette.Tile,
            ForeColor = WayPalette.Text,
            Renderer = new DarkRenderer(),
        };

        menu.Items.Add("Показать окно", null, (s, e) => _window!.RestoreFromTray());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Открыть дашборд", null, (s, e) => OpenExternal(Config.DashboardUrl));
        menu.Items.Add("Перезапустить free-llm", null, (s, e) => _ = RestartServerAsync());
        menu.Items.Add(new ToolStripSeparator());

        var miAuto = new ToolStripMenuItem("Автозапуск с Windows")
        {
            CheckOnClick = false,
            Checked = IsAutoStartEnabled(),
        };
        miAuto.Click += (s, e) =>
        {
            bool newState = !IsAutoStartEnabled();
            SetAutoStart(newState);
            miAuto.Checked = IsAutoStartEnabled();
            SyncAutoStartBox();
        };
        _trayAutoItem = miAuto;
        menu.Items.Add(miAuto);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (s, e) => QuitApp());

        menu.Opening += (s, e) =>
        {
            miAuto.Checked = IsAutoStartEnabled();
        };

        return menu;
    }

    private static void SyncAutoStartBox()
    {
        if (_autoStartBox is CheckBox cb)
        {
            _syncingAutoStart = true;
            cb.Checked = IsAutoStartEnabled();
            _syncingAutoStart = false;
        }
    }

    private static Icon CreateTrayIcon()
    {
        try
        {
            var srcImg = AssetLoader.LoadImage("Logo3.png");
            if (srcImg != null)
            {
                using var trayBmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
                using (var trayG = Graphics.FromImage(trayBmp))
                {
                    trayG.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    trayG.DrawImage(srcImg, 0, 0, 32, 32);
                }
                IntPtr h = trayBmp.GetHicon();
                try
                {
                    using var temp = Icon.FromHandle(h);
                    return (Icon)temp.Clone();
                }
                finally
                {
                    DestroyIcon(h);
                }
            }
        }
        catch { }

        // Fallback: draw "F"
        using var fallbackBmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var fallbackG = Graphics.FromImage(fallbackBmp))
        {
            fallbackG.SmoothingMode = SmoothingMode.AntiAlias;
            using var fg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
                WayPalette.Accent, WayPalette.AccentSoft, 45f);
            fallbackG.FillRectangle(fg, 0, 0, 32, 32);
            using var ff = new Font("Segoe UI", 15f, FontStyle.Bold);
            using var fb = new SolidBrush(Color.White);
            fallbackG.DrawString("F", ff, fb, 10.5f, 2.5f);
        }
        IntPtr fh = fallbackBmp.GetHicon();
        try
        {
            using var fi = Icon.FromHandle(fh);
            return (Icon)fi.Clone();
        }
        finally
        {
            DestroyIcon(fh);
        }
    }

    // ══════════════════════════════════════════════
    //  LOGGING
    // ══════════════════════════════════════════════

    /// <summary>
    /// Writes a line to the terminal view. Used only for free-llm server
    /// stdout/stderr and for the "new version available" notification.
    /// </summary>
    private static void AppendTerminal(string text)
    {
        var buf = _buf;
        if (buf == null) return;
        buf.Feed(text);
        _term?.OnDataReceived();
    }

    // ══════════════════════════════════════════════
    //  SERVER
    // ══════════════════════════════════════════════

    private static void StartServer(bool showErrors = true)
    {
        if (_process != null && !HasExitedSafe(_process)) return;
        if (DateTime.UtcNow < _noRestartUntil) return;

        StopServer(silent: true);

        try
        {
            var cmdPath = Config.FreeLlmPath;
            if (cmdPath == null)
            {
                if (showErrors)
                {
                    MessageBox.Show(
                        "Не удалось найти free-llm.\n\nУбедитесь, что он установлен и доступен в PATH или C:\\npm-global.",
                        "FreeLLM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"\"{cmdPath}\"\" start",
                WorkingDirectory = Config.WorkDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
            };

            // Ask free-llm for clean, plain-text output: no ANSI colours,
            // progress bars or spinners Re-rendered into the terminal view.
            psi.Environment["NO_COLOR"] = "1";
            psi.Environment["FORCE_COLOR"] = "0";
            psi.Environment["TERM"] = "dumb";
            psi.Environment["CI"] = "1";

            var proc = new Process { StartInfo = psi };
            proc.OutputDataReceived += (o, ev) =>
            {
                if (ev.Data != null) AppendTerminal("[free-llm] " + ev.Data + "\r\n");
            };
            proc.ErrorDataReceived += (o, ev) =>
            {
                if (ev.Data != null) AppendTerminal("[ошибка] " + ev.Data + "\r\n");
            };

            _process = proc;
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
        }
        catch (Exception ex)
        {
            if (showErrors)
            {
                MessageBox.Show("Ошибка запуска free-llm:\n\n" + ex.Message,
                    "FreeLLM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private static bool HasExitedSafe(Process p)
    {
        try { return p.HasExited; }
        catch { return true; }
    }

    private static void StopServer(bool silent = false)
    {
        if (!silent) _noRestartUntil = DateTime.UtcNow.AddSeconds(3);
        var p = _process;
        _process = null;
        if (p == null) return;

        // Kill the whole process tree without blocking the UI thread.
        try
        {
            if (!HasExitedSafe(p)) p.Kill(entireProcessTree: true);
        }
        catch { }
        try { p.Dispose(); } catch { }
    }

    private static async Task RestartServerAsync()
    {
        StopServer(silent: true);
        _noRestartUntil = DateTime.MinValue;
        _restartCount = 0;
        _lastServerUp = null;
        await Task.Delay(800);
        if (!_quitting) StartServer(showErrors: false);
    }

    // ══════════════════════════════════════════════
    //  WEBVIEW
    // ══════════════════════════════════════════════

    private static void InitWebViewOnce()
    {
        if (_webInitStarted || _quitting) return;
        _webInitStarted = true;
        _ = InitWebViewAsync();
    }

    private static async Task InitWebViewAsync()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, BrowserDataDir());
            await _web!.EnsureCoreWebView2Async(env);
            var s = _web.CoreWebView2.Settings;
            s.AreDefaultContextMenusEnabled = true;
            s.AreDevToolsEnabled = false;
            s.IsStatusBarEnabled = false;
            s.IsBuiltInErrorPageEnabled = true;
            _webReady = true;
            if (_lastServerUp == true) NavigateToDashboard();
        }
        catch { }
    }

    private static void NavigateToDashboard()
    {
        try
        {
            var core = _web?.CoreWebView2;
            if (core == null || !_webReady) return;
            var target = Config.DashboardUrl.TrimEnd('/');
            var current = core.Source?.TrimEnd('/') ?? "";
            if (!current.StartsWith(target, StringComparison.OrdinalIgnoreCase))
                core.Navigate(target);
        }
        catch { }
    }

    private static string BrowserDataDir() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FreeLLM", "WebView2");

    // ══════════════════════════════════════════════
    //  POLLING (fully async, never blocks the UI)
    // ══════════════════════════════════════════════

    private static async Task PollAsync()
    {
        if (_pollBusy || _quitting) return;
        _pollBusy = true;
        try
        {
            var (up, _) = await ProbeServerAsync();

            if (up)
            {
                if (_lastServerUp != true)
                    _restartCount = 0;
                NavigateToDashboard();
            }
            else
            {
                if (!_quitting && _process != null && HasExitedSafe(_process)
                    && DateTime.UtcNow >= _noRestartUntil && _restartCount < 5)
                {
                    _restartCount++;
                    await Task.Delay(2000);
                    if (!_quitting && DateTime.UtcNow >= _noRestartUntil)
                        StartServer(showErrors: false);
                }
            }

            _lastServerUp = up;
        }
        finally
        {
            _pollBusy = false;
        }
    }

    private static async Task<(bool up, string? error)> ProbeServerAsync()
    {
        string? error = null;
        try
        {
            using var response = await _http.GetAsync(Config.HealthUrl).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                using var doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("ok", out var ok) &&
                    ok.ValueKind == JsonValueKind.True)
                {
                    return (true, null);
                }
                error = "/health вернул ok=false";
            }
            else
            {
                error = $"/health вернул HTTP {(int)response.StatusCode}";
            }
        }
        catch (Exception ex)
        {
            error = ex is TaskCanceledException ? "таймаут запроса" : ex.Message;
        }

        // Fallback: check the TCP port.
        try
        {
            using var c = new TcpClient();
            using var cts = new CancellationTokenSource(600);
            await c.ConnectAsync(Config.Host, Config.Port, cts.Token).ConfigureAwait(false);
            if (c.Connected)
                return (true, null);
        }
        catch { }

        return (false, error ?? "соединение не установлено");
    }

    // ══════════════════════════════════════════════
    //  EXIT
    // ══════════════════════════════════════════════

    private static void QuitApp()
    {
        if (_quitting) return;
        _quitting = true;
        _poll?.Stop();
        _poll?.Dispose();
        _poll = null;
        StopServer(silent: true);
        _tray?.Visible = false;
        _tray?.Dispose();
        _tray = null;
        try { _http.Dispose(); } catch { }
        try { _web?.Dispose(); } catch { }
        _window?.Close();
    }

    private static void OpenExternal(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch { }
    }
}

// ══════════════════════════════════════════════
//  DARK RENDERER for ContextMenuStrip
// ══════════════════════════════════════════════

internal sealed class DarkRenderer : ToolStripProfessionalRenderer
{
    public DarkRenderer() : base(new DarkColors()) { }
}

internal sealed class DarkColors : ProfessionalColorTable
{
    public override Color ToolStripGradientBegin => WayPalette.Tile;
    public override Color ToolStripGradientMiddle => WayPalette.Tile;
    public override Color ToolStripGradientEnd => WayPalette.Tile;
    public override Color ToolStripBorder => WayPalette.Line;
    public override Color MenuStripGradientBegin => WayPalette.Tile;
    public override Color MenuStripGradientEnd => WayPalette.Tile;
    public override Color ButtonSelectedHighlight => WayPalette.TileHover;
    public override Color ButtonSelectedGradientBegin => WayPalette.TileHover;
    public override Color ButtonSelectedGradientEnd => WayPalette.TileHover;
    public override Color ButtonPressedGradientBegin => WayPalette.TilePress;
    public override Color ButtonPressedGradientEnd => WayPalette.TilePress;
    public override Color ToolStripDropDownBackground => WayPalette.SurfaceRaised;
    public override Color ImageMarginGradientBegin => WayPalette.SurfaceRaised;
    public override Color ImageMarginGradientMiddle => WayPalette.SurfaceRaised;
    public override Color ImageMarginGradientEnd => WayPalette.SurfaceRaised;
    public override Color MenuItemBorder => WayPalette.Line;
    public override Color MenuBorder => WayPalette.Line;
}
