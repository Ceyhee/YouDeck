using YouDeck.Core.Bookmarks;
using YouDeck.Services;

namespace YouDeck.UI.Controls;

/// <summary>
/// Persistent obsidian bottom transport bar shown when browsing YouTube Music mode.
/// Provides 1-click Play/Pause, Next/Prev, Like/Dislike, Shuffle/Repeat, track info, Lyrics & EQ shortcuts.
/// </summary>
public sealed class NowPlayingBar : Panel
{
    private readonly Panel _artBadge;
    private readonly Label _titleLabel;
    private readonly Label _artistLabel;
    private readonly Label _timeLabel;
    private readonly VectorIconButton _btnPrev;
    private readonly VectorIconButton _btnPlayPause;
    private readonly VectorIconButton _btnNext;
    private readonly VectorIconButton _btnLike;
    private readonly VectorIconButton _btnDislike;
    private readonly VectorIconButton _btnShuffle;
    private readonly VectorIconButton _btnRepeat;
    private readonly VectorIconButton _btnLyrics;
    private readonly VectorIconButton _btnEq;

    public NowPlayingBar(
        Action onPrev,
        Action onPlayPause,
        Action onNext,
        Action onLike,
        Action onDislike,
        Action onShuffle,
        Action onRepeat,
        Action onOpenLyrics,
        Action onOpenEq)
    {
        Dock = DockStyle.Bottom;
        Height = LogicalToDeviceUnits(50);
        BackColor = Theme.ChromeBg;
        Tag = ThemeBinder.RoleChrome;
        Visible = false;
        Padding = new Padding(
            LogicalToDeviceUnits(10),
            LogicalToDeviceUnits(6),
            LogicalToDeviceUnits(10),
            LogicalToDeviceUnits(6));

        _artBadge = new Panel
        {
            Dock = DockStyle.Left,
            Width = LogicalToDeviceUnits(38),
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        _artBadge.Paint += (_, e) =>
        {
            var iconPx = LogicalToDeviceUnits(18);
            var boxRect = new RectangleF(
                LogicalToDeviceUnits(2),
                (_artBadge.Height - LogicalToDeviceUnits(30)) / 2f,
                LogicalToDeviceUnits(30),
                LogicalToDeviceUnits(30));
            using (var bgPath = Theme.CreateRoundedPath(boxRect, LogicalToDeviceUnits(6)))
            using (var bgBrush = new SolidBrush(Theme.SurfaceBg))
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillPath(bgBrush, bgPath);
            }
            VectorIcons.Draw(
                e.Graphics,
                VectorIcon.MusicNote,
                new RectangleF(
                    boxRect.X + (boxRect.Width - iconPx) / 2f,
                    boxRect.Y + (boxRect.Height - iconPx) / 2f,
                    iconPx,
                    iconPx),
                Theme.AccentRed);
        };

        var infoPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(LogicalToDeviceUnits(6), 0, LogicalToDeviceUnits(8), 0)
        };

        _titleLabel = ThemeBinder.BindFont(new Label
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(20),
            Text = "Siap memutar YouTube Music",
            TextAlign = ContentAlignment.BottomLeft,
            ForeColor = Theme.TextPrimary,
            Tag = ThemeBinder.RoleTextPrimary,
            AutoEllipsis = true
        }, 8.75f, FontStyle.Bold);

        _artistLabel = ThemeBinder.BindFont(new Label
        {
            Dock = DockStyle.Fill,
            Text = "Pilih lagu atau playlist di YouTube Music",
            TextAlign = ContentAlignment.TopLeft,
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleTextSecondary,
            AutoEllipsis = true
        }, 7.75f);

        infoPanel.Controls.Add(_artistLabel);
        infoPanel.Controls.Add(_titleLabel);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0, LogicalToDeviceUnits(4), 0, 0)
        };

        _btnPrev = MakeTransportBtn(VectorIcon.PrevTrack, 28, false, onPrev);
        _btnPlayPause = MakeTransportBtn(VectorIcon.Play, 32, true, onPlayPause);
        _btnNext = MakeTransportBtn(VectorIcon.NextTrack, 28, false, onNext);

        var sep1 = new Panel
        {
            Size = new Size(1, LogicalToDeviceUnits(20)),
            BackColor = Theme.BorderHairline,
            Tag = ThemeBinder.RoleDivider,
            Margin = new Padding(LogicalToDeviceUnits(5), LogicalToDeviceUnits(4), LogicalToDeviceUnits(5), 0)
        };

        _btnLike = MakeTransportBtn(VectorIcon.ThumbsUp, 28, false, onLike);
        _btnDislike = MakeTransportBtn(VectorIcon.ThumbsDown, 28, false, onDislike);
        _btnShuffle = MakeTransportBtn(VectorIcon.Shuffle, 28, false, onShuffle);
        _btnRepeat = MakeTransportBtn(VectorIcon.Repeat, 28, false, onRepeat);

        _timeLabel = ThemeBinder.BindFont(new Label
        {
            Text = "00:00 / 00:00",
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(96, 28)),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleTextSecondary,
            Margin = new Padding(LogicalToDeviceUnits(4), 0, LogicalToDeviceUnits(4), 0)
        }, 7.75f, FontStyle.Regular, isMono: true);

        _btnLyrics = ThemeBinder.BindFont(new VectorIconButton
        {
            Text = "Lirik",
            IconKind = VectorIcon.Lyrics,
            Size = LogicalToDeviceUnits(new Size(62, 28)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(4), 0)
        }, 8f);
        _btnLyrics.Click += (_, _) => onOpenLyrics();

        _btnEq = ThemeBinder.BindFont(new VectorIconButton
        {
            Text = "EQ",
            IconKind = VectorIcon.Equalizer,
            Size = LogicalToDeviceUnits(new Size(54, 28)),
            IconSizeLogical = 13,
            CornerRadiusLogical = 6,
            Margin = new Padding(0)
        }, 8f);
        _btnEq.Click += (_, _) => onOpenEq();

        rightFlow.Controls.AddRange([
            _btnPrev,
            _btnPlayPause,
            _btnNext,
            sep1,
            _btnLike,
            _btnDislike,
            _btnShuffle,
            _btnRepeat,
            _timeLabel,
            _btnLyrics,
            _btnEq
        ]);

        Controls.Add(infoPanel);
        Controls.Add(rightFlow);
        Controls.Add(_artBadge);
    }

    public void UpdateState(MusicStateSnapshot snap)
    {
        if (IsDisposed || !snap.IsMusicHost)
        {
            return;
        }

        var nextTitle = string.IsNullOrWhiteSpace(snap.Title) ? "YouTube Music" : snap.Title;
        if (!string.Equals(_titleLabel.Text, nextTitle, StringComparison.Ordinal))
        {
            _titleLabel.Text = nextTitle;
        }

        var nextArtist = string.IsNullOrWhiteSpace(snap.Artist) ? "Siap diputar" : snap.Artist;
        if (!string.Equals(_artistLabel.Text, nextArtist, StringComparison.Ordinal))
        {
            _artistLabel.Text = nextArtist;
        }

        _btnPlayPause.IconKind = snap.Paused ? VectorIcon.Play : VectorIcon.Pause;
        _btnPlayPause.StatusDotColor = !snap.Paused ? Theme.AccentGreen : null;
        _btnLike.IsActive = snap.Liked;
        _btnDislike.IsActive = snap.Disliked;
        _btnShuffle.IsActive = snap.Shuffled;
        _btnRepeat.IsActive = !string.Equals(snap.RepeatMode, "OFF", StringComparison.OrdinalIgnoreCase);
        _btnRepeat.StatusDotColor = snap.RepeatMode switch
        {
            "ONE" => Theme.AccentAmber,
            "ALL" => Theme.AccentGreen,
            _ => null
        };

        var formattedTime = snap.Duration > 0
            ? $"{BookmarkStore.FormatTimestamp(snap.CurrentTime)} / {BookmarkStore.FormatTimestamp(snap.Duration)}"
            : "00:00 / 00:00";
        if (!string.Equals(_timeLabel.Text, formattedTime, StringComparison.Ordinal))
        {
            _timeLabel.Text = formattedTime;
        }
    }

    public void SetEqIndicator(bool eqActive)
    {
        _btnEq.IsActive = eqActive;
        _btnEq.StatusDotColor = eqActive ? Theme.AccentGreen : null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.BorderHairline, 1f);
        e.Graphics.DrawLine(pen, 0, 0, Width, 0);
    }

    private VectorIconButton MakeTransportBtn(VectorIcon icon, int widthLogical, bool bordered, Action onClick)
    {
        var btn = new VectorIconButton
        {
            IconKind = icon,
            Size = LogicalToDeviceUnits(new Size(widthLogical, 28)),
            IconSizeLogical = 14,
            CornerRadiusLogical = 6,
            ShowBorder = bordered,
            IsActive = bordered,
            Margin = new Padding(LogicalToDeviceUnits(1), 0, LogicalToDeviceUnits(1), 0)
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }
}
