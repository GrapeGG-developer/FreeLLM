using System.Drawing;

namespace FreeLLM.WayUI;

/// <summary>
/// WayUI design tokens — true Metro/Windows 8 style: near-black flat
/// surfaces, no rounded corners, GrapeScript accent terracotta.
/// </summary>
internal static class WayPalette
{
    // ── Metro flat surfaces (near-black, no gradients) ──
    public static readonly Color Surface        = Color.FromArgb(12, 12, 12);
    public static readonly Color SurfaceRaised   = Color.FromArgb(20, 20, 20);
    public static readonly Color Tile           = Color.FromArgb(28, 28, 28);
    public static readonly Color TileHover      = Color.FromArgb(40, 40, 40);
    public static readonly Color TilePress      = Color.FromArgb(52, 52, 52);

    // ── Metro text (large, thin, high contrast) ──
    public static readonly Color Text        = Color.FromArgb(240, 240, 240);
    public static readonly Color TextSecondary = Color.FromArgb(170, 170, 170);
    public static readonly Color TextMuted   = Color.FromArgb(110, 110, 110);

    // ── Metro lines (single flat divider) ──
    public static readonly Color Line      = Color.FromArgb(45, 45, 45);
    public static readonly Color LineStrong = Color.FromArgb(70, 70, 70);

    // ── Status ──
    public static readonly Color Ok    = Color.FromArgb(152, 195, 121);
    public static readonly Color Warn  = Color.FromArgb(229, 192, 123);
    public static readonly Color Error = Color.FromArgb(224, 108, 117);
    public static readonly Color Info  = Color.FromArgb(97, 175, 239);

    // ── GrapeScript accent (Metro terracotta) ──
    public static readonly Color Accent      = Color.FromArgb(217, 119, 87);
    public static readonly Color AccentSoft  = Color.FromArgb(145, 161, 255);

    // ── Terminal ──
    public static readonly Color TermBg = Color.FromArgb(10, 10, 10);
    public static readonly Color TermFg = Color.FromArgb(210, 216, 224);

    public static Color Blend(Color from, Color to, double t)
    {
        int r = (int)(from.R + (to.R - from.R) * t);
        int g = (int)(from.G + (to.G - from.G) * t);
        int b = (int)(from.B + (to.B - from.B) * t);
        return Color.FromArgb(r, g, b);
    }
}
