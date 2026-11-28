using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace YTLite.Services;

/// <summary>
/// Provides the multi-resolution application icon from bundled .ico assets or associated EXE resource,
/// falling back to a GDI+ vector badge if unavailable.
/// </summary>
public static class IconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateAppIcon()
    {
        foreach (var fileName in new[] { "youdeck.ico", "ytlite.ico" })
        {
            var icoPath = Path.Combine(AppContext.BaseDirectory, "assets", fileName);
            if (File.Exists(icoPath))
            {
                try
                {
                    return new Icon(icoPath);
                }
                catch
                {
                    // Try next icon asset or fallback.
                }
            }
        }

        if (!string.IsNullOrEmpty(Environment.ProcessPath) && File.Exists(Environment.ProcessPath))
        {
            try
            {
                var associated = Icon.ExtractAssociatedIcon(Environment.ProcessPath);
                if (associated is not null)
                {
                    return associated;
                }
            }
            catch
            {
                // Fall through to GDI+ fallback.
            }
        }

        using var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bgBrush = new SolidBrush(Color.FromArgb(220, 32, 32));
            using var path = CreateRoundedRect(new Rectangle(2, 5, 28, 22), 6);
            g.FillPath(bgBrush, path);

            var playTriangle = new[]
            {
                new Point(13, 11),
                new Point(13, 21),
                new Point(22, 16)
            };
            using var whiteBrush = new SolidBrush(Color.White);
            g.FillPolygon(whiteBrush, playTriangle);
        }

        var hIcon = bitmap.GetHicon();
        try
        {
            using var rawIcon = Icon.FromHandle(hIcon);
            return (Icon)rawIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
