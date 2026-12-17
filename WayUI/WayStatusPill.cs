using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro status pill: flat square tile with a status dot + large thin text.
/// No rounded corners — true Metro.
/// </summary>
internal sealed class WayStatusPill : Control
{
    private Color _dotColor = WayPalette.Warn;
    private string _text = "starting…";

    public WayStatusPill()
    {
        Height = 32;
        Width = 240;
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint, true);
    }

    public void SetRunning(string url)
    {
        _dotColor = WayPalette.Ok;
        _text = $"running · {url}";
        Invalidate();
    }

    public void SetOffline()
    {
        _dotColor = WayPalette.Warn;
        _text = "free-llm offline";
        Invalidate();
    }

    public void SetStarting()
    {
        _dotColor = WayPalette.Info;
        _text = "starting…";
        Invalidate();
    }

    public void SetError(string msg)
    {
        _dotColor = WayPalette.Error;
        _text = msg.Length > 36 ? msg.Substring(0, 36) + "…" : msg;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Flat Metro tile background
        using (var bg = new SolidBrush(WayPalette.Tile))
            g.FillRectangle(bg, 8, 4, ClientRectangle.Width - 16, ClientRectangle.Height - 8);

        // Dot — Metro square accent
        int dotX = 16;
        int dotY = Height / 2 - 4;
        using (var br = new SolidBrush(_dotColor))
            g.FillRectangle(br, dotX, dotY, 8, 8);

        // Text — large thin Metro
        using (var f = WayFonts.ThinFont(13f))
        using (var br = new SolidBrush(WayPalette.Text))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString(_text, f, br,
                new RectangleF(32, 0, Width - 38, Height), sf);
        }
    }
}
