using YouDeck.Core.Settings;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Comprehensive Theme, Color, Font, and Application/YouTube Layout customization studio.
/// </summary>
public sealed class AppearanceStudioPanel : FlowLayoutPanel
{
    private readonly AppearanceSettings _appearance;
    private readonly Action _onThemeOrFontChanged;
    private readonly Action _onLayoutChanged;
    private readonly Action _onPageAppearanceLive;

    private readonly Dictionary<string, VectorIconButton> _presetButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly ToggleSwitch _customColorsToggle;
    private readonly ToggleSwitch _syncPageColorsToggle;
    private readonly Panel _swatchAccent;
    private readonly Label _hexAccent;
    private readonly Panel _swatchChrome;
    private readonly Label _hexChrome;
    private readonly Panel _swatchCanvas;
    private readonly Label _hexCanvas;
    private readonly Panel _swatchText;
    private readonly Label _hexText;

    private readonly ComboBox _uiFontCombo;
    private readonly PrecisionSlider _uiFontScaleSlider;
    private readonly ComboBox _pageFontCombo;
    private readonly PrecisionSlider _pageFontScaleSlider;

    private readonly SegmentedSelector _railPosSelector;
    private readonly ToggleSwitch _railExpandedToggle;
    private readonly SegmentedSelector _drawerSideSelector;
    private readonly PrecisionSlider _drawerWidthSlider;
    private readonly SegmentedSelector _titleDensitySelector;
    private readonly ToggleSwitch _showPillsToggle;
    private readonly FlowLayoutPanel _youtubeLayoutContainer;
    private readonly SegmentedSelector _gridColsSelector;
    private readonly PrecisionSlider _thumbRadiusSlider;
    private readonly PrecisionSlider _playerRadiusSlider;
    private readonly ToggleSwitch _compactWatchToggle;

    private bool _suppressEvents;

    public AppearanceStudioPanel(
        AppearanceSettings appearance,
        Action onThemeOrFontChanged,
        Action onLayoutChanged,
        Action onPageAppearanceLive)
    {
        _appearance = appearance;
        _onThemeOrFontChanged = onThemeOrFontChanged;
        _onLayoutChanged = onLayoutChanged;
        _onPageAppearanceLive = onPageAppearanceLive;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Tema Siap Pakai (8 Preset)", 2));

        var presetGrid = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 128)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        foreach (var preset in ThemePresets.All)
        {
            var btn = PanelLayoutHelper.CreateButton(this, preset.Label, VectorIcon.Palette, 149, 28);
            btn.StatusDotColor = Theme.ColorFromHex(preset.AccentHex);
            var captured = preset;
            btn.Click += (_, _) => ApplyPreset(captured);
            _presetButtons[preset.Id] = btn;
            presetGrid.Controls.Add(btn);
        }
        Controls.Add(presetGrid);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Warna Kustom & Sinkronisasi", 2));

        var (customRow, customToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Gunakan Warna Kustom",
            "Aktifkan palet warna pilihan Anda sendiri",
            _appearance.UseCustomColors,
            Theme.AccentRed,
            v =>
            {
                if (_suppressEvents) return;
                _appearance.UseCustomColors = v;
                _onThemeOrFontChanged();
            });
        _customColorsToggle = customToggle;
        Controls.Add(customRow);

        var (syncRow, syncToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Sinkronkan ke YouTube & YT Music",
            "Warnai latar halaman agar serasi dengan shell",
            _appearance.SyncPageColors,
            Theme.AccentGreen,
            v =>
            {
                if (_suppressEvents) return;
                _appearance.SyncPageColors = v;
                _onPageAppearanceLive();
            });
        _syncPageColorsToggle = syncToggle;
        Controls.Add(syncRow);

        (_swatchAccent, _hexAccent) = AddColorPickerRow(
            "Warna Aksen Utama",
            () => _appearance.AccentColorHex,
            hex => _appearance.AccentColorHex = hex);
        (_swatchChrome, _hexChrome) = AddColorPickerRow(
            "Warna Toolbar & Rail",
            () => _appearance.ChromeColorHex,
            hex => _appearance.ChromeColorHex = hex);
        (_swatchCanvas, _hexCanvas) = AddColorPickerRow(
            "Warna Latar / Canvas",
            () => _appearance.CanvasColorHex,
            hex => _appearance.CanvasColorHex = hex);
        (_swatchText, _hexText) = AddColorPickerRow(
            "Warna Teks Utama",
            () => _appearance.TextColorHex,
            hex => _appearance.TextColorHex = hex);

        var btnResetColors = PanelLayoutHelper.CreateButton(this, "Reset Warna ke Preset Aktif", VectorIcon.Reset, 306, 28);
        btnResetColors.Click += (_, _) => ApplyPreset(ThemePresets.GetById(_appearance.ThemePresetId));
        Controls.Add(btnResetColors);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Font & Skala Tipografi", 2));

        var installedFonts = Theme.GetInstalledFontFamilies();

        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Font UI Aplikasi (Toolbar, Sidebar, Drawer):"));
        _uiFontCombo = ThemeBinder.BindFont(new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.SurfaceBg,
            ForeColor = Theme.TextPrimary,
            Size = LogicalToDeviceUnits(new Size(306, 28)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        }, 8.5f);
        foreach (var f in installedFonts)
        {
            _uiFontCombo.Items.Add(f);
        }
        _uiFontCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressEvents || _uiFontCombo.SelectedItem is not string fontName) return;
            _appearance.UiFontFamily = fontName;
            _onThemeOrFontChanged();
        };
        Controls.Add(_uiFontCombo);

        _uiFontScaleSlider = new PrecisionSlider
        {
            LabelText = "Skala Font UI Aplikasi",
            Minimum = 85,
            Maximum = 130,
            DefaultValue = 100,
            ValueFormatter = static v => $"{v}%",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _uiFontScaleSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _appearance.UiFontScalePercent = _uiFontScaleSlider.Value;
            _onThemeOrFontChanged();
        };
        Controls.Add(_uiFontScaleSlider);

        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Font Halaman YouTube / YT Music:"));
        _pageFontCombo = ThemeBinder.BindFont(new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.SurfaceBg,
            ForeColor = Theme.TextPrimary,
            Size = LogicalToDeviceUnits(new Size(306, 28)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        }, 8.5f);
        _pageFontCombo.Items.Add("(Default Asli YouTube)");
        foreach (var f in installedFonts)
        {
            _pageFontCombo.Items.Add(f);
        }
        _pageFontCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _appearance.PageFontFamily = _pageFontCombo.SelectedIndex <= 0
                ? string.Empty
                : _pageFontCombo.SelectedItem?.ToString() ?? string.Empty;
            _onPageAppearanceLive();
        };
        Controls.Add(_pageFontCombo);

        _pageFontScaleSlider = new PrecisionSlider
        {
            LabelText = "Skala Font Halaman Web",
            Minimum = 85,
            Maximum = 130,
            DefaultValue = 100,
            ValueFormatter = static v => $"{v}%",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _pageFontScaleSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _appearance.PageFontScalePercent = _pageFontScaleSlider.Value;
            _onPageAppearanceLive();
        };
        Controls.Add(_pageFontScaleSlider);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Modifikasi Layout Aplikasi", 2));

        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Posisi Bilah Alat Studio (Sidebar):"));
        _railPosSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        };
        _railPosSelector.SetOptions([("left", "Kiri"), ("right", "Kanan"), ("hidden", "Sembunyi")], "left");
        _railPosSelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            _appearance.RailPosition = key switch
            {
                "right" => RailPosition.Right,
                "hidden" => RailPosition.Hidden,
                _ => RailPosition.Left
            };
            _onLayoutChanged();
        };
        Controls.Add(_railPosSelector);

        var (railExpRow, railExpToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Bilah Alat Lebar dengan Label Teks",
            "Tampilkan nama menu di samping ikon (168 px)",
            _appearance.RailExpanded,
            Theme.AccentRed,
            v =>
            {
                if (_suppressEvents) return;
                _appearance.RailExpanded = v;
                _onLayoutChanged();
            });
        _railExpandedToggle = railExpToggle;
        Controls.Add(railExpRow);

        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Posisi Panel Drawer:"));
        _drawerSideSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        };
        _drawerSideSelector.SetOptions([("right", "Kanan"), ("left", "Kiri")], "right");
        _drawerSideSelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            _appearance.DrawerSide = key == "left" ? DrawerDockSide.Left : DrawerDockSide.Right;
            _onLayoutChanged();
        };
        Controls.Add(_drawerSideSelector);

        _drawerWidthSlider = new PrecisionSlider
        {
            LabelText = "Lebar Panel Drawer",
            Minimum = 340,
            Maximum = 440,
            DefaultValue = 368,
            ValueFormatter = static v => $"{v} px",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _drawerWidthSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _appearance.DrawerWidth = _drawerWidthSlider.Value;
            _onLayoutChanged();
        };
        Controls.Add(_drawerWidthSlider);

        Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Kepadatan Titlebar Atas:"));
        _titleDensitySelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        };
        _titleDensitySelector.SetOptions([("slim", "Slim"), ("normal", "Normal"), ("spacious", "Lebar")], "normal");
        _titleDensitySelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            _appearance.TitleBarDensity = key switch
            {
                "slim" => TitleBarDensity.Slim,
                "spacious" => TitleBarDensity.Spacious,
                _ => TitleBarDensity.Normal
            };
            _onLayoutChanged();
        };
        Controls.Add(_titleDensitySelector);

        var (pillsRow, pillsToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Tampilkan Pill Status Titlebar",
            "Menampilkan Adblock, Codec, dan RAM di bilah atas",
            _appearance.ShowStatusPills,
            Theme.AccentRed,
            v =>
            {
                if (_suppressEvents) return;
                _appearance.ShowStatusPills = v;
                _onLayoutChanged();
            });
        _showPillsToggle = pillsToggle;
        Controls.Add(pillsRow);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Modifikasi Layout Halaman", 2));

        _thumbRadiusSlider = new PrecisionSlider
        {
            LabelText = "Radius Sudut Thumbnail / Cover",
            Minimum = -1,
            Maximum = 20,
            DefaultValue = -1,
            ValueFormatter = static v => v < 0 ? "Default" : $"{v} px",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 2)
        };
        _thumbRadiusSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _appearance.ThumbnailRadiusPx = _thumbRadiusSlider.Value;
            _onPageAppearanceLive();
        };
        Controls.Add(_thumbRadiusSlider);

        _youtubeLayoutContainer = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        Controls.Add(_youtubeLayoutContainer);

        _youtubeLayoutContainer.Controls.Add(PanelLayoutHelper.CreateHintLabel(this, "Jumlah Kolom Video Beranda YouTube:"));
        _gridColsSelector = new SegmentedSelector
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 0, 0, 6)
        };
        _gridColsSelector.SetOptions([("0", "Auto"), ("3", "3"), ("4", "4"), ("5", "5"), ("6", "6")], "0");
        _gridColsSelector.SelectionChanged += (_, key) =>
        {
            if (_suppressEvents) return;
            _appearance.HomeGridColumns = int.TryParse(key, out var c) ? c : 0;
            _onPageAppearanceLive();
        };
        _youtubeLayoutContainer.Controls.Add(_gridColsSelector);

        _playerRadiusSlider = new PrecisionSlider
        {
            LabelText = "Radius Sudut Pemutar Video",
            Minimum = -1,
            Maximum = 20,
            DefaultValue = -1,
            ValueFormatter = static v => v < 0 ? "Default" : $"{v} px",
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 4)
        };
        _playerRadiusSlider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _appearance.PlayerRadiusPx = _playerRadiusSlider.Value;
            _onPageAppearanceLive();
        };
        _youtubeLayoutContainer.Controls.Add(_playerRadiusSlider);

        var (compactRow, compactToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Tata Letak Watch Lebih Ringkas",
            "Kurangi margin kosong di halaman tonton video",
            _appearance.CompactWatchLayout,
            Theme.AccentRed,
            v =>
            {
                if (_suppressEvents) return;
                _appearance.CompactWatchLayout = v;
                _onPageAppearanceLive();
            });
        _compactWatchToggle = compactToggle;
        _youtubeLayoutContainer.Controls.Add(compactRow);

        var btnResetAll = PanelLayoutHelper.CreateButton(this, "Reset Semua Tampilan ke Default", VectorIcon.Reset, 306, 30);
        btnResetAll.IsDangerHover = true;
        btnResetAll.Click += (_, _) => ResetAllToDefaults();
        Controls.Add(btnResetAll);

        SyncControlsFromModel();
    }

    public void SetWorkspaceMode(AppWorkspaceMode mode)
    {
        var isYoutube = mode == AppWorkspaceMode.YouTube;
        if (_youtubeLayoutContainer.Visible != isYoutube)
        {
            _youtubeLayoutContainer.Visible = isYoutube;
            _youtubeLayoutContainer.PerformLayout();
            PerformLayout();
            Parent?.PerformLayout();
        }
    }

    public void SyncControlsFromModel()
    {
        _suppressEvents = true;
        try
        {
            foreach (var kv in _presetButtons)
            {
                kv.Value.IsActive = !_appearance.UseCustomColors &&
                    string.Equals(kv.Key, _appearance.ThemePresetId, StringComparison.OrdinalIgnoreCase);
            }

            _customColorsToggle.SetCheckedSilent(_appearance.UseCustomColors);
            _syncPageColorsToggle.SetCheckedSilent(_appearance.SyncPageColors);

            UpdateColorRowDisplay(_swatchAccent, _hexAccent, _appearance.AccentColorHex);
            UpdateColorRowDisplay(_swatchChrome, _hexChrome, _appearance.ChromeColorHex);
            UpdateColorRowDisplay(_swatchCanvas, _hexCanvas, _appearance.CanvasColorHex);
            UpdateColorRowDisplay(_swatchText, _hexText, _appearance.TextColorHex);

            SelectComboValue(_uiFontCombo, _appearance.UiFontFamily, fallbackIndex: 0);
            _uiFontScaleSlider.SetValueSilent(_appearance.UiFontScalePercent);
            SelectComboValue(_pageFontCombo, _appearance.PageFontFamily, fallbackIndex: 0);
            _pageFontScaleSlider.SetValueSilent(_appearance.PageFontScalePercent);

            _railPosSelector.SelectedKey = _appearance.RailPosition switch
            {
                RailPosition.Right => "right",
                RailPosition.Hidden => "hidden",
                _ => "left"
            };
            _railExpandedToggle.SetCheckedSilent(_appearance.RailExpanded);
            _drawerSideSelector.SelectedKey = _appearance.DrawerSide == DrawerDockSide.Left ? "left" : "right";
            _drawerWidthSlider.SetValueSilent(_appearance.DrawerWidth);
            _titleDensitySelector.SelectedKey = _appearance.TitleBarDensity switch
            {
                TitleBarDensity.Slim => "slim",
                TitleBarDensity.Spacious => "spacious",
                _ => "normal"
            };
            _showPillsToggle.SetCheckedSilent(_appearance.ShowStatusPills);
            _gridColsSelector.SelectedKey = _appearance.HomeGridColumns is >= 3 and <= 6
                ? _appearance.HomeGridColumns.ToString()
                : "0";
            _thumbRadiusSlider.SetValueSilent(_appearance.ThumbnailRadiusPx);
            _playerRadiusSlider.SetValueSilent(_appearance.PlayerRadiusPx);
            _compactWatchToggle.SetCheckedSilent(_appearance.CompactWatchLayout);
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private (Panel Swatch, Label Hex) AddColorPickerRow(string label, Func<string> getter, Action<string> setter)
    {
        var row = new Panel
        {
            Size = LogicalToDeviceUnits(new Size(306, 30)),
            BackColor = Theme.SurfaceBg,
            Tag = ThemeBinder.RoleSurface,
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 2),
            Padding = PanelLayoutHelper.ScalePadding(this, 8, 4, 4, 4)
        };

        var swatch = new Panel
        {
            Size = LogicalToDeviceUnits(new Size(22, 18)),
            Location = new Point(LogicalToDeviceUnits(8), LogicalToDeviceUnits(6)),
            BackColor = Theme.ColorFromHex(getter()),
            Cursor = Cursors.Hand
        };
        swatch.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderSubtle, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, swatch.Width - 1, swatch.Height - 1);
        };

        var titleLbl = ThemeBinder.BindFont(new Label
        {
            Text = label,
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(148, 22)),
            Location = new Point(LogicalToDeviceUnits(38), LogicalToDeviceUnits(4)),
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextPrimary,
            Tag = ThemeBinder.RoleTextPrimary
        }, 8.25f);

        var hexLbl = ThemeBinder.BindFont(new Label
        {
            Text = getter(),
            AutoSize = false,
            Size = LogicalToDeviceUnits(new Size(64, 22)),
            Location = new Point(LogicalToDeviceUnits(188), LogicalToDeviceUnits(4)),
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Theme.TextSecondary,
            Tag = ThemeBinder.RoleTextSecondary
        }, 7.75f, FontStyle.Regular, isMono: true);

        var btnPick = PanelLayoutHelper.CreateButton(this, "Ubah", VectorIcon.Palette, 48, 22);
        btnPick.Text = "Ubah";
        btnPick.Size = LogicalToDeviceUnits(new Size(48, 22));
        btnPick.Location = new Point(LogicalToDeviceUnits(254), LogicalToDeviceUnits(4));

        void OpenPicker(object? _, EventArgs __)
        {
            using var dlg = new ColorDialog
            {
                FullOpen = true,
                Color = Theme.ColorFromHex(getter())
            };
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            var hex = ThemePresets.FormatRgbHex(dlg.Color.R, dlg.Color.G, dlg.Color.B);
            setter(hex);
            _appearance.UseCustomColors = true;
            SyncControlsFromModel();
            _onThemeOrFontChanged();
        }

        swatch.Click += OpenPicker;
        btnPick.Click += OpenPicker;

        row.Controls.AddRange([swatch, titleLbl, hexLbl, btnPick]);
        Controls.Add(row);
        return (swatch, hexLbl);
    }

    private void ApplyPreset(ThemePresetDefinition preset)
    {
        _appearance.ThemePresetId = preset.Id;
        _appearance.UseCustomColors = false;
        _appearance.AccentColorHex = preset.AccentHex;
        _appearance.ChromeColorHex = preset.ChromeHex;
        _appearance.CanvasColorHex = preset.CanvasHex;
        _appearance.TextColorHex = preset.TextHex;

        SyncControlsFromModel();
        _onThemeOrFontChanged();
    }

    private void ResetAllToDefaults()
    {
        var def = new AppearanceSettings();
        _appearance.ThemePresetId = def.ThemePresetId;
        _appearance.UseCustomColors = def.UseCustomColors;
        _appearance.AccentColorHex = def.AccentColorHex;
        _appearance.ChromeColorHex = def.ChromeColorHex;
        _appearance.CanvasColorHex = def.CanvasColorHex;
        _appearance.TextColorHex = def.TextColorHex;
        _appearance.SyncPageColors = def.SyncPageColors;
        _appearance.UiFontFamily = def.UiFontFamily;
        _appearance.UiFontScalePercent = def.UiFontScalePercent;
        _appearance.PageFontFamily = def.PageFontFamily;
        _appearance.PageFontScalePercent = def.PageFontScalePercent;
        _appearance.RailPosition = def.RailPosition;
        _appearance.RailExpanded = def.RailExpanded;
        _appearance.DrawerSide = def.DrawerSide;
        _appearance.DrawerWidth = def.DrawerWidth;
        _appearance.TitleBarDensity = def.TitleBarDensity;
        _appearance.ShowStatusPills = def.ShowStatusPills;
        _appearance.HomeGridColumns = def.HomeGridColumns;
        _appearance.ThumbnailRadiusPx = def.ThumbnailRadiusPx;
        _appearance.PlayerRadiusPx = def.PlayerRadiusPx;
        _appearance.CompactWatchLayout = def.CompactWatchLayout;

        SyncControlsFromModel();
        _onThemeOrFontChanged();
        _onLayoutChanged();
    }

    private static void UpdateColorRowDisplay(Panel swatch, Label hexLabel, string hex)
    {
        swatch.BackColor = Theme.ColorFromHex(hex);
        hexLabel.Text = ThemePresets.NormalizeHex(hex, "#121212");
    }

    private static void SelectComboValue(ComboBox combo, string? value, int fallbackIndex)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            for (var i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.Items[i]?.ToString(), value, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }
        if (combo.Items.Count > fallbackIndex)
        {
            combo.SelectedIndex = fallbackIndex;
        }
    }
}
