using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

public enum ColorTarget { Crosshair, Outline }

public sealed class EditorViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly ConfigStore _store;

    public EditorViewModel(MainViewModel main, ConfigStore store)
    {
        _main = main;
        _store = store;
        Hex = EditedColor;

        LineSliders =
        [
            new(this, () => Localizer.Say(Text.Length), 0, 40, d => d.LineLength, (d, v) => d with { LineLength = v }, PixelsOrOff),
            new(this, () => Localizer.Say(Text.Thickness), 1, 10, d => d.LineThickness, (d, v) => d with { LineThickness = v }, Pixels),
            new(this, () => Localizer.Say(Text.Gap), 0, 20, d => d.Gap, (d, v) => d with { Gap = v }, Pixels),
            new(this, () => Localizer.Say(Text.Rotation), 0, 359, d => d.Rotation, (d, v) => d with { Rotation = v }, Degrees),
        ];
        CenterSliders =
        [
            new(this, () => Localizer.Say(Text.Size), 0, 40, d => d.CenterSize, (d, v) => d with { CenterSize = v }, PixelsOrOff),
        ];
        HollowSliders =
        [
            new(this, () => Localizer.Say(Text.Thickness), 1, 10, d => d.CenterThickness, (d, v) => d with { CenterThickness = v }, Pixels),
        ];
        RingSliders =
        [
            new(this, () => Localizer.Say(Text.Radius), 0, 60, d => d.RingRadius, (d, v) => d with { RingRadius = v }, PixelsOrOff),
            new(this, () => Localizer.Say(Text.Thickness), 1, 10, d => d.RingThickness, (d, v) => d with { RingThickness = v }, Pixels),
            new(this, () => Localizer.Say(Text.Segments), 1, 16, d => d.RingSegments, (d, v) => (d with { RingSegments = v }).Clamped(),
                v => v == 1 ? Localizer.Say(Text.Full) : v.ToString()),
            new(this, () => Localizer.Say(Text.RingGap), 5, d => CrosshairDesign.MaxRingGap(d.RingSegments), d => d.RingGapDegrees, (d, v) => d with { RingGapDegrees = v }, Degrees),
        ];
        RgbSliders = [Channel("R", 16), Channel("G", 8), Channel("B", 0)];
        LookSliders =
        [
            new(this, () => Localizer.Say(Text.Opacity), 10, 100, d => d.Opacity, (d, v) => d with { Opacity = v },
                v => Localizer.Language == "tr" ? $"%{v}" : $"{v}%", worksWithImage: true),
            new(this, () => Localizer.Say(Text.Outline), 0, 3, d => d.Outline, (d, v) => d with { Outline = v }, PixelsOrOff),
        ];

        SettingSlider Channel(string name, int shift) => new(this, () => name, 0, 255,
            _ => Convert.ToInt32(EditedColor[1..], 16) >> shift & 255,
            (_, v) => WithEditedColor($"#{Convert.ToInt32(EditedColor[1..], 16) & ~(255 << shift) | v << shift:X6}"),
            v => v.ToString());

        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.CrosshairVisible))
                Raise(nameof(PreviewOpacity));
            else if (e.PropertyName == nameof(MainViewModel.Config))
                Refresh();
        };
    }

    public CrosshairDesign Design => _main.Config.Current;

    public IReadOnlyList<SettingSlider> LineSliders { get; }
    public IReadOnlyList<SettingSlider> CenterSliders { get; }
    public IReadOnlyList<SettingSlider> HollowSliders { get; }
    public IReadOnlyList<SettingSlider> RingSliders { get; }
    public IReadOnlyList<SettingSlider> RgbSliders { get; }
    public IReadOnlyList<SettingSlider> LookSliders { get; }

    /// <summary>Önizlemenin arkasındaki oyun zeminleri: koyu, açık, çimen, tuğla, gökyüzü.</summary>
    public IReadOnlyList<string> Grounds { get; } = ["#131715", "#D9DEDB", "#3E6B45", "#8A4A42", "#4A6EA8"];

    public string Ground
    {
        get;
        set
        {
            if (value is not null)
                Set(ref field, value);
        }
    } = "#131715";

    /// <summary>Nişangâh ekranda gizliyken önizleme soluklaşır ama düzenlenebilir kalır.</summary>
    public double PreviewOpacity => _main.CrosshairVisible ? 1 : 0.35;

    public bool TStyle
    {
        get => Design.TStyle;
        set => Change(Design with { TStyle = value });
    }

    /// <summary>Merkez kapalıysa null.</summary>
    public CenterShape? Shape
    {
        get => Design.CenterSize > 0 ? Design.CenterShape : null;
        set
        {
            if (value is not { } shape)
                return;
            // Köşeli şekiller birkaç pikselde okunmuyor.
            var firstSize = shape >= CenterShape.Star ? 16 : 4;
            Change(Design with { CenterShape = shape, CenterSize = Design.CenterSize > 0 ? Design.CenterSize : firstSize });
        }
    }

    public bool CenterFilled
    {
        get => Design.CenterFilled;
        set => Change(Design with { CenterFilled = value });
    }

    public bool CenterHollow => !CenterFilled;

    /// <summary>Palet, HEX ve R-G-B sürgülerinin değiştirdiği renk.</summary>
    public ColorTarget ColorTarget
    {
        get;
        set
        {
            if (Set(ref field, value))
                Refresh();
        }
    }

    public IReadOnlyList<string> Swatches => Palette.Colors;

    /// <summary>Renk hazır renklerden biri değilse null.</summary>
    public string? Swatch
    {
        get => Swatches.Contains(EditedColor) ? EditedColor : null;
        set
        {
            if (value is null)
                return;
            Change(WithEditedColor(value));
            TidyHex();
        }
    }

    /// <summary>Kutudaki metin; yalnızca tam bir renk olduğunda uygulanır.</summary>
    public string Hex
    {
        get;
        set
        {
            if (!Set(ref field, value ?? ""))
                return;
            HexInvalid = !Palette.TryParseHex(field, out var color);
            if (color is not null && color != EditedColor)
                Change(WithEditedColor(color));
        }
    }

    public bool HexInvalid { get; private set => Set(ref field, value); }

    public bool HasImage => Design.ImagePath is not null;

    public bool IsDrawn => !HasImage;

    public bool ImageRejected { get; private set => Set(ref field, value); }

    public string ActiveName => Active?.Name ?? Localizer.Say(Text.Unsaved);

    public string ActiveNote => Localizer.Say(
        Active is null ? Text.UnsavedNote : CanUpdate ? Text.ChangedSinceSave : Text.Saved);

    public bool CanUpdate => Active is { } active && active.Design != Design;

    private string EditedColor => ColorTarget == ColorTarget.Outline ? Design.OutlineColor : Design.Color;

    private Preset? Active => _main.Config.ActivePreset is >= 0 and var index ? _main.Config.Presets[index] : null;

    /// <summary>Kutudan çıkınca: yarım kalan metin yerine geçerli rengi gösterir.</summary>
    public void TidyHex() => Hex = EditedColor;

    public void UseImage(string file)
    {
        string? copy = null;
        try
        {
            copy = _store.KeepImage(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Okunamayan dosya da uygun olmayan dosya gibi bildirilir.
        }
        if (copy is not null)
            Change(Design with { ImagePath = copy });
        ImageRejected = copy is null;
    }

    public void RemoveImage() => Change(Design with { ImagePath = null });

    public void SaveAsNew()
    {
        var presets = _main.Config.Presets;
        var number = presets.Count + 1;
        string name;
        do
            name = string.Format(Localizer.Say(Text.NewPresetName), number++);
        while (presets.Any(p => p.Name == name));
        _main.Update(_main.Config with { Presets = [.. presets, new Preset(name, Design)], ActivePreset = presets.Count });
    }

    public void UpdateActive()
    {
        var active = _main.Config.ActivePreset;
        _main.Update(_main.Config with
        {
            Presets = [.. _main.Config.Presets.Select((p, i) => i == active ? p with { Design = Design } : p)],
        });
    }

    public void Reset() => _main.Update(_main.Config with { Current = CrosshairDesign.Default, ActivePreset = -1 });

    internal void Change(CrosshairDesign next)
    {
        if (next != Design)
            _main.Update(_main.Config with { Current = next });
    }

    private CrosshairDesign WithEditedColor(string color) => ColorTarget == ColorTarget.Outline
        ? Design with { OutlineColor = color, Outline = Math.Max(Design.Outline, 1) } // kapalı konturun rengi görünmezdi
        : Design with { Color = color };

    private void Refresh()
    {
        ImageRejected = false;
        // Kullanıcı aynı rengi "ff00aa" diye yazıyorsa kutuya dokunma.
        if (!Palette.TryParseHex(Hex, out var typed) || typed != EditedColor)
            TidyHex();
        foreach (var slider in (SettingSlider[])[.. LineSliders, .. CenterSliders, .. HollowSliders, .. RingSliders, .. RgbSliders, .. LookSliders])
            slider.Refresh();
        Raise(null);
    }

    private static string Pixels(int value) => $"{value} px";
    private static string PixelsOrOff(int value) => value == 0 ? Localizer.Say(Text.Off) : Pixels(value);
    private static string Degrees(int value) => $"{value}°";
}
