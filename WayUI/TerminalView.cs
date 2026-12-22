using System.Drawing;
using System.Drawing.Text;
using System.Text;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Read-only terminal log view. Renders TerminalBuffer with colors.
/// Designed for smooth, low-CPU rendering: cell metrics are cached, rows are
/// copied under a single lock, text is drawn in colored runs instead of one
/// GDI call per character, and incoming output is coalesced into one
/// invalidation per UI message-loop pass.
/// </summary>
internal sealed class TerminalView : ScrollableControl
{
    private TerminalBuffer? _buf;
    private int _cellW = 9, _cellH = 19;
    private int _overhangRegular, _overhangBold;
    private const int PadX = 12, PadY = 8;
    private TerminalBuffer.Cell[,] _snapshot = new TerminalBuffer.Cell[0, 0];
    private int _pendingUpdate;
    private readonly Font _font;
    private readonly Font _boldFont;
    private readonly Dictionary<int, int> _glyphWidths = new();

    private static readonly TextFormatFlags MeasureFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    private static readonly TextFormatFlags DrawFlags =
        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public TerminalView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = true;
        AutoScroll = false;
        BackColor = WayPalette.TermBg;
        ForeColor = WayPalette.TermFg;

        _font = WayFonts.Terminal;
        _boldFont = WayFonts.TerminalBold;
    }

    public void Attach(TerminalBuffer buf)
    {
        _buf = buf;
        if (IsHandleCreated) MeasureFont();
        SyncBufferSize();
        Invalidate();
    }

    public void Detach() { _buf = null; Invalidate(); }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        MeasureFont();
        SyncBufferSize();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (IsHandleCreated) MeasureFont();
        SyncBufferSize();
        Invalidate();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        if (IsHandleCreated) MeasureFont();
        SyncBufferSize();
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            if (IsHandleCreated) MeasureFont();
            SyncBufferSize();
            Invalidate();
        }
    }

    public int Columns => Math.Max(2, (Width - PadX * 2) / Math.Max(1, _cellW));
    public int Rows => Math.Max(2, (Height - PadY * 2) / Math.Max(1, _cellH));

    private void MeasureFont()
    {
        if (!IsHandleCreated) return;
        using var g = CreateGraphics();
        var proposed = new Size(8192, 1024);

        // TextRenderer.MeasureText adds the same glyph overhang to every string,
        // so measuring a single "W" over-reports the advance width (e.g. 18px
        // instead of the real 9px cell). Use the difference between two runs to
        // get the exact per-character advance used by TextRenderer.DrawText.
        var reg16 = TextRenderer.MeasureText(g, new string('M', 16), _font, proposed, MeasureFlags);
        var reg32 = TextRenderer.MeasureText(g, new string('M', 32), _font, proposed, MeasureFlags);
        var reg1 = TextRenderer.MeasureText(g, "M", _font, proposed, MeasureFlags);
        int advR = (reg32.Width - reg16.Width) / 16;
        if (advR < 1) advR = Math.Max(1, reg16.Width / 16);
        _overhangRegular = reg1.Width - advR;

        var bold16 = TextRenderer.MeasureText(g, new string('M', 16), _boldFont, proposed, MeasureFlags);
        var bold32 = TextRenderer.MeasureText(g, new string('M', 32), _boldFont, proposed, MeasureFlags);
        var bold1 = TextRenderer.MeasureText(g, "M", _boldFont, proposed, MeasureFlags);
        int advB = (bold32.Width - bold16.Width) / 16;
        if (advB < 1) advB = Math.Max(1, bold16.Width / 16);
        _overhangBold = bold1.Width - advB;

        _cellW = Math.Max(1, Math.Max(advR, advB));
        int h = Math.Max(reg16.Height, bold16.Height);
        _cellH = Math.Max(8, h);
        _glyphWidths.Clear();
    }

    private void SyncBufferSize()
    {
        if (_buf == null || !IsHandleCreated) return;
        // Never collapse the buffer to 2x2 while the page is hidden or not laid out.
        if (Width < 120 || Height < 80) return;
        _buf.Resize(Columns, Rows);
    }

    private static char Normalize(char c)
    {
        if (c == '\0' || c < ' ' || c == '\u007f' || char.IsSurrogate(c)) return ' ';
        return c;
    }

    private int GlyphAdvance(Graphics g, char ch, bool bold)
    {
        int key = ((int)ch << 1) | (bold ? 1 : 0);
        if (_glyphWidths.TryGetValue(key, out int w)) return w;
        var font = bold ? _boldFont : _font;
        var sz = TextRenderer.MeasureText(g, ch.ToString(), font, new Size(8192, 1024), MeasureFlags);
        w = sz.Width - (bold ? _overhangBold : _overhangRegular);
        _glyphWidths[key] = w;
        return w;
    }

    private bool IsSpecialChar(Graphics g, char ch, bool bold)
    {
        // ASCII glyphs of the monospace terminal face always advance by _cellW.
        if (ch >= ' ' && ch <= '~') return false;
        return GlyphAdvance(g, ch, bold) != _cellW;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        if (_buf == null)
        {
            DrawPlaceholder(g, "Ожидание вывода…");
            return;
        }

        int cols = Math.Min(_buf.Cols, Columns);
        int rows = Math.Min(_buf.Rows, Rows);
        if (cols <= 0 || rows <= 0)
        {
            DrawPlaceholder(g, "Ожидание вывода…");
            return;
        }

        if (_snapshot.GetLength(0) < rows || _snapshot.GetLength(1) < cols)
            _snapshot = new TerminalBuffer.Cell[Math.Max(rows, _buf.Rows), Math.Max(cols, _buf.Cols)];
        _buf.CopyTo(_snapshot, rows, cols);

        // Quick empty check
        bool isEmpty = true;
        for (int y = 0; y < rows && isEmpty; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                char ch = _snapshot[y, x].Ch;
                if (ch != ' ' && ch != '\0') { isEmpty = false; break; }
            }
        }
        if (isEmpty)
        {
            DrawPlaceholder(g, "Ожидание вывода…");
            return;
        }

        var sb = new StringBuilder(cols);
        for (int y = 0; y < rows; y++)
        {
            int py = PadY + y * _cellH;

            // Background runs
            int start = 0;
            while (start < cols)
            {
                Color bg = _snapshot[y, start].Bg;
                int end = start + 1;
                while (end < cols && _snapshot[y, end].Bg == bg) end++;
                if (bg != BackColor)
                {
                    using var br = new SolidBrush(bg);
                    g.FillRectangle(br, PadX + start * _cellW, py, (end - start) * _cellW, _cellH);
                }
                start = end;
            }

            // Text runs grouped by foreground color + bold flag. Every run is
            // placed on the exact cell grid; glyphs wider/narrower than one cell
            // (fallback symbols) are drawn alone into their own cell so they can
            // never shift the rest of the row.
            int x = 0;
            while (x < cols)
            {
                char first = Normalize(_snapshot[y, x].Ch);
                if (first == ' ')
                {
                    x++;
                    continue;
                }
                Color fg = _snapshot[y, x].Fg;
                bool bold = _snapshot[y, x].Bold;
                int runStart = x;
                int end = x;
                sb.Clear();
                while (end < cols)
                {
                    ref var cell = ref _snapshot[y, end];
                    if (cell.Fg != fg || cell.Bold != bold) break;
                    char ch = Normalize(cell.Ch);
                    if (ch != ' ' && IsSpecialChar(g, ch, bold)) break;
                    sb.Append(ch);
                    end++;
                }
                var font = bold ? _boldFont : _font;
                if (end > runStart)
                {
                    var rect = new Rectangle(PadX + runStart * _cellW, py, (end - runStart) * _cellW, _cellH);
                    TextRenderer.DrawText(g, sb.ToString(), font, rect, fg, DrawFlags);
                    x = end;
                    continue;
                }
                // Special glyph: clip it to its own cell.
                char single = Normalize(_snapshot[y, x].Ch);
                var cellRect = new Rectangle(PadX + x * _cellW, py, _cellW, _cellH);
                TextRenderer.DrawText(g, single.ToString(), font, cellRect, fg, DrawFlags);
                x++;
            }
        }
    }

    private void DrawPlaceholder(Graphics g, string text)
    {
        if (Width <= 8 || Height <= 8) return;
        using var br = new SolidBrush(WayPalette.TextMuted);
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, WayFonts.UI, br, ClientRectangle, sf);
    }

    /// <summary>Thread-safe, coalesced repaint request from server output threads.</summary>
    public void OnDataReceived()
    {
        if (IsDisposed) return;
        if (!IsHandleCreated)
        {
            Interlocked.Exchange(ref _pendingUpdate, 0);
            return;
        }
        if (Interlocked.CompareExchange(ref _pendingUpdate, 1, 0) != 0) return;
        try
        {
            BeginInvoke(new Action(() =>
            {
                Interlocked.Exchange(ref _pendingUpdate, 0);
                if (!IsDisposed && IsHandleCreated) Invalidate();
            }));
        }
        catch
        {
            Interlocked.Exchange(ref _pendingUpdate, 0);
        }
    }
}
