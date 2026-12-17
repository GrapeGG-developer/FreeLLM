using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro/Windows 8 style window: normal size, black background,
/// large tile-based interface with minimal chrome.
/// </summary>
internal sealed class MetroWindow : Form
{
    public readonly MetroCaptionBar Caption;
    public readonly MetroContentHost Content;
    public readonly MetroBrandingBar Branding;

    public MetroWindow()
    {
        // Metro style: no border, normal window size
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = WayPalette.Surface;
        ForeColor = WayPalette.Text;

        // Normal window size (not fullscreen)
        Width = 1100;
        Height = 720;
        MinimumSize = new Size(800, 500);

        // Metro caption bar at top
        Caption = new MetroCaptionBar
        {
            Dock = DockStyle.Top,
            Height = 48
        };

        // Main content area
        Content = new MetroContentHost
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface
        };

        // Metro branding bar at bottom
        Branding = new MetroBrandingBar
        {
            Dock = DockStyle.Bottom,
            Height = 32
        };

        Controls.Add(Branding);
        Controls.Add(Content);
        Controls.Add(Caption);
    }

    public void RestoreFromTray()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Caption.Dispose();
            Content.Dispose();
            Branding.Dispose();
        }
        base.Dispose(disposing);
    }
}