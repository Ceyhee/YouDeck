using System.Drawing.Drawing2D;

namespace YouDeck.UI;

public enum VectorIcon
{
    Back,
    Forward,
    Reload,
    Home,
    Subscriptions,
    History,
    WatchLater,
    VideoFilters,
    Shield,
    PlayerTools,
    Bookmark,
    SleepTimer,
    RamTrim,
    Settings,
    MiniPlayer,
    Search,
    Camera,
    Zen,
    WinMin,
    WinMax,
    WinRestore,
    WinClose,
    Plus,
    Trash,
    Reset,
    Compare,
    BrandPlay,
    MusicNote,
    Explore,
    Library,
    LikedSongs,
    Palette,
    Equalizer,
    Lyrics,
    Play,
    Pause,
    PrevTrack,
    NextTrack,
    ThumbsUp,
    ThumbsDown,
    Shuffle,
    Repeat,
    FolderOpen,
    ExternalOpen,
    CheckCircle,
    Info
}

/// <summary>
/// Crisp GDI+ stroke-based vector icon renderer drawn in normalized 16x16 coordinate space.
/// </summary>
public static class VectorIcons
{
    public static void Draw(Graphics g, VectorIcon icon, RectangleF bounds, Color color, float strokeWidth = 1.5f)
    {
        var prevMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var state = g.Save();
        g.TranslateTransform(bounds.X, bounds.Y);
        g.ScaleTransform(bounds.Width / 16f, bounds.Height / 16f);

        using var pen = new Pen(color, strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new SolidBrush(color);

        try
        {
            switch (icon)
            {
                case VectorIcon.Back:
                    g.DrawLine(pen, 13f, 8f, 3.5f, 8f);
                    g.DrawLines(pen, [new PointF(7.5f, 4f), new PointF(3.5f, 8f), new PointF(7.5f, 12f)]);
                    break;

                case VectorIcon.Forward:
                    g.DrawLine(pen, 3f, 8f, 12.5f, 8f);
                    g.DrawLines(pen, [new PointF(8.5f, 4f), new PointF(12.5f, 8f), new PointF(8.5f, 12f)]);
                    break;

                case VectorIcon.Reload:
                    g.DrawArc(pen, 2.5f, 2.5f, 11f, 11f, -35f, 290f);
                    g.DrawLines(pen, [new PointF(10.5f, 2.5f), new PointF(13.5f, 4.5f), new PointF(10.8f, 6.6f)]);
                    break;

                case VectorIcon.Home:
                    g.DrawLines(pen, [new PointF(2.5f, 7.5f), new PointF(8f, 2.5f), new PointF(13.5f, 7.5f)]);
                    g.DrawLines(pen, [new PointF(4f, 6.5f), new PointF(4f, 13.5f), new PointF(12f, 13.5f), new PointF(12f, 6.5f)]);
                    break;

                case VectorIcon.Subscriptions:
                    g.DrawLine(pen, 4.5f, 2.5f, 11.5f, 2.5f);
                    g.DrawLine(pen, 3f, 5f, 13f, 5f);
                    using (var path = Theme.CreateRoundedPath(new RectangleF(2.2f, 7f, 11.6f, 6.8f), 1.4f))
                    {
                        g.DrawPath(pen, path);
                    }
                    g.FillPolygon(brush, [new PointF(6.8f, 8.8f), new PointF(6.8f, 12f), new PointF(9.8f, 10.4f)]);
                    break;

                case VectorIcon.History:
                    g.DrawArc(pen, 2.5f, 2.5f, 11f, 11f, 200f, 300f);
                    g.DrawLines(pen, [new PointF(2.2f, 3.2f), new PointF(2.5f, 6.3f), new PointF(5.5f, 5.5f)]);
                    g.DrawLines(pen, [new PointF(8f, 5f), new PointF(8f, 8.3f), new PointF(10.5f, 9.8f)]);
                    break;

                case VectorIcon.WatchLater:
                    g.DrawEllipse(pen, 2.5f, 2.5f, 11f, 11f);
                    g.DrawLines(pen, [new PointF(8f, 5f), new PointF(8f, 8.3f), new PointF(10.6f, 9.8f)]);
                    break;

                case VectorIcon.VideoFilters:
                    // Three precision horizontal equalizer sliders.
                    g.DrawLine(pen, 2.5f, 4f, 13.5f, 4f);
                    g.DrawLine(pen, 2.5f, 8f, 13.5f, 8f);
                    g.DrawLine(pen, 2.5f, 12f, 13.5f, 12f);
                    g.FillEllipse(brush, 4.2f, 2.3f, 3.4f, 3.4f);
                    g.FillEllipse(brush, 9.2f, 6.3f, 3.4f, 3.4f);
                    g.FillEllipse(brush, 5.5f, 10.3f, 3.4f, 3.4f);
                    break;

                case VectorIcon.Shield:
                    using (var shield = new GraphicsPath())
                    {
                        shield.AddLines([
                            new PointF(8f, 2.2f),
                            new PointF(13f, 4.2f),
                            new PointF(12.6f, 8.8f),
                            new PointF(8f, 13.8f),
                            new PointF(3.4f, 8.8f),
                            new PointF(3f, 4.2f)
                        ]);
                        shield.CloseFigure();
                        g.DrawPath(pen, shield);
                    }
                    g.DrawLines(pen, [new PointF(5.7f, 8.1f), new PointF(7.3f, 9.8f), new PointF(10.5f, 6.3f)]);
                    break;

                case VectorIcon.PlayerTools:
                    g.DrawLine(pen, 4f, 13.5f, 4f, 2.5f);
                    g.DrawLine(pen, 8f, 13.5f, 8f, 2.5f);
                    g.DrawLine(pen, 12f, 13.5f, 12f, 2.5f);
                    g.FillEllipse(brush, 2.5f, 4.2f, 3f, 3f);
                    g.FillEllipse(brush, 6.5f, 8.8f, 3f, 3f);
                    g.FillEllipse(brush, 10.5f, 5.5f, 3f, 3f);
                    break;

                case VectorIcon.Bookmark:
                    using (var bm = new GraphicsPath())
                    {
                        bm.AddLines([
                            new PointF(4.2f, 2.4f),
                            new PointF(11.8f, 2.4f),
                            new PointF(11.8f, 13.6f),
                            new PointF(8f, 10.6f),
                            new PointF(4.2f, 13.6f)
                        ]);
                        bm.CloseFigure();
                        g.DrawPath(pen, bm);
                    }
                    break;

                case VectorIcon.SleepTimer:
                    g.DrawArc(pen, 3f, 2.6f, 10.5f, 10.8f, 38f, 255f);
                    g.DrawArc(pen, 6f, 2.8f, 7.2f, 8f, 115f, 155f);
                    break;

                case VectorIcon.RamTrim:
                    using (var chip = Theme.CreateRoundedPath(new RectangleF(4f, 4f, 8f, 8f), 1.3f))
                    {
                        g.DrawPath(pen, chip);
                    }
                    g.DrawLine(pen, 6f, 2.2f, 6f, 4f);
                    g.DrawLine(pen, 10f, 2.2f, 10f, 4f);
                    g.DrawLine(pen, 6f, 12f, 6f, 13.8f);
                    g.DrawLine(pen, 10f, 12f, 10f, 13.8f);
                    g.DrawLine(pen, 2.2f, 6f, 4f, 6f);
                    g.DrawLine(pen, 2.2f, 10f, 4f, 10f);
                    g.DrawLine(pen, 12f, 6f, 13.8f, 6f);
                    g.DrawLine(pen, 12f, 10f, 13.8f, 10f);
                    break;

                case VectorIcon.Settings:
                    g.DrawEllipse(pen, 5.6f, 5.6f, 4.8f, 4.8f);
                    for (var i = 0; i < 8; i++)
                    {
                        var rad = i * Math.PI / 4.0;
                        var x1 = (float)(8 + 4.0 * Math.Cos(rad));
                        var y1 = (float)(8 + 4.0 * Math.Sin(rad));
                        var x2 = (float)(8 + 5.7 * Math.Cos(rad));
                        var y2 = (float)(8 + 5.7 * Math.Sin(rad));
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                    break;

                case VectorIcon.MiniPlayer:
                    using (var outer = Theme.CreateRoundedPath(new RectangleF(2.2f, 3f, 11.6f, 10f), 1.4f))
                    {
                        g.DrawPath(pen, outer);
                    }
                    using (var pip = Theme.CreateRoundedPath(new RectangleF(7.4f, 7.6f, 4.8f, 3.8f), 0.7f))
                    {
                        g.FillPath(brush, pip);
                    }
                    break;

                case VectorIcon.Search:
                    g.DrawEllipse(pen, 2.8f, 2.8f, 8f, 8f);
                    g.DrawLine(pen, 9.7f, 9.7f, 13.3f, 13.3f);
                    break;

                case VectorIcon.Camera:
                    using (var cam = Theme.CreateRoundedPath(new RectangleF(2.2f, 4.4f, 11.6f, 8.6f), 1.4f))
                    {
                        g.DrawPath(pen, cam);
                    }
                    g.DrawLines(pen, [new PointF(5.5f, 4.4f), new PointF(6.4f, 2.8f), new PointF(9.6f, 2.8f), new PointF(10.5f, 4.4f)]);
                    g.DrawEllipse(pen, 6f, 6.7f, 4f, 4f);
                    break;

                case VectorIcon.Zen:
                    g.DrawLines(pen, [new PointF(2.5f, 5.5f), new PointF(2.5f, 2.5f), new PointF(5.5f, 2.5f)]);
                    g.DrawLines(pen, [new PointF(10.5f, 2.5f), new PointF(13.5f, 2.5f), new PointF(13.5f, 5.5f)]);
                    g.DrawLines(pen, [new PointF(2.5f, 10.5f), new PointF(2.5f, 13.5f), new PointF(5.5f, 13.5f)]);
                    g.DrawLines(pen, [new PointF(10.5f, 13.5f), new PointF(13.5f, 13.5f), new PointF(13.5f, 10.5f)]);
                    break;

                case VectorIcon.WinMin:
                    g.DrawLine(pen, 3.5f, 8f, 12.5f, 8f);
                    break;

                case VectorIcon.WinMax:
                    g.DrawRectangle(pen, 3.5f, 3.5f, 9f, 9f);
                    break;

                case VectorIcon.WinRestore:
                    g.DrawRectangle(pen, 3f, 5f, 7.5f, 7.5f);
                    g.DrawLines(pen, [new PointF(5.5f, 5f), new PointF(5.5f, 3.2f), new PointF(12.8f, 3.2f), new PointF(12.8f, 10.5f), new PointF(10.5f, 10.5f)]);
                    break;

                case VectorIcon.WinClose:
                    g.DrawLine(pen, 3.8f, 3.8f, 12.2f, 12.2f);
                    g.DrawLine(pen, 12.2f, 3.8f, 3.8f, 12.2f);
                    break;

                case VectorIcon.Plus:
                    g.DrawLine(pen, 8f, 3f, 8f, 13f);
                    g.DrawLine(pen, 3f, 8f, 13f, 8f);
                    break;

                case VectorIcon.Trash:
                    g.DrawLine(pen, 3.2f, 4.5f, 12.8f, 4.5f);
                    g.DrawLine(pen, 6f, 2.5f, 10f, 2.5f);
                    g.DrawLines(pen, [new PointF(4.4f, 4.5f), new PointF(5f, 13.3f), new PointF(11f, 13.3f), new PointF(11.6f, 4.5f)]);
                    break;

                case VectorIcon.Reset:
                    g.DrawArc(pen, 2.8f, 2.8f, 10.4f, 10.4f, 215f, 290f);
                    g.DrawLines(pen, [new PointF(5.4f, 2.6f), new PointF(2.6f, 4.2f), new PointF(4.8f, 6.4f)]);
                    break;

                case VectorIcon.Compare:
                    g.DrawLine(pen, 8f, 2.4f, 8f, 13.6f);
                    g.DrawRectangle(pen, 2.6f, 4.2f, 10.8f, 7.6f);
                    break;

                case VectorIcon.BrandPlay:
                    using (var badge = Theme.CreateRoundedPath(new RectangleF(1.2f, 3f, 13.6f, 10f), 2.8f))
                    {
                        using var red = new SolidBrush(Theme.AccentRed);
                        g.FillPath(red, badge);
                    }
                    using (var white = new SolidBrush(Color.White))
                    {
                        g.FillPolygon(white, [new PointF(6.4f, 5.5f), new PointF(6.4f, 10.5f), new PointF(10.4f, 8f)]);
                    }
                    break;

                case VectorIcon.MusicNote:
                    g.DrawLines(pen, [new PointF(6f, 11.5f), new PointF(6f, 3.6f), new PointF(12.5f, 2.4f), new PointF(12.5f, 10.2f)]);
                    g.DrawEllipse(pen, 2.8f, 10.2f, 3.4f, 3f);
                    g.DrawEllipse(pen, 9.3f, 9f, 3.4f, 3f);
                    break;

                case VectorIcon.Explore:
                    g.DrawEllipse(pen, 2.2f, 2.2f, 11.6f, 11.6f);
                    g.FillPolygon(brush, [new PointF(6.2f, 6.2f), new PointF(11f, 5f), new PointF(9.8f, 9.8f), new PointF(5f, 11f)]);
                    break;

                case VectorIcon.Library:
                    g.DrawLine(pen, 4f, 2.5f, 12f, 2.5f);
                    g.DrawLine(pen, 3f, 5f, 13f, 5f);
                    using (var libBox = Theme.CreateRoundedPath(new RectangleF(2.4f, 7f, 11.2f, 6.6f), 1.4f))
                    {
                        g.DrawPath(pen, libBox);
                    }
                    g.DrawLine(pen, 6f, 9.2f, 10f, 9.2f);
                    g.DrawLine(pen, 6f, 11.4f, 9f, 11.4f);
                    break;

                case VectorIcon.LikedSongs:
                    using (var heart = new GraphicsPath())
                    {
                        heart.AddBezier(8f, 13.4f, 3f, 10.2f, 2f, 6.8f, 4f, 4.4f);
                        heart.AddBezier(4f, 4.4f, 5.6f, 2.7f, 7.6f, 3.4f, 8f, 5f);
                        heart.AddBezier(8f, 5f, 8.4f, 3.4f, 10.4f, 2.7f, 12f, 4.4f);
                        heart.AddBezier(12f, 4.4f, 14f, 6.8f, 13f, 10.2f, 8f, 13.4f);
                        g.DrawPath(pen, heart);
                    }
                    break;

                case VectorIcon.Palette:
                    g.DrawArc(pen, 2.3f, 2.3f, 11.4f, 11.4f, 110f, 300f);
                    g.FillEllipse(brush, 5f, 5f, 1.8f, 1.8f);
                    g.FillEllipse(brush, 8.8f, 4.5f, 1.8f, 1.8f);
                    g.FillEllipse(brush, 10.4f, 7.6f, 1.8f, 1.8f);
                    g.FillEllipse(brush, 5.5f, 9.3f, 2f, 2f);
                    break;

                case VectorIcon.Equalizer:
                    g.DrawLine(pen, 3.5f, 12.8f, 3.5f, 5.8f);
                    g.DrawLine(pen, 6.5f, 12.8f, 6.5f, 3.2f);
                    g.DrawLine(pen, 9.5f, 12.8f, 9.5f, 7.5f);
                    g.DrawLine(pen, 12.5f, 12.8f, 12.5f, 4.2f);
                    break;

                case VectorIcon.Lyrics:
                    g.DrawLine(pen, 2.8f, 4.2f, 13.2f, 4.2f);
                    g.DrawLine(pen, 2.8f, 8f, 10.8f, 8f);
                    g.DrawLine(pen, 2.8f, 11.8f, 8.2f, 11.8f);
                    g.FillEllipse(brush, 10.8f, 10.3f, 2.8f, 2.8f);
                    break;

                case VectorIcon.Play:
                    g.FillPolygon(brush, [new PointF(5f, 3.2f), new PointF(5f, 12.8f), new PointF(12.6f, 8f)]);
                    break;

                case VectorIcon.Pause:
                    g.FillRectangle(brush, 4.2f, 3.4f, 2.6f, 9.2f);
                    g.FillRectangle(brush, 9.2f, 3.4f, 2.6f, 9.2f);
                    break;

                case VectorIcon.PrevTrack:
                    g.FillRectangle(brush, 3f, 3.6f, 1.8f, 8.8f);
                    g.FillPolygon(brush, [new PointF(12.6f, 3.6f), new PointF(12.6f, 12.4f), new PointF(5.4f, 8f)]);
                    break;

                case VectorIcon.NextTrack:
                    g.FillPolygon(brush, [new PointF(3.4f, 3.6f), new PointF(3.4f, 12.4f), new PointF(10.6f, 8f)]);
                    g.FillRectangle(brush, 11.2f, 3.6f, 1.8f, 8.8f);
                    break;

                case VectorIcon.ThumbsUp:
                    g.DrawRectangle(pen, 2.6f, 7.4f, 2.6f, 5.8f);
                    g.DrawLines(pen, [new PointF(5.4f, 7.4f), new PointF(7.6f, 3f), new PointF(9.2f, 3.3f), new PointF(8.6f, 6.4f), new PointF(12.8f, 6.4f), new PointF(12f, 13.2f), new PointF(5.4f, 13.2f)]);
                    break;

                case VectorIcon.ThumbsDown:
                    g.DrawRectangle(pen, 2.6f, 2.8f, 2.6f, 5.8f);
                    g.DrawLines(pen, [new PointF(5.4f, 8.6f), new PointF(7.6f, 13f), new PointF(9.2f, 12.7f), new PointF(8.6f, 9.6f), new PointF(12.8f, 9.6f), new PointF(12f, 2.8f), new PointF(5.4f, 2.8f)]);
                    break;

                case VectorIcon.Shuffle:
                    g.DrawLines(pen, [new PointF(2.5f, 4.5f), new PointF(6f, 4.5f), new PointF(10f, 11.5f), new PointF(13.2f, 11.5f)]);
                    g.DrawLines(pen, [new PointF(2.5f, 11.5f), new PointF(6f, 11.5f), new PointF(10f, 4.5f), new PointF(13.2f, 4.5f)]);
                    g.DrawLines(pen, [new PointF(11.4f, 2.8f), new PointF(13.5f, 4.5f), new PointF(11.4f, 6.2f)]);
                    g.DrawLines(pen, [new PointF(11.4f, 9.8f), new PointF(13.5f, 11.5f), new PointF(11.4f, 13.2f)]);
                    break;

                case VectorIcon.Repeat:
                    g.DrawLines(pen, [new PointF(3f, 7.5f), new PointF(3f, 4.5f), new PointF(12.5f, 4.5f)]);
                    g.DrawLines(pen, [new PointF(10.5f, 2.7f), new PointF(12.8f, 4.5f), new PointF(10.5f, 6.3f)]);
                    g.DrawLines(pen, [new PointF(13f, 8.5f), new PointF(13f, 11.5f), new PointF(3.5f, 11.5f)]);
                    g.DrawLines(pen, [new PointF(5.5f, 9.7f), new PointF(3.2f, 11.5f), new PointF(5.5f, 13.3f)]);
                    break;

                case VectorIcon.FolderOpen:
                    g.DrawLines(pen, [new PointF(2.2f, 4.2f), new PointF(2.2f, 12.6f), new PointF(13.6f, 12.6f), new PointF(13.6f, 5.8f), new PointF(7.8f, 5.8f), new PointF(6.4f, 4.2f), new PointF(2.2f, 4.2f)]);
                    break;

                case VectorIcon.ExternalOpen:
                    g.DrawLines(pen, [new PointF(9.5f, 2.8f), new PointF(13.2f, 2.8f), new PointF(13.2f, 6.5f)]);
                    g.DrawLine(pen, 7.5f, 8.5f, 13.2f, 2.8f);
                    g.DrawLines(pen, [new PointF(7f, 3.8f), new PointF(3f, 3.8f), new PointF(3f, 13f), new PointF(12.2f, 13f), new PointF(12.2f, 9f)]);
                    break;

                case VectorIcon.CheckCircle:
                    g.DrawEllipse(pen, 2.4f, 2.4f, 11.2f, 11.2f);
                    g.DrawLines(pen, [new PointF(5.2f, 8.2f), new PointF(7.2f, 10.2f), new PointF(11f, 5.8f)]);
                    break;

                case VectorIcon.Info:
                    g.DrawEllipse(pen, 2.4f, 2.4f, 11.2f, 11.2f);
                    g.FillEllipse(brush, 7.1f, 4.5f, 1.8f, 1.8f);
                    g.DrawLine(pen, 8f, 7.6f, 8f, 11.6f);
                    break;
            }
        }
        finally
        {
            g.Restore(state);
            g.SmoothingMode = prevMode;
        }
    }
}
