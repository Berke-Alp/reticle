using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

public enum ColorTarget { Crosshair, Outline }

public sealed class EditorViewModel : CrosshairPage
{
    public EditorViewModel(MainViewModel main) : base(main)
    {
        Hex = EditedColor;

        LineSliders =
        [
            Slider(Text.Length, 0, 40, d => d.LineLength, (d, v) => d with { LineLength = v }, PixelsOrOff),
            Slider(Text.Thickness, 1, 10, d => d.LineThickness, (d, v) => d with { LineThickness = v }, Pixels),
            Slider(Text.Gap, 0, 20, d => d.Gap, (d, v) => d with { Gap = v }, Pixels),
            Slider(Text.Rotation, 0, 359, d => d.Rotation, (d, v) => d with { Rotation = v }, Degrees),
        ];
        CenterSliders =
        [
            Slider(Text.Size, 0, 40, d => d.CenterSize, (d, v) => d with { CenterSize = v }, PixelsOrOff),
            // İçi doluyken etkisi yok; yine de görünür ki kutucuğun neyi açtığı anlaşılsın.
            Slider(Text.Thickness, 1, 10, d => d.CenterThickness, (d, v) => d with { CenterThickness = v }, Pixels,
                isUsed: d => !d.CenterFilled),
        ];
        RingSliders =
        [
            Slider(Text.Radius, 0, 60, d => d.RingRadius, (d, v) => d with { RingRadius = v }, PixelsOrOff),
            Slider(Text.Thickness, 1, 10, d => d.RingThickness, (d, v) => d with { RingThickness = v }, Pixels),
            Slider(Text.Segments, 1, 16, d => d.RingSegments, (d, v) => (d with { RingSegments = v }).Clamped(),
                v => v == 1 ? Localizer.Say(Text.Full) : v.ToString()),
            new(() => Localizer.Say(Text.RingGap), 5, () => CrosshairDesign.MaxRingGap(Design.RingSegments),
                () => Design.RingGapDegrees, v => Change(Design with { RingGapDegrees = v }), Degrees),
        ];
        RgbSliders = [Channel("R", 16), Channel("G", 8), Channel("B", 0)];
        LookSliders =
        [
            Slider(Text.Opacity, 10, 100, d => d.Opacity, (d, v) => d with { Opacity = v }, Percent),
            Slider(Text.Outline, 0, 3, d => d.Outline, (d, v) => d with { Outline = v }, PixelsOrOff),
        ];

        SettingSlider Slider(Text label, int minimum, int maximum, Func<CrosshairDesign, int> read,
            Func<CrosshairDesign, int, CrosshairDesign> write, Func<int, string> show, Func<CrosshairDesign, bool>? isUsed = null) =>
            new(() => Localizer.Say(label), minimum, () => maximum, () => read(Design), v => Change(write(Design, v)), show,
                isUsed is null ? null : () => isUsed(Design));

        SettingSlider Channel(string name, int shift) => new(() => name, 0, () => 255,
            () => Convert.ToInt32(EditedColor[1..], 16) >> shift & 255,
            v => Change(WithEditedColor($"#{Convert.ToInt32(EditedColor[1..], 16) & ~(255 << shift) | v << shift:X6}")),
            v => v.ToString());
    }

    public CrosshairDesign Design => Main.Config.Current;

    public IReadOnlyList<SettingSlider> LineSliders { get; }
    public IReadOnlyList<SettingSlider> CenterSliders { get; }
    public IReadOnlyList<SettingSlider> RingSliders { get; }
    public IReadOnlyList<SettingSlider> RgbSliders { get; }
    public IReadOnlyList<SettingSlider> LookSliders { get; }

    /// <summary>Ekranda buradaki çizim değil özel nişangâh var.</summary>
    public bool IsImageShown => Main.Config.ShownImage is not null;

    public override double PreviewOpacity => Main.CrosshairVisible ? 1 : 0.35;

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

    private string EditedColor => ColorTarget == ColorTarget.Outline ? Design.OutlineColor : Design.Color;

    /// <summary>Kutudan çıkınca: yarım kalan metin yerine geçerli rengi gösterir.</summary>
    public void TidyHex() => Hex = EditedColor;

    public void UseDrawing() => Main.Update(Main.Config with { UseImage = false });

    public void Reset() => Main.Update(Main.Config with
    {
        Current = CrosshairDesign.Default,
        ActivePreset = Active is null ? Main.Config.ActivePreset : -1,
    });

    public override Preset Capture(string name) => new(name, Design);

    protected override bool IsMine(Preset preset) => preset.Image is null;

    private void Change(CrosshairDesign next)
    {
        if (next != Design)
            Main.Update(Main.Config with { Current = next });
    }

    private CrosshairDesign WithEditedColor(string color) => ColorTarget == ColorTarget.Outline
        ? Design with { OutlineColor = color, Outline = Math.Max(Design.Outline, 1) } // kapalı konturun rengi görünmezdi
        : Design with { Color = color };

    protected override void Refresh()
    {
        // Kullanıcı aynı rengi "ff00aa" diye yazıyorsa kutuya dokunma.
        if (!Palette.TryParseHex(Hex, out var typed) || typed != EditedColor)
            TidyHex();
        foreach (var slider in (SettingSlider[])[.. LineSliders, .. CenterSliders, .. RingSliders, .. RgbSliders, .. LookSliders])
            slider.Refresh();
        Raise(null);
    }

    private static string Pixels(int value) => $"{value} px";
    private static string PixelsOrOff(int value) => value == 0 ? Localizer.Say(Text.Off) : Pixels(value);
    private static string Degrees(int value) => $"{value}°";
}
