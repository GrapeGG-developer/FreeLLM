using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro caption bar: app logo + title on the left, category buttons
/// (Терминал / Дашборд / О Free-LLM) next to the title, and the two square
/// caption buttons (minimize / close) on the right.
/// Settings live inside the About page.
/// </summary>
internal sealed class MetroCaptionBar : Control
{
    public const string CategoryTerminal = "Terminal";
    public const string CategoryDashboard = "Dashboard";
    public const string CategoryAbout = "About";

    private readonly Image? _logo;
    private readonly Font _titleFont;
    private readonly Button? _btnMin;
    private readonly Button? _btnClose;
    private readonly List<CategoryButton> _categoryButtons = new();
    private readonly int _categoriesStartX;

    // Bright, high-contrast colours for the active-tab accent underlines.
    private static readonly Color[] AccentPalette =
    {
        Color.FromArgb(0xFF, 0x5E, 0x5E), // coral
        Color.FromArgb(0xFF, 0x8A, 0x3D), // orange
        Color.FromArgb(0xFF, 0xC8, 0x3D), // amber
        Color.FromArgb(0xF5, 0xE0, 0x4A), // yellow
        Color.FromArgb(0x9B, 0xE8, 0x4F), // lime
        Color.FromArgb(0x4A, 0xDE, 0x80), // green
        Color.FromArgb(0x2E, 0xD4, 0xBF), // teal
        Color.FromArgb(0x38, 0xD6, 0xF5), // cyan
        Color.FromArgb(0x4D, 0xA6, 0xFF), // sky
        Color.FromArgb(0x5B, 0x8D, 0xFF), // blue
        Color.FromArgb(0x8B, 0x7C, 0xFF), // indigo
        Color.FromArgb(0xB8, 0x7C, 0xFF), // violet
        Color.FromArgb(0xE0, 0x7C, 0xFF), // purple
        Color.FromArgb(0xFF, 0x6E, 0xD8), // magenta
        Color.FromArgb(0xFF, 0x8F, 0xB8), // pink
        Color.FromArgb(0xFF, 0xB4, 0x6E), // peach
    };

    private Point _dragOffset;
    private bool _isDragging;

    public Action? Minimize { get; set; }
    public Action? Close { get; set; }
    public event Action<string>? CategorySelected;

    public MetroCaptionBar()
    {
        Height = 64;
        BackColor = WayPalette.Surface;
        Cursor = Cursors.Default;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);

        _logo = AssetLoader.LoadImage("Logo3.png");
        _titleFont = WayFonts.ThinFont(26f);

        // Category buttons next to the title (Settings moved inside About).
        var categories = new (string Key, string Label, string Icon)[]
        {
            (CategoryTerminal, "Терминал", "Terminal.png"),
            (CategoryDashboard, "Дашборд", "Dashboard.png"),
            (CategoryAbout, "О Free-LLM", "About.png"),
        };

        // Approximate width used to decide where categories start.
        int titleWidth = TextRenderer.MeasureText("FreeLLM", _titleFont).Width;
        int logoRight = 16 + 40; // logo x + width
        int titleX = logoRight + 10;
        _categoriesStartX = titleX + titleWidth + 22;

        int x = _categoriesStartX;
        int gap = 8;
        foreach (var (key, label, icon) in categories)
        {
            var btn = new CategoryButton(key, label, AssetLoader.LoadImage(icon))
            {
                Location = new Point(x, (Height - 44) / 2),
                TabStop = false,
            };
            btn.Click += (s, e) =>
            {
                // Re-roll all three accents on every tab click; each tab gets
                // its own distinct colour pair so the active one stands out.
                RandomizeCategoryColors();
                CategorySelected?.Invoke(btn.CategoryKey);
            };
            _categoryButtons.Add(btn);
            Controls.Add(btn);
            x += btn.Width + gap;
        }

        // Initial random accents: three different colours right from startup.
        RandomizeCategoryColors();

        // Caption buttons on the right.
        var btnMin = CreateCaptionButton("—");
        btnMin.Click += (s, e) => Minimize?.Invoke();
        var btnClose = CreateCaptionButton("✕");
        btnClose.ForeColor = WayPalette.Text;
        btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 60, 60);
        btnClose.FlatAppearance.MouseDownBackColor = Color.FromArgb(140, 40, 40);
        btnClose.Click += (s, e) => Close?.Invoke();

        _btnMin = btnMin;
        _btnClose = btnClose;

        Controls.Add(_btnMin);
        Controls.Add(_btnClose);
        LayoutButtons();
    }

    private static Button CreateCaptionButton(string glyph)
    {
        var btn = new Button
        {
            Width = 44,
            Height = 44,
            FlatStyle = FlatStyle.Flat,
            Text = glyph,
            Font = WayFonts.ThinFont(16f),
            ForeColor = WayPalette.TextSecondary,
            BackColor = WayPalette.Surface,
            TabStop = false,
            Cursor = Cursors.Hand,
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = WayPalette.TileHover;
        btn.FlatAppearance.MouseDownBackColor = WayPalette.TilePress;
        return btn;
    }

    public void SetActiveCategory(string? category)
    {
        foreach (var btn in _categoryButtons)
            btn.SetActive(string.Equals(btn.CategoryKey, category, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Shuffles the bright palette and gives each category button a unique
    /// pair of colours (all pairs use different colours across the bar).
    /// </summary>
    private void RandomizeCategoryColors()
    {
        int tabs = _categoryButtons.Count;
        if (tabs == 0) return;

        var pool = new List<Color>(AccentPalette);
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        int cursor = 0;
        foreach (var btn in _categoryButtons)
        {
            Color primary = pool[cursor++ % pool.Count];
            Color secondary = pool[cursor++ % pool.Count];
            btn.SetAccent(primary, secondary);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutButtons();
        Invalidate();
    }

    private void LayoutButtons()
    {
        if (_btnMin == null || _btnClose == null) return;
        var btnMin = _btnMin;
        var btnClose = _btnClose;
        int y = (Height - 44) / 2;
        int closeX = Width - 44 - 8;
        int minX = closeX - 44 - 4;
        btnClose.Location = new Point(closeX, y);
        btnMin.Location = new Point(minX, y);

        // If the window gets very narrow, keep categories left of the caption buttons.
        int rightLimit = minX - 12;
        foreach (var btn in _categoryButtons)
        {
            if (btn.Right > rightLimit)
                btn.Visible = false;
            else
                btn.Visible = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        // App logo
        if (_logo != null)
        {
            var fit = AssetLoader.Fit(_logo, new Rectangle(16, (Height - 40) / 2, 40, 40));
            g.DrawImage(_logo, fit);
        }

        // App title
        int titleX = 16 + 40 + 10;
        int titleRight = _categoriesStartX - 10;
        using (var br = new SolidBrush(WayPalette.Text))
        using (var sf = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        })
        {
            int titleW = Math.Max(10, titleRight - titleX);
            if (Height > 0)
                g.DrawString("FreeLLM", _titleFont, br,
                    new RectangleF(titleX, 0, titleW, Height), sf);
        }

        // Bottom divider
        using (var pen = new Pen(WayPalette.Line, 1))
            g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
    }

    // ── Dragging ──────────────────────────────────────────────

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var form = FindForm();
        if (form == null) return;
        _isDragging = true;
        var p = PointToScreen(e.Location);
        _dragOffset = new Point(p.X - form.Left, p.Y - form.Top);
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isDragging) return;
        var form = FindForm();
        if (form == null) return;
        if (form.WindowState == FormWindowState.Maximized)
        {
            _isDragging = false;
            Capture = false;
            return;
        }
        var pos = Cursor.Position;
        form.Location = new Point(pos.X - _dragOffset.X, pos.Y - _dragOffset.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _isDragging = false;
        Capture = false;
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        var form = FindForm();
        if (form == null) return;
        if (form.WindowState == FormWindowState.Maximized)
        {
            form.WindowState = FormWindowState.Normal;
        }
        else
        {
            form.WindowState = FormWindowState.Maximized;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont.Dispose();
            _btnMin?.Dispose();
            _btnClose?.Dispose();
            foreach (var b in _categoryButtons) b.Dispose();
        }
        base.Dispose(disposing);
    }
}

/// <summary>
/// Flat Metro category button with an icon, Russian label, hover/pressed
/// states and an animated-feeling accent underline for the active category.
/// </summary>
internal sealed class CategoryButton : Control
{
    private readonly Image? _icon;
    private readonly Font _font;
    private bool _active;
    private bool _hover;
    private bool _pressed;
    private Color _accentPrimary = WayPalette.Accent;
    private Color _accentSecondary = WayPalette.AccentSoft;

    public string CategoryKey { get; }

    public CategoryButton(string categoryKey, string label, Image? icon)
    {
        CategoryKey = categoryKey;
        _icon = icon;
        Text = label;
        AccessibleName = label;
        Cursor = Cursors.Hand;
        BackColor = WayPalette.Surface;
        _font = WayFonts.ThinFont(15f);

        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = WayPalette.Surface;

        int textW = TextRenderer.MeasureText(label, _font).Width;
        Width = Math.Clamp(36 + textW + 16, 100, 160);
        Height = 44;
    }

    public void SetActive(bool active)
    {
        if (_active == active) return;
        _active = active;
        Invalidate();
    }

    public void SetAccent(Color primary, Color secondary)
    {
        if (_accentPrimary == primary && _accentSecondary == secondary) return;
        _accentPrimary = primary;
        _accentSecondary = secondary;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        Color bg = _pressed
            ? (_active ? WayPalette.Blend(WayPalette.TilePress, _accentPrimary, 0.16) : WayPalette.TilePress)
            : _hover
                ? (_active ? WayPalette.Blend(WayPalette.TileHover, _accentPrimary, 0.18) : WayPalette.TileHover)
                : _active
                    ? WayPalette.Blend(WayPalette.Tile, _accentPrimary, 0.20)
                    : WayPalette.Surface;
        using (var b = new SolidBrush(bg))
            g.FillRectangle(b, ClientRectangle);

        if (_active)
            DrawActiveUnderline(g);

        if (_icon != null)
        {
            var fit = AssetLoader.Fit(_icon, new Rectangle(9, (Height - 24) / 2, 24, 24));
            g.DrawImage(_icon, fit);
        }

        using var brush = new SolidBrush(_active ? WayPalette.Text : WayPalette.TextSecondary);
        var sf = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        g.DrawString(Text, _font, brush,
            new RectangleF(40, 0, Width - 46, Height), sf);
    }

    /// <summary>
    /// Active-tab underline: a horizontal gradient between the tab's current
    /// random accent pair. Every click re-rolls a distinct pair per tab.
    /// </summary>
    private void DrawActiveUnderline(Graphics g)
    {
        int x0 = 10;
        int x1 = Width - 10;
        int lineWidth = x1 - x0;
        if (lineWidth <= 2) return;

        const int lineHeight = 4;
        int y = Height - lineHeight;
        var rect = new Rectangle(x0, y, lineWidth, lineHeight);
        using var brush = new LinearGradientBrush(
            rect, _accentPrimary, _accentSecondary, LinearGradientMode.Horizontal);
        g.FillRectangle(brush, rect);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _font.Dispose();
        base.Dispose(disposing);
    }
}
