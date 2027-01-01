using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public class CrosshairDesignTests
{
    [Fact]
    public void Defaults_match_spec()
    {
        var d = CrosshairDesign.Default;
        Assert.Equal((8, 2, 4, 0, false), (d.LineLength, d.LineThickness, d.Gap, d.Rotation, d.TStyle));
        Assert.Equal((CenterShape.Square, 0), (d.CenterShape, d.CenterSize));
        Assert.Equal((0, 2, 1, 30), (d.RingRadius, d.RingThickness, d.RingSegments, d.RingGapDegrees));
        Assert.Equal((1, 100, "#00FF00"), (d.Outline, d.Opacity, d.Color));
        Assert.Equal((true, 2, "#000000"), (d.CenterFilled, d.CenterThickness, d.OutlineColor));
        Assert.Null(d.ImagePath);
    }

    [Theory]
    [InlineData(-999, 0, 1, 0, 0, 0, 0, 1, 1, 5, 0, 10)]
    [InlineData(999, 40, 10, 20, 359, 40, 60, 10, 16, 20, 3, 100)]
    public void Clamped_pulls_every_field_into_range(
        int v, int length, int thickness, int gap, int rotation, int center,
        int radius, int ringThickness, int segments, int ringGap, int outline, int opacity)
    {
        var d = new CrosshairDesign
        {
            LineLength = v, LineThickness = v, Gap = v, Rotation = v, CenterSize = v, RingRadius = v,
            RingThickness = v, RingSegments = v, RingGapDegrees = v, Outline = v, Opacity = v,
            CenterShape = (CenterShape)v, Color = "bozuk",
            CenterThickness = v, OutlineColor = "bozuk",
        }.Clamped();

        Assert.Equal((length, thickness, gap, rotation, center),
            (d.LineLength, d.LineThickness, d.Gap, d.Rotation, d.CenterSize));
        Assert.Equal((radius, ringThickness, segments, ringGap, outline, opacity),
            (d.RingRadius, d.RingThickness, d.RingSegments, d.RingGapDegrees, d.Outline, d.Opacity));
        Assert.Equal(CenterShape.Square, d.CenterShape);
        Assert.Equal(("#00FF00", "#000000"), (d.Color, d.OutlineColor));
        Assert.Equal(thickness, d.CenterThickness);
    }

    [Theory]
    [InlineData(1, 80)]
    [InlineData(4, 80)]
    [InlineData(8, 40)]
    [InlineData(16, 20)]
    public void Ring_gap_never_swallows_the_ring(int segments, int gap) =>
        Assert.Equal(gap, new CrosshairDesign { RingSegments = segments, RingGapDegrees = 80 }.Clamped().RingGapDegrees);

    [Theory]
    [InlineData("a6ff4d", "#A6FF4D")]
    [InlineData(" #40e0d0 ", "#40E0D0")]
    public void TryParseHex_normalizes(string input, string expected)
    {
        Assert.True(Palette.TryParseHex(input, out var hex));
        Assert.Equal(expected, hex);
    }

    [Theory]
    [InlineData("#12")]
    [InlineData("zzzzzz")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("#1234567")]
    public void TryParseHex_rejects_invalid(string? input) => Assert.False(Palette.TryParseHex(input, out _));

    [Fact]
    public void Palettes_are_complete()
    {
        Assert.Equal(24, Palette.Colors.Distinct().Count());
        Assert.Equal(["#FFFFFF", "#00FF00", "#FFFF00", "#FF0000", "#40E0D0", "#FF8C00", "#FF69B4"], Palette.Legacy);
        Assert.All(Palette.Legacy, c => Assert.Contains(c, Palette.Colors));
        Assert.Contains(CrosshairDesign.Default.OutlineColor, Palette.Colors); // siyaha geri dönülebilsin
    }
}
