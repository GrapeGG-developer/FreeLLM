using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro/Windows 8 style borderless window: caption bar on top and the
/// content host filling all remaining space.
/// </summary>
internal sealed class MetroWindow : Form
{
    public readonly MetroCaptionBar Caption;
    public readonly MetroContentHost Content;

    public MetroWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = WayPalette.Surface;
        ForeColor = WayPalette.Text;
        DoubleBuffered = true;

        Width = 980;
        Height = 660;
        MinimumSize = new Size(820, 540);

        Caption = new MetroCaptionBar
        {
            Dock = DockStyle.Top,
        };

        Content = new MetroContentHost
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface,
        };

        Controls.Add(Content);
        Controls.Add(Caption);
    }

    public void RestoreFromTray()
    {
        ShowInTaskbar = true;
        if (!Visible) Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Caption.Dispose();
            Content.Dispose();
        }
        base.Dispose(disposing);
    }
}
