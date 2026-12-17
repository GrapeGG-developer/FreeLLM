using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro/Windows 8 style: black borderless, no rounded corners,
/// flat caption bar with large thin title. F11 toggles fullscreen.
/// </summary>
internal sealed class WayWindow : Form
{
    public readonly WayCaptionBar Caption;
    public readonly WayBrandingBar Branding;

    public WayWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = WayPalette.Surface;
        ForeColor = WayPalette.Text;
        // No fullscreen toggle — Metro style keeps window at normal size
        // (1100x720 default, minimum 800x500)
        MinimumSize = new Size(800, 500);
        Width = 1100;
        Height = 720;
        ShowInTaskbar = true;
        // No rounded corners — Metro is flat

        Caption = new WayCaptionBar { Dock = DockStyle.Top };
        Branding = new WayBrandingBar { Dock = DockStyle.Bottom };

        Controls.Add(Branding);
        Controls.Add(Caption);
    }

    public void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    public void RestoreFromTray()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // F11 fullscreen toggle removed — Metro style keeps window size fixed
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Caption.Dispose();
            Branding.Dispose();
        }
        base.Dispose(disposing);
    }
}
