using System.Drawing;
using System.Drawing.Text;

namespace FreeLLM.WayUI;

/// <summary>
/// WayUI font roles — Metro/Windows 8 style: large thin text.
/// Prefer Segoe UI Thin; fall back to Light → Semilight → Regular.
/// Terminal uses Cascadia Mono / Consolas.
/// </summary>
internal static class WayFonts
{
    private static Font? _ui;
    private static Font? _uiThin;
    private static Font? _tile;
    private static Font? _term;
    private static Font? _termBold;
    private static bool _loaded;

    private static readonly string[] ThinFallbacks =
    {
        "Segoe UI Thin",
        "Segoe UI Light",
        "Segoe UI Semilight",
        "Segoe UI",
    };

    public static void Ensure()
    {
        if (_loaded) return;
        _loaded = true;

        _ui = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel);
        _uiThin = CreateSafeThin(16f);
        _tile = CreateSafeThin(15f);

        string face = FontInstalled("Cascadia Mono") ? "Cascadia Mono"
                 : FontInstalled("Cascadia Code") ? "Cascadia Code"
                 : "Consolas";
        _term = new Font(face, 12f, FontStyle.Regular, GraphicsUnit.Point);
        _termBold = new Font(face, 12f, FontStyle.Bold, GraphicsUnit.Point);
    }

    public static Font UI { get { Ensure(); return _ui!; } }
    public static Font UIThin { get { Ensure(); return _uiThin!; } }
    public static Font Tile { get { Ensure(); return _tile!; } }
    public static Font Terminal { get { Ensure(); return _term!; } }
    public static Font TerminalBold { get { Ensure(); return _termBold!; } }

    /// <summary>Safe thin font at a custom size.</summary>
    public static Font ThinFont(float size)
    {
        Ensure();
        return CreateSafeThin(size);
    }

    private static Font CreateSafeThin(float size)
    {
        foreach (var family in ThinFallbacks)
        {
            try { return new Font(family, size, FontStyle.Regular, GraphicsUnit.Pixel); }
            catch { }
        }
        return new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    private static bool FontInstalled(string name)
    {
        using var coll = new InstalledFontCollection();
        foreach (var f in coll.Families)
            if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
