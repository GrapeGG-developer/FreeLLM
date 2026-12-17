using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro bottom bar: "GrapeScript · FreeLLM Dashboard" — large thin text,
/// black flat background, small Logo2 thumbnail on the right.
/// </summary>
internal sealed class WayBrandingBar : Control
{
    private readonly Image? _logo2;

    public WayBrandingBar()
    {
        Height = 28;
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint, true);

        try
        {
            var dir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
            var path = Path.Combine(dir, "Logo2.png");
            if (File.Exists(path))
                _logo2 = Image.FromFile(path);
        }
        catch { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Top divider
        using (var pen = new Pen(WayPalette.Line, 1))
            g.DrawLine(pen, 0, 0, Width, 0);

        // Branding — large thin Metro text
        using (var f = WayFonts.ThinFont(14f))
        using (var br = new SolidBrush(WayPalette.TextSecondary))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString("GrapeScript · FreeLLM Dashboard", f, br,
                new RectangleF(14, 0, Width - 14 - (_logo2 != null ? 48 : 0), Height), sf);
        }

        // Logo2 thumbnail — native 20×20, no squish
        if (_logo2 != null)
        {
            int size = 20;
            int x = Width - 36;
            int y = (Height - size) / 2;
            g.DrawImage(_logo2, x, y, size, size);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _logo2?.Dispose();
        base.Dispose(disposing);
    }
}
