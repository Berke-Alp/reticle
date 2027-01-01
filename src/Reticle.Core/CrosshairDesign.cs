using System.Text.Json.Serialization;

namespace Reticle.Core;

public enum CenterShape { Square, Circle, Diamond, Star, Heart, Roof, Triangle, Hexagon }

/// <summary>Bir nişangâhın bütün ayarları. Ölçüler fiziksel pikseldir, 0 olan parça kapalıdır.</summary>
/// <remarks>
/// Varsayılanlar kurucu parametresidir: System.Text.Json, dosyada olmayan bir init özelliğini
/// varsayılanına değil 0 değerine çekiyor.
/// </remarks>
/// <param name="CenterThickness">Merkezin içi boşken (<paramref name="CenterFilled"/> kapalı) kalan çerçevenin kalınlığı.</param>
/// <param name="ImagePath">Yalnızca 1.0.0 dosyalarında bulunur; okunurken <see cref="CustomImage"/> olur.</param>
public sealed record CrosshairDesign(
    int LineLength = 8,
    int LineThickness = 2,
    int Gap = 4,
    int Rotation = 0,
    bool TStyle = false,
    CenterShape CenterShape = CenterShape.Square,
    int CenterSize = 0,
    bool CenterFilled = true,
    int CenterThickness = 2,
    int RingRadius = 0,
    int RingThickness = 2,
    int RingSegments = 1,
    int RingGapDegrees = 30,
    int Outline = 1,
    string OutlineColor = "#000000",
    int Opacity = 100,
    string Color = "#00FF00",
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ImagePath = null)
{
    public static CrosshairDesign Default { get; } = new();

    /// <summary>Boşluk en çok bu kadar olabilir; yoksa çok parçalı halka tamamen silinirdi.</summary>
    public static int MaxRingGap(int segments) => Math.Min(80, 320 / segments);

    public CrosshairDesign Clamped() => this with
    {
        LineLength = Math.Clamp(LineLength, 0, 40),
        LineThickness = Math.Clamp(LineThickness, 1, 10),
        Gap = Math.Clamp(Gap, 0, 20),
        Rotation = Math.Clamp(Rotation, 0, 359),
        CenterShape = Enum.IsDefined(CenterShape) ? CenterShape : CenterShape.Square,
        CenterSize = Math.Clamp(CenterSize, 0, 40),
        CenterThickness = Math.Clamp(CenterThickness, 1, 10),
        RingRadius = Math.Clamp(RingRadius, 0, 60),
        RingThickness = Math.Clamp(RingThickness, 1, 10),
        RingSegments = Math.Clamp(RingSegments, 1, 16),
        RingGapDegrees = Math.Clamp(RingGapDegrees, 5, MaxRingGap(Math.Clamp(RingSegments, 1, 16))),
        Outline = Math.Clamp(Outline, 0, 3),
        OutlineColor = Palette.TryParseHex(OutlineColor, out var outlineHex) ? outlineHex : Default.OutlineColor,
        Opacity = Math.Clamp(Opacity, 10, 100),
        Color = Palette.TryParseHex(Color, out var hex) ? hex : Default.Color,
    };
}
