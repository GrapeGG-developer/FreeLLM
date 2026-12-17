using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro content area: WayTabControl on top, WayStatusPill on the right,
/// active page fills the rest. No borders, no gradients.
/// </summary>
internal sealed class WayContentHost : Control
{
    public readonly WayTabControl Tabs;
    public readonly WayStatusPill Status;
    private readonly Panel _pageArea;

    public WayContentHost()
    {
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        Tabs = new WayTabControl
        {
            Dock = DockStyle.Top,
            Height = 48,
        };

        Status = new WayStatusPill
        {
            Dock = DockStyle.Right,
            Width = 240,
        };

        _pageArea = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface,
        };

        Controls.Add(_pageArea);
        Controls.Add(Status);
        Controls.Add(Tabs);
        Status.BringToFront();
    }

    public void AddPage(string tabName, Control page)
    {
        Tabs.AddTab(tabName, page);
        _pageArea.Controls.Add(page);
        page.Dock = DockStyle.Fill;
        page.Hide();
    }
}
