using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro caption bar: black, flat, large thin title on the left,
/// two square caption buttons (min / close) on the right.
/// No rounded corners — true Metro.
/// </summary>
internal sealed class WayCaptionBar : Control
{
    private readonly Image? _logo;
    private readonly Button _btnMin;
    private readonly Button _btnClose;

    private Point _dragStart;
    private bool _isDragging;

    public Action? Minimize { get; set; }
    public Action? Close { get; set; }

    public WayCaptionBar()
    {
        Height = 40;
        BackColor = WayPalette.Surface;
        Cursor = Cursors.Default;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint, true);

        try
        {
            var dir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
            var logoPath = Path.Combine(dir, "Logo.png");
            if (File.Exists(logoPath))
                _logo = Image.FromFile(logoPath);
        }
        catch { }

        _btnMin = new Button { Width = 46, Height = 40, FlatStyle = FlatStyle.Flat };
        _btnMin.FlatAppearance.BorderSize = 0;
        _btnMin.FlatAppearance.MouseOverBackColor = WayPalette.TileHover;
        _btnMin.FlatAppearance.MouseDownBackColor = WayPalette.TilePress;
        _btnMin.BackColor = WayPalette.Surface;
        _btnMin.Click += (s, e) => Minimize?.Invoke();

        
        _btnClose = new Button { Width = 46, Height = 40, FlatStyle = FlatStyle.Flat };
        _btnClose.FlatAppearance.BorderSize = 0;
        _btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 60, 60);
        _btnClose.FlatAppearance.MouseDownBackColor = Color.FromArgb(140, 40, 40);
        _btnClose.BackColor = WayPalette.Surface;
        _btnClose.Click += (s, e) => Close?.Invoke();

        Controls.Add(_btnClose);
        Controls.Add(_btnMin);

        Resize += (s, e) => LayoutButtons();
    }

    private void LayoutButtons()
    {
        int x = Width - 46 * 2;
        _btnMin.Location = new Point(x, 0);
        _btnClose.Location = new Point(x + 46, 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Logo — native 28×28, no squish, no rounding
        if (_logo != null)
        {
            int tileSize = 28;
            int x = 10;
            int y = (Height - tileSize) / 2;

            // Preserve aspect ratio
            int logoW = tileSize;
            int logoH = (int)((double)_logo.Height * tileSize / _logo.Width);
            if (logoH > tileSize)
            {
                logoH = tileSize;
                logoW = (int)((double)_logo.Width * tileSize / _logo.Height);
                y = (Height - logoH) / 2;
            }
            else
            {
                y = (Height - logoH) / 2;
            }
            g.DrawImage(_logo, x, y, logoW, logoH);
        }

        // App name — large thin Metro text
        using (var f = WayFonts.ThinFont(18f))
        using (var br = new SolidBrush(WayPalette.Text))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString("FreeLLM", f, br,
                new RectangleF(46, 0, Width - 46 - 46 * 2 - 20, Height), sf);
        }

        // Caption button glyphs — thin Metro
        DrawGlyph(g, _btnMin, "—");
        DrawGlyph(g, _btnClose, "✕");
    }

    private void DrawGlyph(Graphics g, Button btn, string glyph)
    {
        using var f = WayFonts.ThinFont(12f);
        using var br = new SolidBrush(WayPalette.TextSecondary);
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(glyph, f, br, btn.ClientRectangle, sf);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && e.X < Width - 46 * 2)
        {
            _isDragging = true;
            _dragStart = e.Location;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_isDragging)
        {
            var form = FindForm();
            if (form != null && form.WindowState != FormWindowState.Maximized)
                form.Location = new Point(form.Location.X + e.X - _dragStart.X,
                                          form.Location.Y + e.Y - _dragStart.Y);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _isDragging = false;
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        // Double click maximize removed — Metro style
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _btnMin.Dispose();
            _btnClose.Dispose();
            _logo?.Dispose();
        }
        base.Dispose(disposing);
    }
}
