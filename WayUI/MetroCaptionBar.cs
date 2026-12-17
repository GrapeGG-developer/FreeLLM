using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro caption bar: large thin title, minimal controls, black background.
/// True Metro/Windows 8 style with large typography.
/// </summary>
internal sealed class MetroCaptionBar : Control
{
    private readonly Image? _logo;
    private readonly Button _btnMin;
        private readonly Button _btnClose;

    private Point _dragStart;
    private bool _isDragging;

    public Action? Minimize { get; set; }
        public Action? Close { get; set; }

    public MetroCaptionBar()
    {
        Height = 48;
        BackColor = WayPalette.Surface;
        Cursor = Cursors.Default;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint, true);

        // Load logo
        try
        {
            var dir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
            var logoPath = Path.Combine(dir, "Logo.png");
            if (File.Exists(logoPath))
                _logo = Image.FromFile(logoPath);
        }
        catch { }

        // Metro buttons - large and square
        _btnMin = new Button
        {
            Width = 48,
            Height = 48,
            FlatStyle = FlatStyle.Flat,
            Text = "—"
        };
        _btnMin.FlatAppearance.BorderSize = 0;
        _btnMin.FlatAppearance.MouseOverBackColor = WayPalette.TileHover;
        _btnMin.FlatAppearance.MouseDownBackColor = WayPalette.TilePress;
        _btnMin.BackColor = WayPalette.Surface;
        _btnMin.Font = WayFonts.ThinFont(16f);
        _btnMin.ForeColor = WayPalette.TextSecondary;
        _btnMin.Click += (s, e) => Minimize?.Invoke();

        _btnClose = new Button
        {
            Width = 48,
            Height = 48,
            FlatStyle = FlatStyle.Flat,
            Text = "✕"
        };
        _btnClose.FlatAppearance.BorderSize = 0;
        _btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 60, 60);
        _btnClose.FlatAppearance.MouseDownBackColor = Color.FromArgb(140, 40, 40);
        _btnClose.BackColor = WayPalette.Surface;
        _btnClose.Font = WayFonts.ThinFont(16f);
        _btnClose.ForeColor = WayPalette.Text;
        _btnClose.Click += (s, e) => Close?.Invoke();

        Controls.Add(_btnClose);
        Controls.Add(_btnMin);

        Resize += (s, e) => LayoutButtons();
    }

    private void LayoutButtons()
    {
        int x = Width - 48 * 2;
        _btnMin.Location = new Point(x, 0);
        _btnClose.Location = new Point(x + 48, 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Logo - larger for Metro feel
        if (_logo != null)
        {
            int tileSize = 48; // Increased from 36 to 48
            int x = 20;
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

        // App name - extra large thin Metro text
        using (var f = WayFonts.ThinFont(24f))
        using (var br = new SolidBrush(WayPalette.Text))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString("FreeLLM", f, br,
                new RectangleF(72, 0, Width - 72 - 48 * 3 - 20, Height), sf);
        }

        // Bottom line divider
        using (var pen = new Pen(WayPalette.Line, 1))
            g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && e.X < Width - 48 * 2)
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
        // Double click to maximize removed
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