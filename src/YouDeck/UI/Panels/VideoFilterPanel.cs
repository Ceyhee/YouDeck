using YouDeck.Core.Settings;
using YouDeck.UI.Controls;

namespace YouDeck.UI.Panels;

/// <summary>
/// Real-time GPU/SVG video appearance studio with 6 curated presets, 8 sliders, and hold-to-compare.
/// </summary>
public sealed class VideoFilterPanel : FlowLayoutPanel
{
    private readonly VideoFilterSettings _filters;
    private readonly Action _onLiveApply;
    private readonly Action _onCommitSave;
    private readonly Action<bool> _onPreviewBypass;

    private readonly ToggleSwitch _masterToggle;
    private readonly Dictionary<string, VectorIconButton> _presetButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly PrecisionSlider _sharpen;
    private readonly PrecisionSlider _brightness;
    private readonly PrecisionSlider _contrast;
    private readonly PrecisionSlider _saturation;
    private readonly PrecisionSlider _gamma;
    private readonly PrecisionSlider _warmth;
    private readonly PrecisionSlider _hue;
    private readonly PrecisionSlider _grayscale;

    private bool _suppressEvents;

    public VideoFilterPanel(
        VideoFilterSettings filters,
        Action onLiveApply,
        Action onCommitSave,
        Action<bool> onPreviewBypass)
    {
        _filters = filters;
        _onLiveApply = onLiveApply;
        _onCommitSave = onCommitSave;
        _onPreviewBypass = onPreviewBypass;

        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.DrawerBg;

        var (masterRow, masterToggle) = PanelLayoutHelper.CreateToggleRow(
            this,
            "Aktifkan Filter Video GPU",
            "Saat netral (Normal), decode zero-copy tetap 100%",
            _filters.Enabled,
            Theme.AccentRed,
            v =>
            {
                _filters.Enabled = v;
                _onLiveApply();
                _onCommitSave();
            });
        _masterToggle = masterToggle;
        Controls.Add(masterRow);

        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Preset 1-Klik", 8));

        var presetGrid = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 72)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        foreach (var preset in VideoFilterPresets.All)
        {
            var btn = PanelLayoutHelper.CreateButton(this, preset.Label, VectorIcon.VideoFilters, 98, 28);
            btn.IsActive = string.Equals(_filters.ActivePreset, preset.Id, StringComparison.OrdinalIgnoreCase);
            btn.Click += (_, _) => ApplyPreset(preset.Id);
            _presetButtons[preset.Id] = btn;
            presetGrid.Controls.Add(btn);
        }
        Controls.Add(presetGrid);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));
        Controls.Add(PanelLayoutHelper.CreateSectionHeader(this, "Penyesuaian Detail", 2));

        _sharpen = AddSlider("Ketajaman (Sharpen)", 0, 100, 0, v => $"{v}%", v => _filters.Sharpen = v);
        _brightness = AddSlider("Kecerahan", 50, 150, 100, v => $"{v}%", v => _filters.Brightness = v);
        _contrast = AddSlider("Kontras", 50, 160, 100, v => $"{v}%", v => _filters.Contrast = v);
        _saturation = AddSlider("Saturasi Warna", 0, 200, 100, v => $"{v}%", v => _filters.Saturation = v);
        _gamma = AddSlider("Gamma", 60, 160, 100, v => $"{(v / 100.0):0.00}", v => _filters.Gamma = v);
        _warmth = AddSlider("Hangat / Night Mode", 0, 60, 0, v => $"{v}%", v => _filters.Warmth = v);
        _hue = AddSlider("Hue", -180, 180, 0, v => $"{(v > 0 ? "+" : "")}{v}°", v => _filters.Hue = v);
        _grayscale = AddSlider("Grayscale", 0, 100, 0, v => $"{v}%", v => _filters.Grayscale = v);

        Controls.Add(PanelLayoutHelper.CreateDivider(this));

        var actionRow = new FlowLayoutPanel
        {
            Size = LogicalToDeviceUnits(new Size(310, 36)),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        var btnCompare = PanelLayoutHelper.CreateButton(this, "Tahan: Bandingkan Asli", VectorIcon.Compare, 182, 30);
        btnCompare.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) _onPreviewBypass(true); };
        btnCompare.MouseUp += (_, _) => _onPreviewBypass(false);
        btnCompare.MouseLeave += (_, _) => _onPreviewBypass(false);

        var btnReset = PanelLayoutHelper.CreateButton(this, "Reset Normal", VectorIcon.Reset, 118, 30);
        btnReset.Click += (_, _) => ApplyPreset("normal");

        actionRow.Controls.Add(btnCompare);
        actionRow.Controls.Add(btnReset);
        Controls.Add(actionRow);

        SyncControlsFromModel();
    }

    private PrecisionSlider AddSlider(
        string label,
        int min,
        int max,
        int defVal,
        Func<int, string> formatter,
        Action<int> assign)
    {
        var slider = new PrecisionSlider
        {
            LabelText = label,
            Minimum = min,
            Maximum = max,
            DefaultValue = defVal,
            ValueFormatter = formatter,
            Size = LogicalToDeviceUnits(new Size(306, 42)),
            Margin = PanelLayoutHelper.ScalePadding(this, 0, 2, 0, 2)
        };
        slider.ValueChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            assign(slider.Value);
            _filters.ActivePreset = "custom";
            UpdatePresetHighlights();
            _onLiveApply();
            _onCommitSave();
        };
        Controls.Add(slider);
        return slider;
    }

    private void ApplyPreset(string presetId)
    {
        var next = VideoFilterPresets.ApplyPreset(presetId);
        _filters.Enabled = true;
        _filters.ActivePreset = next.ActivePreset;
        _filters.Sharpen = next.Sharpen;
        _filters.Brightness = next.Brightness;
        _filters.Contrast = next.Contrast;
        _filters.Saturation = next.Saturation;
        _filters.Gamma = next.Gamma;
        _filters.Warmth = next.Warmth;
        _filters.Hue = next.Hue;
        _filters.Grayscale = next.Grayscale;

        SyncControlsFromModel();
        _onLiveApply();
        _onCommitSave();
    }

    public void SyncControlsFromModel()
    {
        _suppressEvents = true;
        try
        {
            _masterToggle.SetCheckedSilent(_filters.Enabled);
            _sharpen.SetValueSilent(_filters.Sharpen);
            _brightness.SetValueSilent(_filters.Brightness);
            _contrast.SetValueSilent(_filters.Contrast);
            _saturation.SetValueSilent(_filters.Saturation);
            _gamma.SetValueSilent(_filters.Gamma);
            _warmth.SetValueSilent(_filters.Warmth);
            _hue.SetValueSilent(_filters.Hue);
            _grayscale.SetValueSilent(_filters.Grayscale);
            UpdatePresetHighlights();
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private void UpdatePresetHighlights()
    {
        foreach (var kv in _presetButtons)
        {
            kv.Value.IsActive = string.Equals(kv.Key, _filters.ActivePreset, StringComparison.OrdinalIgnoreCase);
        }
    }
}
