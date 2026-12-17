using System;
using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Read-only terminal log view. Renders TerminalBuffer with colors,
/// auto-scrolls on new data, click to toggle auto-scroll.
/// </summary>
internal sealed class TerminalView : ScrollableControl
{
    private TerminalBuffer? _buf;
    private readonly System.Windows.Forms.Timer _scrollTimer;
    private bool _autoScroll = true;
    private int _cellW = 8, _cellH = 16;
    private int _padX = 14, _padY = 10;
    private Font _font;
    private Font? _boldFont;

    public TerminalView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoScroll = true;
        HorizontalScroll.Enabled = false;
        BackColor = WayPalette.TermBg;
        ForeColor = WayPalette.TermFg;

        string face = "Cascadia Mono";
        try
        {
            using var coll = new System.Drawing.Text.InstalledFontCollection();
            bool found = false;
            foreach (var f in coll.Families)
                if (string.Equals(f.Name, face, StringComparison.OrdinalIgnoreCase)) { found = true; break; }
            if (!found) face = "Consolas";
        }
        catch { face = "Consolas"; }

        _font = new Font(face, 11.5f, FontStyle.Regular, GraphicsUnit.Point);

        _scrollTimer = new System.Windows.Forms.Timer { Interval = 50 };
        _scrollTimer.Tick += (s, e) =>
        {
            if (_autoScroll && VerticalScroll.Visible)
                VerticalScroll.Value = VerticalScroll.Maximum;
        };
    }

    public void Attach(TerminalBuffer buf)
    {
        _buf = buf;
        MeasureFont();
        Invalidate();
    }

    public void Detach() { _buf = null; Invalidate(); }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        MeasureFont();
        _buf?.Resize(Columns, Rows);
        Invalidate();
    }

    public int Columns => Math.Max(2, (Width - _padX * 2) / Math.Max(1, _cellW));
    public int Rows => Math.Max(2, (Height - _padY * 2) / Math.Max(1, _cellH));

    private void MeasureFont()
    {
        using var g = CreateGraphics();
        var sz = TextRenderer.MeasureText(g, "W", _font, new Size(0, 0), TextFormatFlags.NoPadding);
        _cellW = Math.Max(4, sz.Width);
        _cellH = Math.Max(8, _font.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        if (_buf == null)
        {
            // Empty state - show placeholder
            using var br = new SolidBrush(WayPalette.TextMuted);
            using var f = WayFonts.ThinFont(14f);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("No output yet", f, br, ClientRectangle, sf);
            return;
        }

        // Check if buffer is empty
        bool isEmpty = true;
        for (int y = 0; y < Math.Min(_buf.Rows, Rows); y++)
        {
            var row = _buf.GetRow(y);
            for (int x = 0; x < Math.Min(_buf.Cols, Columns); x++)
            {
                if (row[x].Ch != ' ' && row[x].Ch != '\0')
                {
                    isEmpty = false;
                    break;
                }
            }
            if (!isEmpty) break;
        }

        if (isEmpty)
        {
            // Empty state - show placeholder
            using var br = new SolidBrush(WayPalette.TextMuted);
            using var f = WayFonts.ThinFont(14f);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("Waiting for output…", f, br, ClientRectangle, sf);
            return;
        }

        // Render terminal content
        MeasureFont();
        int cols = Math.Min(_buf.Cols, Columns);
        int rows = Math.Min(_buf.Rows, Rows);

        for (int y = 0; y < rows; y++)
        {
            var row = _buf.GetRow(y);
            int py = _padY + y * _cellH;

            // Background runs
            int start = 0;
            while (start < cols)
            {
                Color bg = row[start].Bg;
                int end = start + 1;
                while (end < cols && row[end].Bg == bg) end++;
                if (bg != BackColor)
                {
                    using var br = new SolidBrush(bg);
                    g.FillRectangle(br, _padX + start * _cellW, py, (end - start) * _cellW, _cellH);
                }
                start = end;
            }

            // Characters
            for (int x = 0; x < cols; x++)
            {
                var c = row[x];
                if (c.Ch == ' ' || c.Ch == '\0') continue;
                var font = c.Bold
                    ? (_boldFont ??= new Font(_font.FontFamily, _font.Size, FontStyle.Bold, _font.Unit))
                    : _font;
                var rect = new Rectangle(_padX + x * _cellW, py, _cellW, _cellH);
                TextRenderer.DrawText(g, c.Ch.ToString(), font, rect, c.Fg,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }
    }

    public void OnDataReceived()
    {
        if (IsDisposed) return;
        BeginInvoke(new Action(() => { Invalidate(); _scrollTimer.Start(); }));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _autoScroll = !_autoScroll;
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _scrollTimer.Dispose();
            _boldFont?.Dispose();
            _font?.Dispose();
        }
        base.Dispose(disposing);
    }
}
