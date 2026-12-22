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
    private int _cellW = 8, _cellH = 16;
    private const int PadX = 12, PadY = 8;
    private TerminalBuffer.Cell[,] _snapshot = new TerminalBuffer.Cell[0, 0];
    private int _pendingUpdate;
    private readonly Font _font;
    private readonly Font _boldFont;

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

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            SyncBufferSize();
            Invalidate();
        }
    }

    public int Columns => Math.Max(2, (Width - PadX * 2) / Math.Max(1, _cellW));
    public int Rows => Math.Max(2, (Height - PadY * 2) / Math.Max(1, _cellH));

    private void MeasureFont()
    {
        var sz = TextRenderer.MeasureText("W", _font, new Size(1000, 1000),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        _cellW = Math.Max(4, sz.Width);
        _cellH = Math.Max(8, _font.Height);
    }

    private void SyncBufferSize()
    {
        if (_buf == null || !IsHandleCreated) return;
        // Never collapse the buffer to 2x2 while the page is hidden or not laid out.
        if (Width < 120 || Height < 80) return;
        _buf.Resize(Columns, Rows);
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

            // Text runs grouped by foreground color + bold flag.
            int x = 0;
            while (x < cols)
            {
                if (_snapshot[y, x].Ch == ' ' || _snapshot[y, x].Ch == '\0')
                {
                    x++;
                    continue;
                }
                Color fg = _snapshot[y, x].Fg;
                bool bold = _snapshot[y, x].Bold;
                int runStart = x;
                sb.Clear();
                while (x < cols)
                {
                    ref var cell = ref _snapshot[y, x];
                    if (cell.Fg != fg || cell.Bold != bold) break;
                    char ch = cell.Ch;
                    if (ch == '\0') ch = ' ';
                    sb.Append(ch);
                    x++;
                }
                int runLen = x - runStart;
                if (sb.Length == 0) continue;
                var font = bold ? _boldFont : _font;
                var rect = new Rectangle(PadX + runStart * _cellW, py, runLen * _cellW + 2, _cellH);
                TextRenderer.DrawText(g, sb.ToString(), font, rect, fg,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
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
