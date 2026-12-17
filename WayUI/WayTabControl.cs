using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro tabs: flat square tiles, no rounded corners, large thin labels,
/// accent underline on active tab.
/// </summary>
internal sealed class WayTabControl : Control
{
    private readonly List<string> _tabNames = new();
    private int _selectedIndex = 0;
    private readonly List<Control> _pages = new();

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            _selectedIndex = value;
            Invalidate();
            ShowPage();
        }
    }

    public void AddTab(string name, Control page)
    {
        _tabNames.Add(name);
        _pages.Add(page);
        page.Hide();
        Invalidate();
        ShowPage();
    }

    private void ShowPage()
    {
        foreach (var p in _pages) p.Hide();
        if (_selectedIndex >= 0 && _selectedIndex < _pages.Count)
            _pages[_selectedIndex].Show();
    }

    public WayTabControl()
    {
        Height = 48;
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Bottom divider
        using (var pen = new Pen(WayPalette.Line, 1))
            g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

        int x = 8;
        int tabH = Height - 12;
        int tabY = 6;

        for (int i = 0; i < _tabNames.Count; i++)
        {
            string name = _tabNames[i];
            int tabW = g.MeasureString(name, WayFonts.Tile).ToSize().Width + 40;
            bool active = i == _selectedIndex;

            if (active)
            {
                // Flat Metro tile (no rounded corners)
                using (var bg = new SolidBrush(WayPalette.Tile))
                    g.FillRectangle(bg, x, tabY, tabW, tabH);

                // Accent underline
                using (var accentPen = new Pen(WayPalette.Accent, 3))
                    g.DrawLine(accentPen, x + 16, tabY + tabH, x + tabW - 16, tabY + tabH);
            }

            // Large thin label
            using (var br = new SolidBrush(active ? WayPalette.Text : WayPalette.TextSecondary))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
                g.DrawString(name, WayFonts.Tile, br,
                    new RectangleF(x + 20, tabY, tabW - 40, tabH), sf);
            }

            x += tabW + 6;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int x = 8;
        int tabH = Height - 12;
        int tabY = 6;

        using var g = CreateGraphics();
        for (int i = 0; i < _tabNames.Count; i++)
        {
            int tabW = g.MeasureString(_tabNames[i], WayFonts.Tile).ToSize().Width + 40;
            var rect = new Rectangle(x, tabY, tabW, tabH);
            if (rect.Contains(e.Location))
            {
                SelectedIndex = i;
                return;
            }
            x += tabW + 6;
        }
    }
}
