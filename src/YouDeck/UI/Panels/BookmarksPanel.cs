using YouDeck.Core.Bookmarks;
using YouDeck.Services;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Local video & timestamp bookmarks panel stored in Data\bookmarks.json.
/// </summary>
public sealed class BookmarksPanel : FlowLayoutPanel
{
    private readonly List<VideoBookmark> _bookmarks;
    private readonly Func<string, Task<bool>> _onAddCurrentBookmark;
    private readonly Action<VideoBookmark> _onOpenBookmark;
    private readonly Action<VideoBookmark> _onDeleteBookmark;

    private readonly TextBox _noteInput;
    private readonly FlowLayoutPanel _listPanel;
    private readonly Label _emptyLabel;

    public BookmarksPanel(
        List<VideoBookmark> bookmarks,
        Func<string, Task<bool>> onAddCurrentBookmark,
        Action<VideoBookmark> onOpenBookmark,
        Action<VideoBookmark> onDeleteBookmark)
    {
        _bookmarks = bookmarks;
        _onAddCurrentBookmark = onAddCurrentBookmark;
        _onOpenBookmark = onOpenBookmark;
        _onDeleteBookmark = onDeleteBookmark;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Simpan Video / Timestamp", 2));
        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Simpan video yang sedang ditonton beserta menit/detik terakhir secara lokal."));

        var (wrapper, input) = PanelLayoutHelper.CreateDarkTextBox(this, "Catatan opsional (cth: bagian rumus)", 306, 30);
        _noteInput = input;
        Controls.Add(wrapper);

        var btnSave = PanelLayoutHelper.CreateButton(this, "Simpan Timestamp Saat Ini", VectorIcon.Bookmark, 306, 32);
        btnSave.IsActive = true;
        btnSave.Click += async (_, _) =>
        {
            try
            {
                if (await _onAddCurrentBookmark(_noteInput.Text.Trim()) && !IsDisposed)
                {
                    _noteInput.Clear();
                    RefreshList();
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error("Bookmark save click failed", ex);
            }
        };
        Controls.Add(btnSave);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Daftar Bookmark Lokal", 2));

        _emptyLabel = ThemeBinder.BindFont(new Label
        {
            Text = "Belum ada bookmark tersimpan.",
            AutoSize = true,
            ForeColor = Theme.TextMuted,
            Tag = ThemeBinder.RoleTextMuted,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 6, 0, 6)
        }, 8.25f);
        Controls.Add(_emptyLabel);

        _listPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        Controls.Add(_listPanel);

        RefreshList();
    }

    public void RefreshList()
    {
        _listPanel.SuspendLayout();
        while (_listPanel.Controls.Count > 0)
        {
            var old = _listPanel.Controls[0];
            _listPanel.Controls.RemoveAt(0);
            old.Dispose();
        }

        _emptyLabel.Visible = _bookmarks.Count == 0;

        foreach (var item in _bookmarks.OrderByDescending(static b => b.CreatedAt))
        {
            var cardHeight = string.IsNullOrWhiteSpace(item.Note) ? 54 : 70;
            var card = new Panel
            {
                Size = LogicalToDeviceUnits(new Size(306, cardHeight)),
                BackColor = Theme.SurfaceBg,
                Tag = ThemeBinder.RoleSurface,
                Cursor = Cursors.Hand,
                Margin = PanelLayoutHelper.ScalePadding(this, 0, 3, 0, 3),
                Padding = PanelLayoutHelper.ScalePadding(this, 10, 6, 34, 6)
            };
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(Theme.BorderHairline, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var titleLbl = ThemeBinder.BindFont(new Label
            {
                Text = item.Title,
                AutoSize = false,
                Size = LogicalToDeviceUnits(new Size(262, 20)),
                Location = new Point(LogicalToDeviceUnits(10), LogicalToDeviceUnits(6)),
                ForeColor = Theme.TextPrimary,
                Tag = ThemeBinder.RoleTextPrimary,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            }, 8.5f, FontStyle.Bold);

            var tsText = BookmarkStore.FormatTimestamp(item.TimestampSeconds);
            var subText = string.IsNullOrWhiteSpace(item.Channel) ? tsText : $"{tsText}  •  {item.Channel}";
            var subLbl = ThemeBinder.BindFont(new Label
            {
                Text = subText,
                AutoSize = false,
                Size = LogicalToDeviceUnits(new Size(262, 16)),
                Location = new Point(LogicalToDeviceUnits(10), LogicalToDeviceUnits(28)),
                ForeColor = Theme.AccentGreen,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            }, 7.75f, FontStyle.Regular, isMono: true);

            void OpenHandler(object? _, EventArgs __) => _onOpenBookmark(item);
            card.Click += OpenHandler;
            titleLbl.Click += OpenHandler;
            subLbl.Click += OpenHandler;

            card.Controls.Add(titleLbl);
            card.Controls.Add(subLbl);

            if (!string.IsNullOrWhiteSpace(item.Note))
            {
                var noteLbl = ThemeBinder.BindFont(new Label
                {
                    Text = item.Note,
                    AutoSize = false,
                    Size = LogicalToDeviceUnits(new Size(262, 16)),
                    Location = new Point(LogicalToDeviceUnits(10), LogicalToDeviceUnits(46)),
                    ForeColor = Theme.TextSecondary,
                    Tag = ThemeBinder.RoleTextSecondary,
                    AutoEllipsis = true,
                    Cursor = Cursors.Hand
                }, 7.75f);
                noteLbl.Click += OpenHandler;
                card.Controls.Add(noteLbl);
            }

            var btnDelete = new VectorIconButton
            {
                Size = LogicalToDeviceUnits(new Size(26, 26)),
                Location = new Point(LogicalToDeviceUnits(274), LogicalToDeviceUnits(6)),
                IconKind = VectorIcon.Trash,
                IconSizeLogical = 13,
                ShowBorder = false,
                IsDangerHover = true
            };
            var captured = item;
            btnDelete.Click += (_, _) =>
            {
                _onDeleteBookmark(captured);
                RefreshList();
            };
            card.Controls.Add(btnDelete);

            _listPanel.Controls.Add(card);
        }

        _listPanel.ResumeLayout(performLayout: true);
    }
}
