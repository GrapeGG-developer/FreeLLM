using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace FreeLLM.WayUI;

/// <summary>
/// Main WayUI host: creates the WayWindow, wires up the terminal,
/// dashboard, tray icon, auto-start, and server management.
/// </summary>
internal static class WayHost
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "FreeLLM";

    private static WayWindow? _window;
    private static WayContentHost? _content;
    private static TerminalView? _term;
    private static WebView2? _web;
    private static TerminalBuffer? _buf;
    private static Process? _process;
    private static NotifyIcon? _tray;
    private static System.Windows.Forms.Timer? _poll;
    private static bool _quitting;
    private static DateTime _noRestartUntil = DateTime.MinValue;
    private static int _restartCount;
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(3) };

    public static void Run(bool startHidden)
    {
        _window = new WayWindow
        {
            Text = "FreeLLM Dashboard",
            ClientSize = new Size(1100, 720),
            MinimumSize = new Size(700, 450),
        };

        _content = new WayContentHost { Dock = DockStyle.Fill };

        _term = new TerminalView { Dock = DockStyle.Fill };
        _buf = new TerminalBuffer(80, 24);
        _term.Attach(_buf);

        _web = new WebView2 { Dock = DockStyle.Fill };

        _content.AddPage("Terminal", _term);
        _content.AddPage("Dashboard", _web);

        _window.Controls.Add(_content);

        _tray = new NotifyIcon
        {
            Icon = CreateTrayIcon(),
            Text = "FreeLLM Dashboard",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(),
        };
        _tray.DoubleClick += (s, e) => _window!.RestoreFromTray();

        _window.FormClosing += (s, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing && !_quitting)
            {
                e.Cancel = true;
                _window!.Hide();
                _window.ShowInTaskbar = false;
                _tray?.ShowBalloonTip(700, "FreeLLM Dashboard", "Still running in the tray.", ToolTipIcon.Info);
            }
        };

        _window.Caption.Minimize = () =>
        {
            _window!.Hide();
            _window.ShowInTaskbar = false;
        };
        // Maximize button removed - Metro style
        _window.Caption.Close = () => QuitApp();

        if (startHidden)
        {
            _window.Hide();
            _window.ShowInTaskbar = false;
        }
        else
        {
            StartServer();
            InitWebView();
        }

        _poll = new System.Windows.Forms.Timer { Interval = 3000 };
        _poll.Tick += async (s, e) => await PollAsync();
        _poll.Start();

        Application.Run(_window);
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

        menu.Items.Add("Show window", null, (s, e) => _window!.RestoreFromTray());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Open dashboard", null, (s, e) => OpenExternal(Config.DashboardUrl));
        menu.Items.Add("Restart free-llm", null, (s, e) => RestartServer());
        menu.Items.Add(new ToolStripSeparator());
        var miAuto = new ToolStripMenuItem("Start with Windows", null, (s, e) => ToggleAutoStart())
        {
            CheckOnClick = false,
        };
        menu.Items.Add(miAuto);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (s, e) => QuitApp());

        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            miAuto.Checked = k?.GetValue(RunValue) is string v && v.Length > 0;
        }
        catch { }

        return menu;
    }

    private static Icon CreateTrayIcon()
    {
        try
        {
            var exeDir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
            var logoPath = Path.Combine(exeDir, "Logo.png");
            if (File.Exists(logoPath))
            {
                using var srcImg = Image.FromFile(logoPath);
                using var trayBmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using var trayG = Graphics.FromImage(trayBmp);
                trayG.InterpolationMode = InterpolationMode.HighQualityBicubic;
                trayG.DrawImage(srcImg, 0, 0, 32, 32);
                IntPtr trayH = trayBmp.GetHicon();
                var trayIcon = Icon.FromHandle(trayH);
                return (Icon)trayIcon.Clone();
            }
        }
        catch { }

        // Fallback: draw "F"
        using var fallbackBmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var fallbackG = Graphics.FromImage(fallbackBmp);
        fallbackG.SmoothingMode = SmoothingMode.AntiAlias;
        using var fp = new GraphicsPath();
        int fr = 8;
        fp.AddArc(0, 0, fr, fr, 180, 90);
        fp.AddArc(32 - fr, 0, fr, fr, 270, 90);
        fp.AddArc(32 - fr, 32 - fr, fr, fr, 0, 90);
        fp.AddArc(0, 32 - fr, fr, fr, 90, 90);
        fp.CloseFigure();
        using var fg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
            WayPalette.Accent, WayPalette.AccentSoft, 45f);
        fallbackG.FillPath(fg, fp);
        using var ff = new Font("Segoe UI", 15f, FontStyle.Bold);
        using var fb = new SolidBrush(Color.White);
        fallbackG.DrawString("F", ff, fb, 10.5f, 2.5f);
        IntPtr fh = fallbackBmp.GetHicon();
        var fi = Icon.FromHandle(fh);
        return (Icon)fi.Clone();
    }

    // ══════════════════════════════════════════════
    //  SERVER
    // ══════════════════════════════════════════════

    private static void StartServer()
    {
        if (_process != null && !_process.HasExited) return;
        if (DateTime.UtcNow < _noRestartUntil) return;

        StopServer(silent: true);

        try
        {
            var cmdPath = Config.FreeLlmPath;
            if (cmdPath == null)
            {
                _content?.Status.SetError("free-llm not found");
                MessageBox.Show("Could not find free-llm.\n\nMake sure it's installed and available in PATH or C:\\npm-global.",
                    "FreeLLM Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

            _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _process.OutputDataReceived += (o, ev) =>
            {
                if (ev.Data != null)
                {
                    var line = ev.Data.Replace("\r", "") + "\r\n";
                    _buf?.Feed(line);
                    _term?.OnDataReceived();
                }
            };
            _process.ErrorDataReceived += (o, ev) =>
            {
                if (ev.Data != null)
                {
                    var line = ev.Data.Replace("\r", "") + "\r\n";
                    _buf?.Feed(line);
                    _term?.OnDataReceived();
                }
            };
            _process.Exited += (o, e) =>
            {
                _buf?.Feed("\r\n[launcher] free-llm process exited.\r\n");
                _term?.OnDataReceived();
            };

            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            _buf?.Feed($"\r\n[launcher] Starting: free-llm start\r\n");
            _buf?.Feed($"[launcher] Command: {cmdPath}\r\n");
            _buf?.Feed($"[launcher] Working dir: {Config.WorkDir}\r\n");
            _buf?.Feed($"[launcher] Dashboard: {Config.DashboardUrl}\r\n\r\n");
            _term?.OnDataReceived();

            _content?.Status.SetStarting();
        }
        catch (Exception ex)
        {
            _content?.Status.SetError(ex.Message);
            _buf?.Feed($"\r\n[launcher] Error: {ex.Message}\r\n");
            _term?.OnDataReceived();
        }
    }

    private static void StopServer(bool silent = false)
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
    }

    private static void RestartServer()
    {
        StopServer(silent: true);
        _noRestartUntil = DateTime.MinValue;
        _restartCount = 0;
        _buf?.Feed("\r\n[launcher] Restarting free-llm…\r\n");
        _term?.OnDataReceived();
        Task.Delay(1000).ContinueWith(_ =>
        {
            _window?.BeginInvoke(new Action(StartServer));
        });
    }

    // ══════════════════════════════════════════════
    //  WEBVIEW
    // ══════════════════════════════════════════════

    private static async void InitWebView()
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
            _web.CoreWebView2.Navigate(Config.DashboardUrl);
        }
        catch (Exception ex)
        {
            _content?.Status.SetError("WebView2: " + ex.Message);
        }
    }

    private static string BrowserDataDir() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FreeLLM", "WebView2");

    // ══════════════════════════════════════════════
    //  POLLING
    // ══════════════════════════════════════════════

    private static async Task PollAsync()
    {
        bool up = await IsServerRunning();

        if (up)
        {
            _content?.Status.SetRunning(Config.DashboardUrl);
            if (_web?.CoreWebView2 != null)
            {
                try
                {
                    var response = await _http.GetAsync(Config.HealthUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        var currentUrl = _web.CoreWebView2.Source.ToString();
                        if (!currentUrl.StartsWith(Config.DashboardUrl))
                            _web.CoreWebView2.Navigate(Config.DashboardUrl);
                    }
                }
                catch { }
            }
        }
        else
        {
            _content?.Status.SetOffline();
            if (!_quitting && _process != null && _process.HasExited && DateTime.UtcNow >= _noRestartUntil)
            {
                if (_restartCount < 5)
                {
                    _restartCount++;
                    _buf?.Feed($"\r\n[launcher] free-llm exited — restarting in 2 s… (attempt {_restartCount}/5)\r\n");
                    _term?.OnDataReceived();
                    await Task.Delay(2000);
                    if (!_quitting) StartServer();
                }
            }
        }
    }

    private static async Task<bool> IsServerRunning()
    {
        try
        {
            var response = await _http.GetAsync(Config.HealthUrl);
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
            var t = c.ConnectAsync("127.0.0.1", Config.Port);
            if (!t.Wait(TimeSpan.FromMilliseconds(500))) return false;
            return c.Connected;
        }
        catch { return false; }
    }

    // ══════════════════════════════════════════════
    //  AUTO-START
    // ══════════════════════════════════════════════

    private static void ToggleAutoStart()
    {
        bool on = false;
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            on = k?.GetValue(RunValue) is string v && v.Length > 0;
        }
        catch { }
        on = !on;

        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey, true)
                ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (on)
                k.SetValue(RunValue, $"\"{Application.ExecutablePath}\" --hidden");
            else
                k.DeleteValue(RunValue, false);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not change autostart.\n\n" + ex.Message,
                "FreeLLM Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ══════════════════════════════════════════════
    //  EXIT
    // ══════════════════════════════════════════════

    private static void QuitApp()
    {
        _quitting = true;
        _poll?.Stop();
        StopServer(silent: true);
        _tray?.Dispose();
        _tray = null;
        _http.Dispose();
        _window?.Close();
    }

    private static void OpenExternal(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch { }
    }
}

