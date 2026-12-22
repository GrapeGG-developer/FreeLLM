using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace FreeLLM.WayUI;

/// <summary>
/// Loads UI images embedded into the executable so the release is a single
/// self-contained FreeLLM.exe with no loose asset files next to it.
/// Images are cached and shared between controls; do not dispose them.
/// </summary>
internal static class AssetLoader
{
    private static readonly Dictionary<string, Image?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Sync = new();

    public static Image? LoadImage(string fileName)
    {
        lock (Sync)
        {
            if (Cache.TryGetValue(fileName, out var cached))
                return cached;

            Image? result = null;
            try
            {
                var asm = typeof(AssetLoader).Assembly;
                using var stream = asm.GetManifestResourceStream("FreeLLM.Assets." + fileName);
                if (stream != null)
                {
                    using var ms = new MemoryStream();
                    stream.CopyTo(ms);
                    ms.Position = 0;
                    using var raw = Image.FromStream(ms);
                    result = new Bitmap(raw);
                }
            }
            catch { }

            if (result == null)
            {
                // Development fallback: file next to the executable.
                try
                {
                    var dir = Path.GetDirectoryName(Application.ExecutablePath) ?? ".";
                    var path = Path.Combine(dir, fileName);
                    if (File.Exists(path))
                    {
                        using var fs = File.OpenRead(path);
                        using var raw = Image.FromStream(fs);
                        result = new Bitmap(raw);
                    }
                }
                catch { }
            }

            Cache[fileName] = result;
            return result;
        }
    }

    public static Stream? OpenResource(string resourceName)
    {
        try
        {
            return typeof(AssetLoader).Assembly.GetManifestResourceStream(resourceName);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Fit an image inside bounds while preserving aspect ratio.</summary>
    public static Rectangle Fit(Image image, Rectangle bounds)
    {
        if (image.Width <= 0 || image.Height <= 0)
            return bounds;
        double scale = Math.Min((double)bounds.Width / image.Width, (double)bounds.Height / image.Height);
        int w = Math.Max(1, (int)Math.Round(image.Width * scale));
        int h = Math.Max(1, (int)Math.Round(image.Height * scale));
        return new Rectangle(
            bounds.X + (bounds.Width - w) / 2,
            bounds.Y + (bounds.Height - h) / 2,
            w, h);
    }
}
