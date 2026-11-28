using System.Diagnostics;
using YTLite.Services;
using YTLite.UI.Controls;

namespace YTLite.UI;

/// <summary>
/// Non-focus-stealing floating toast popup anchored above WebView2 for screenshot previews
/// (with quick open/folder actions) and transient action notices across normal, Zen, and Fullscreen modes.
/// </summary>
public sealed class ToastNotificationForm : Form
{
    private readonly PictureBox _previewBox;
    private readonly Panel _accentBar;
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;
    private readonly FlowLayoutPanel _actionsFlow;
    private readonly VectorIconButton _btnOpenFile;
    private readonly VectorIconButton _btnOpenFolder;
    private readonly VectorIconButton _btnClose;
    private readonly System.Windows.Forms.Timer _hideTimer;

    private string? _lastFilePath;
    private Image? _currentPreview;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;
    private int _bottomOffsetLogical = 18;

    public ToastNotificationForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Theme.ChromeBg;
        ForeColor = Theme.TextPrimary;
        Opacity = 0.96;
        Size = LogicalToDeviceUnits(new Size(376, 98));
        Padding = new Padding(1);

        _accentBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = LogicalToDeviceUnits(4),
            BackColor = Theme.AccentGreen
        };

        _previewBox = new PictureBox
        {
            Size = LogicalToDeviceUnits(new Size(106, 66)),
            Location = new Point(LogicalToDeviceUnits(14), LogicalToDeviceUnits(16)),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.CanvasBg
        };
        _previewBox.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, _previewBox.Width - 1, _previewBox.Height - 1);
        };

        _titleLabel = new Label
        {
            AutoSize = false,
            ForeColor = Theme.TextPrimary,
            Font = Theme.UiFont(9f, FontStyle.Bold),
            AutoEllipsis = true
        };

        _subtitleLabel = new Label
        {
            AutoSize = false,
            ForeColor = Theme.TextSecondary,
            Font = Theme.MonoFont(7.75f),
            AutoEllipsis = true
        };

        _btnClose = new VectorIconButton
        {
            IconKind = VectorIcon.WinClose,
            Size = LogicalToDeviceUnits(new Size(24, 24)),
            IconSizeLogical = 10,
            ShowBorder = false,
            IsDangerHover = true
        };
        _btnClose.Click += (_, _) => Dismiss();

        _actionsFlow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0),
            Size = LogicalToDeviceUnits(new Size(236, 28))
        };

        _btnOpenFile = new VectorIconButton
        {
            Text = "Buka Gambar",
            IconKind = VectorIcon.ExternalOpen,
            Size = LogicalToDeviceUnits(new Size(112, 26)),
            IconSizeLogical = 12,
            CornerRadiusLogical = 5,
            Margin = new Padding(0, 0, LogicalToDeviceUnits(6), 0)
        };
        _btnOpenFile.Click += (_, _) => OpenCapturedImage();

        _btnOpenFolder = new VectorIconButton
        {
            Text = "Buka Folder",
            IconKind = VectorIcon.FolderOpen,
            Size = LogicalToDeviceUnits(new Size(108, 26)),
            IconSizeLogical = 12,
            CornerRadiusLogical = 5,
            Margin = new Padding(0)
        };
        _btnOpenFolder.Click += (_, _) => RevealInFolder();

        _actionsFlow.Controls.AddRange([_btnOpenFile, _btnOpenFolder]);

        Controls.Add(_btnClose);
        Controls.Add(_actionsFlow);
        Controls.Add(_subtitleLabel);
        Controls.Add(_titleLabel);
        Controls.Add(_previewBox);
        Controls.Add(_accentBar);

        HandleCreated += (_, _) => NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderSubtle);

        _hideTimer = new System.Windows.Forms.Timer { Interval = 120 };
        _hideTimer.Tick += OnHideTick;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeWindowHelper.WsExNoActivate | NativeWindowHelper.WsExToolWindow;
            return cp;
        }
    }

    public void ShowScreenshotSaved(
        Form owner,
        byte[] pngBytes,
        string filePath,
        bool copiedToClipboard,
        int bottomOffsetLogical = 18)
    {
        if (IsDisposed || owner.IsDisposed || !owner.Visible)
        {
            return;
        }

        _bottomOffsetLogical = bottomOffsetLogical;
        _lastFilePath = filePath;

        ReplacePreviewImage(pngBytes);
        RefreshThemeColors(Theme.AccentGreen);

        Size = LogicalToDeviceUnits(new Size(376, 98));
        _previewBox.Visible = true;
        _previewBox.Location = new Point(LogicalToDeviceUnits(14), LogicalToDeviceUnits(16));

        var textLeft = LogicalToDeviceUnits(130);
        var textWidth = Width - textLeft - LogicalToDeviceUnits(34);
        _titleLabel.Text = "Screenshot Tersimpan";
        _titleLabel.Location = new Point(textLeft, LogicalToDeviceUnits(11));
        _titleLabel.Size = new Size(textWidth, LogicalToDeviceUnits(20));

        var fileName = Path.GetFileName(filePath);
        _subtitleLabel.Text = copiedToClipboard
            ? $"{fileName} • Disalin ke Clipboard"
            : fileName;
        _subtitleLabel.Location = new Point(textLeft, LogicalToDeviceUnits(32));
        _subtitleLabel.Size = new Size(Width - textLeft - LogicalToDeviceUnits(14), LogicalToDeviceUnits(18));

        _actionsFlow.Visible = true;
        _actionsFlow.Location = new Point(textLeft, LogicalToDeviceUnits(56));
        _btnClose.Location = new Point(Width - LogicalToDeviceUnits(30), LogicalToDeviceUnits(8));

        PositionOnOwner(owner);
        _expiresAt = DateTimeOffset.UtcNow.AddSeconds(5);
        _hideTimer.Start();
        if (!Visible)
        {
            Show(owner);
        }
    }

    public void ShowNotice(
        Form owner,
        string title,
        string subtitle,
        Color accentColor,
        int bottomOffsetLogical = 18,
        int durationMs = 3000)
    {
        if (IsDisposed || owner.IsDisposed || !owner.Visible)
        {
            return;
        }

        _bottomOffsetLogical = bottomOffsetLogical;
        _lastFilePath = null;
        ClearPreviewImage();
        RefreshThemeColors(accentColor);

        Size = LogicalToDeviceUnits(new Size(320, 62));
        _previewBox.Visible = false;
        _actionsFlow.Visible = false;

        var textLeft = LogicalToDeviceUnits(16);
        var textWidth = Width - textLeft - LogicalToDeviceUnits(34);
        _titleLabel.Text = title;
        _titleLabel.Location = new Point(textLeft, LogicalToDeviceUnits(10));
        _titleLabel.Size = new Size(textWidth, LogicalToDeviceUnits(20));

        _subtitleLabel.Text = subtitle;
        _subtitleLabel.Location = new Point(textLeft, LogicalToDeviceUnits(32));
        _subtitleLabel.Size = new Size(Width - textLeft - LogicalToDeviceUnits(14), LogicalToDeviceUnits(18));

        _btnClose.Location = new Point(Width - LogicalToDeviceUnits(30), LogicalToDeviceUnits(8));

        PositionOnOwner(owner);
        _expiresAt = DateTimeOffset.UtcNow.AddMilliseconds(Math.Max(1200, durationMs));
        _hideTimer.Start();
        if (!Visible)
        {
            Show(owner);
        }
    }

    public void Dismiss()
    {
        _hideTimer.Stop();
        if (!IsDisposed && Visible)
        {
            Hide();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width > 1 && Height > 1)
        {
            using var pen = new Pen(Theme.BorderSubtle, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hideTimer.Stop();
            _hideTimer.Dispose();
            ClearPreviewImage();
        }
        base.Dispose(disposing);
    }

    private void OnHideTick(object? sender, EventArgs e)
    {
        if (IsDisposed || !Visible)
        {
            _hideTimer.Stop();
            return;
        }

        var bounds = Bounds;
        bounds.Inflate(LogicalToDeviceUnits(8), LogicalToDeviceUnits(8));
        if (bounds.Contains(Cursor.Position))
        {
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(2);
            return;
        }

        if (DateTimeOffset.UtcNow >= _expiresAt)
        {
            Dismiss();
        }
    }

    private void PositionOnOwner(Form owner)
    {
        var ownerBounds = owner.Bounds;
        var marginR = LogicalToDeviceUnits(18);
        var marginB = LogicalToDeviceUnits(_bottomOffsetLogical);
        var x = ownerBounds.Right - Width - marginR;
        var y = ownerBounds.Bottom - Height - marginB;

        var screen = Screen.FromControl(owner).WorkingArea;
        x = Math.Clamp(x, screen.Left + 8, Math.Max(screen.Left + 8, screen.Right - Width - 8));
        y = Math.Clamp(y, screen.Top + 8, Math.Max(screen.Top + 8, screen.Bottom - Height - 8));

        Location = new Point(x, y);
    }

    private void RefreshThemeColors(Color accentColor)
    {
        BackColor = Theme.ChromeBg;
        ForeColor = Theme.TextPrimary;
        _accentBar.BackColor = accentColor;
        _previewBox.BackColor = Theme.CanvasBg;
        _titleLabel.ForeColor = Theme.TextPrimary;
        _titleLabel.Font = Theme.UiFont(9f, FontStyle.Bold);
        _subtitleLabel.ForeColor = Theme.TextSecondary;
        _subtitleLabel.Font = Theme.MonoFont(7.75f);
        _btnOpenFile.Font = Theme.UiFont(8f);
        _btnOpenFolder.Font = Theme.UiFont(8f);
        if (IsHandleCreated)
        {
            NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderSubtle);
        }
        Invalidate(true);
    }

    private void ReplacePreviewImage(byte[] pngBytes)
    {
        ClearPreviewImage();
        try
        {
            using var ms = new MemoryStream(pngBytes);
            using var decoded = Image.FromStream(ms);
            _currentPreview = new Bitmap(decoded);
            _previewBox.Image = _currentPreview;
        }
        catch
        {
            ClearPreviewImage();
        }
    }

    private void ClearPreviewImage()
    {
        _previewBox.Image = null;
        _currentPreview?.Dispose();
        _currentPreview = null;
    }

    private void OpenCapturedImage()
    {
        if (string.IsNullOrWhiteSpace(_lastFilePath) || !File.Exists(_lastFilePath))
        {
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(_lastFilePath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Failed opening screenshot file: {ex.Message}");
        }
    }

    private void RevealInFolder()
    {
        if (string.IsNullOrWhiteSpace(_lastFilePath))
        {
            return;
        }
        try
        {
            if (File.Exists(_lastFilePath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_lastFilePath}\"") { UseShellExecute = true });
            }
            else
            {
                var dir = Path.GetDirectoryName(_lastFilePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                    Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Failed opening screenshot folder: {ex.Message}");
        }
    }
}
