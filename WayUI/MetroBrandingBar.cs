using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro branding bar: minimal design with large thin text.
/// True Metro/Windows 8 style.
/// </summary>
internal sealed class MetroBrandingBar : Control
{
    private readonly Image? _logo2;

    public MetroBrandingBar()
    {
        Height = 32;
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

        // Branding - extra large thin Metro text
        using (var f = WayFonts.ThinFont(16f))
        using (var br = new SolidBrush(WayPalette.TextSecondary))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString("GrapeScript · FreeLLM Dashboard", f, br,
                new RectangleF(20, 0, Width - 20 - (_logo2 != null ? 48 : 0), Height), sf);
        }

        // Logo2 thumbnail - preserve aspect ratio, not stretched
        if (_logo2 != null)
        {
            int maxSize = 32; // Increased from 24 to 32
            int x = Width - 52;
            int y = (Height - maxSize) / 2;
            int logoW = maxSize;
            int logoH = (int)((double)_logo2.Height * maxSize / _logo2.Width);
            if (logoH > maxSize)
            {
                logoH = maxSize;
                logoW = (int)((double)_logo2.Width * maxSize / _logo2.Height);
                y = (Height - logoH) / 2;
            }
            else
            {
                y = (Height - logoH) / 2;
            }
            g.DrawImage(_logo2, x, y, logoW, logoH);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _logo2?.Dispose();
        base.Dispose(disposing);
    }
}