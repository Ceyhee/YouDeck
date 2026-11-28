using YouDeck.Core.Bookmarks;
using YouDeck.Core.Commands;
using YouDeck.Services;

namespace YouDeck.UI;

/// <summary>
/// Floating Ctrl+K Command Palette for instant navigation, bookmark jumping, and tool actions.
/// </summary>
public sealed class CommandPaletteForm : Form
{
    private readonly IReadOnlyList<PaletteItem> _commands;
    private readonly IReadOnlyList<VideoBookmark> _bookmarks;
    private readonly Action<PaletteItem> _onExecute;
    private readonly bool _isMusicMode;

    private readonly TextBox _searchBox;
    private readonly ListBox _resultsList;
    private IReadOnlyList<PaletteItem> _currentMatches = [];
    private bool _closing;

    public CommandPaletteForm(
        IReadOnlyList<PaletteItem> commands,
        IReadOnlyList<VideoBookmark> bookmarks,
        Action<PaletteItem> onExecute,
        bool isMusicMode = false)
    {
        _commands = commands;
        _bookmarks = bookmarks;
        _onExecute = onExecute;
        _isMusicMode = isMusicMode;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = LogicalToDeviceUnits(new Size(560, 404));
        BackColor = Theme.PaletteBg;
        Padding = new Padding(1);
        KeyPreview = true;

        var searchRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = LogicalToDeviceUnits(48),
            BackColor = Theme.ChromeBg,
            Padding = new Padding(
                LogicalToDeviceUnits(14),
                LogicalToDeviceUnits(12),
                LogicalToDeviceUnits(14),
                LogicalToDeviceUnits(10))
        };
        searchRow.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderHairline, 1f);
            e.Graphics.DrawLine(pen, 0, searchRow.Height - 1, searchRow.Width, searchRow.Height - 1);
            var iconPx = LogicalToDeviceUnits(15);
            VectorIcons.Draw(
                e.Graphics,
                VectorIcon.Search,
                new RectangleF(LogicalToDeviceUnits(14), (searchRow.Height - iconPx) / 2f, iconPx, iconPx),
                Theme.TextSecondary);
        };

        _searchBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.ChromeBg,
            ForeColor = Theme.TextPrimary,
            Font = Theme.UiFont(10.5f),
            PlaceholderText = _isMusicMode
                ? "Ketik perintah, cari lagu YT Music, atau tempel URL..."
                : "Ketik perintah, bookmark, pencarian YouTube, atau tempel URL...",
            Margin = new Padding(0)
        };

        var inputContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.ChromeBg,
            Padding = new Padding(LogicalToDeviceUnits(26), LogicalToDeviceUnits(2), 0, 0)
        };
        inputContainer.Controls.Add(_searchBox);
        searchRow.Controls.Add(inputContainer);

        _resultsList = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.PaletteBg,
            ForeColor = Theme.TextPrimary,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = LogicalToDeviceUnits(46),
            IntegralHeight = false
        };
        _resultsList.DrawItem += OnDrawResultItem;
        _resultsList.Click += (_, _) => ExecuteSelected();
        _resultsList.DoubleClick += (_, _) => ExecuteSelected();

        Controls.Add(_resultsList);
        Controls.Add(searchRow);

        HandleCreated += (_, _) => NativeWindowHelper.ApplyWindows11Chrome(Handle, !Theme.IsLightTheme, Theme.BorderHairline);
        Shown += (_, _) =>
        {
            RefreshResults();
            _searchBox.Focus();
        };
        Deactivate += (_, _) =>
        {
            if (!_closing)
            {
                _closing = true;
                BeginInvoke(Close);
            }
        };

        _searchBox.TextChanged += (_, _) => RefreshResults();
        _searchBox.KeyDown += OnSearchKeyDown;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.BorderSubtle, 1f);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            _closing = true;
            Close();
            return;
        }

        if (e.KeyCode == Keys.Down)
        {
            e.SuppressKeyPress = true;
            if (_resultsList.Items.Count > 0)
            {
                _resultsList.SelectedIndex = Math.Min(_resultsList.Items.Count - 1, _resultsList.SelectedIndex + 1);
            }
            return;
        }

        if (e.KeyCode == Keys.Up)
        {
            e.SuppressKeyPress = true;
            if (_resultsList.Items.Count > 0)
            {
                _resultsList.SelectedIndex = Math.Max(0, _resultsList.SelectedIndex - 1);
            }
            return;
        }

        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            ExecuteSelected();
        }
    }

    private void RefreshResults()
    {
        _currentMatches = CommandPaletteMatcher.Search(_searchBox.Text, _commands, _bookmarks, _isMusicMode);
        _resultsList.BeginUpdate();
        _resultsList.Items.Clear();
        foreach (var item in _currentMatches)
        {
            _resultsList.Items.Add(item);
        }
        if (_resultsList.Items.Count > 0)
        {
            _resultsList.SelectedIndex = 0;
        }
        _resultsList.EndUpdate();
    }

    private void ExecuteSelected()
    {
        var idx = _resultsList.SelectedIndex;
        if (idx < 0 || idx >= _currentMatches.Count)
        {
            return;
        }

        var selected = _currentMatches[idx];
        _closing = true;
        Close();
        _onExecute(selected);
    }

    private void OnDrawResultItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _currentMatches.Count)
        {
            return;
        }

        var item = _currentMatches[e.Index];
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var g = e.Graphics;

        using (var bg = new SolidBrush(selected ? Theme.ControlActiveBg : Theme.PaletteBg))
        {
            g.FillRectangle(bg, e.Bounds);
        }

        if (selected)
        {
            using var bar = new SolidBrush(Theme.AccentRed);
            g.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 6, LogicalToDeviceUnits(3), e.Bounds.Height - 12);
        }

        var padX = LogicalToDeviceUnits(14);
        var badgeW = LogicalToDeviceUnits(78);

        var titleRect = new Rectangle(
            e.Bounds.X + padX,
            e.Bounds.Y + LogicalToDeviceUnits(5),
            e.Bounds.Width - padX * 2 - badgeW,
            LogicalToDeviceUnits(19));

        var subRect = new Rectangle(
            e.Bounds.X + padX,
            e.Bounds.Y + LogicalToDeviceUnits(24),
            e.Bounds.Width - padX * 2 - badgeW,
            LogicalToDeviceUnits(16));

        var kindLabel = item.Kind switch
        {
            PaletteItemKind.Bookmark => "BOOKMARK",
            PaletteItemKind.OpenUrl => "URL",
            PaletteItemKind.SearchYouTube => _isMusicMode ? "YT MUSIC" : "YOUTUBE",
            PaletteItemKind.Navigate => "NAVIGASI",
            _ => "PERINTAH"
        };

        var badgeRect = new Rectangle(
            e.Bounds.Right - padX - badgeW,
            e.Bounds.Y,
            badgeW,
            e.Bounds.Height);

        using var titleFont = Theme.UiFont(9f, FontStyle.Bold);
        using var subFont = Theme.UiFont(7.75f);
        using var badgeFont = Theme.MonoFont(7.25f);

        TextRenderer.DrawText(g, item.Title, titleFont, titleRect, Theme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, item.Subtitle, subFont, subRect, Theme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, kindLabel, badgeFont, badgeRect, Theme.TextMuted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}
