using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public class CrosshairRendererTests
{
    private const uint Green = 0xFF00FF00, Black = 0xFF000000;
    private static readonly CrosshairDesign Empty = new() { LineLength = 0 };

    /// <summary>Merkeze göre piksel; çift boyutta (0,0) merkezin sağ altındaki pikseldir.</summary>
    private static uint At(CrosshairBitmap b, int x, int y) => b.Pixels[(b.Size / 2 + y) * b.Size + b.Size / 2 + x];

    [Fact]
    public void Default_lines_are_crisp_and_placed_like_1_0_5()
    {
        var b = CrosshairRenderer.Render(CrosshairDesign.Default);
        // Boşluk, merkezdeki 2 px'lik kareden sonra başlar: 1 + 4 = 5. pikselden 13'e kadar.
        Assert.Equal(0u, At(b, 0, 0));
        Assert.Equal(0u, At(b, 3, 0));
        Assert.Equal(Black, At(b, 4, 0));
        Assert.Equal(Green, At(b, 5, 0));
        Assert.Equal(Green, At(b, 12, 0));
        Assert.Equal(Black, At(b, 13, 0));
        Assert.Equal(Black, At(b, 13, 1)); // kontur köşesi yuvarlanmaz
        Assert.Equal(Black, At(b, 8, 1));
        Assert.All(b.Pixels, p => Assert.Contains(p, new[] { 0u, Black, Green }));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Result_is_symmetric(int thickness)
    {
        var b = CrosshairRenderer.Render(new() { LineThickness = thickness, RingRadius = 18, RingSegments = 4, CenterSize = 6, CenterShape = CenterShape.Circle });
        Assert.Equal(thickness % 2, b.Size % 2);
        for (var y = 0; y < b.Size; y++)
            for (var x = 0; x < b.Size; x++)
            {
                Assert.Equal(b.Pixels[y * b.Size + x], b.Pixels[y * b.Size + b.Size - 1 - x]);
                Assert.Equal(b.Pixels[y * b.Size + x], b.Pixels[(b.Size - 1 - y) * b.Size + x]);
            }
    }

    [Fact]
    public void TStyle_removes_only_the_top_line()
    {
        var b = CrosshairRenderer.Render(new() { TStyle = true });
        Assert.Equal(0u, At(b, 0, -8));
        Assert.Equal(Green, At(b, 0, 7));
        Assert.Equal(Green, At(b, 7, 0));
        Assert.Equal(Green, At(b, -8, 0));
    }

    [Fact]
    public void Rotation_turns_lines_clockwise()
    {
        var b = CrosshairRenderer.Render(new() { TStyle = true, Rotation = 90 });
        Assert.Equal(0u, At(b, 7, 0)); // üstteki boş kol sağa geldi
        Assert.Equal(Green, At(b, 0, -8));
        var diagonal = CrosshairRenderer.Render(new() { Rotation = 45, Outline = 0 });
        Assert.Equal(0u, At(diagonal, 8, 0));
        Assert.Equal(Green, At(diagonal, 6, 6));
    }

    [Fact]
    public void Opacity_applies_to_fill_and_outline_premultiplied()
    {
        var b = CrosshairRenderer.Render(new() { Opacity = 50 });
        Assert.Equal(0x7F007F00u, At(b, 5, 0));
        Assert.Equal(0x7F000000u, At(b, 4, 0));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(16, 16)]
    public void Ring_has_one_gap_per_segment(int segments, int gaps)
    {
        var b = CrosshairRenderer.Render(Empty with { RingRadius = 30, RingSegments = segments, Outline = 0 });
        var on = Enumerable.Range(0, 720).Select(i =>
        {
            var a = i * Math.PI / 360;
            return At(b, (int)Math.Floor(30 * Math.Sin(a)), (int)Math.Floor(-30 * Math.Cos(a))) >> 24 > 100;
        }).ToArray();
        Assert.Equal(gaps, Enumerable.Range(0, 720).Count(i => on[i] && !on[(i + 1) % 720]));
    }

    [Theory]
    [InlineData(CenterShape.Square)]
    [InlineData(CenterShape.Circle)]
    [InlineData(CenterShape.Diamond)]
    [InlineData(CenterShape.Star)]
    [InlineData(CenterShape.Heart)]
    [InlineData(CenterShape.Roof)]
    [InlineData(CenterShape.Triangle)]
    [InlineData(CenterShape.Hexagon)]
    public void Every_center_shape_is_drawn_and_not_clipped(CenterShape shape)
    {
        var b = CrosshairRenderer.Render(Empty with { CenterShape = shape, CenterSize = 40, Outline = 3 });
        Assert.True(b.Pixels.Count(p => p == Green) > 200);
        for (var i = 0; i < b.Size; i++)
        {
            Assert.Equal(0u, b.Pixels[i]);
            Assert.Equal(0u, b.Pixels[(b.Size - 1) * b.Size + i]);
            Assert.Equal(0u, b.Pixels[i * b.Size]);
            Assert.Equal(0u, b.Pixels[i * b.Size + b.Size - 1]);
        }
    }

    [Fact]
    public void Roof_is_cut_at_the_bottom()
    {
        var b = CrosshairRenderer.Render(Empty with { CenterShape = CenterShape.Roof, CenterSize = 40, Outline = 0 });
        Assert.Equal(Green, At(b, 0, -8));
        Assert.Equal(0u, At(b, 0, 10));
    }

    [Fact]
    public void Odd_center_grows_one_pixel_to_stay_crisp_between_even_lines()
    {
        var b = CrosshairRenderer.Render(new() { CenterSize = 3, Outline = 0 });
        Assert.Equal(Green, At(b, 1, 1));
        Assert.Equal(0u, At(b, 2, 0));
        Assert.All(b.Pixels, p => Assert.Contains(p, new[] { 0u, Green }));
    }

    [Fact]
    public void Outline_can_have_its_own_color()
    {
        var b = CrosshairRenderer.Render(new() { OutlineColor = "#FF0000", Opacity = 50 });
        Assert.Equal(0x7F7F0000u, At(b, 4, 0));
        Assert.Equal(0x7F007F00u, At(b, 5, 0));
    }

    [Fact]
    public void Hollow_square_keeps_only_a_crisp_frame()
    {
        var b = CrosshairRenderer.Render(Empty with { CenterSize = 12, CenterFilled = false, CenterThickness = 2, Outline = 1 });
        Assert.Equal((Green, Green), (At(b, 5, 0), At(b, 4, 0)));
        Assert.Equal((Black, Black), (At(b, 6, 0), At(b, 3, 0))); // kontur içte de var
        Assert.Equal((0u, 0u), (At(b, 2, 0), At(b, 0, 0)));
        Assert.All(b.Pixels, p => Assert.Contains(p, new[] { 0u, Black, Green }));
    }

    [Theory]
    [InlineData(CenterShape.Square)]
    [InlineData(CenterShape.Circle)]
    [InlineData(CenterShape.Diamond)]
    [InlineData(CenterShape.Star)]
    [InlineData(CenterShape.Heart)]
    [InlineData(CenterShape.Triangle)]
    [InlineData(CenterShape.Hexagon)]
    public void Hollow_shapes_have_the_same_edge_but_an_empty_middle(CenterShape shape)
    {
        var filled = Empty with { CenterShape = shape, CenterSize = 40, Outline = 0 };
        var solid = CrosshairRenderer.Render(filled);
        var hollow = CrosshairRenderer.Render(filled with { CenterFilled = false, CenterThickness = 3 });
        Assert.Equal(Green, At(solid, 0, 0));
        Assert.Equal(0u, At(hollow, 0, 0));
        Assert.Equal(solid.Size, hollow.Size);
        var middle = solid.Size / 2 * solid.Size;
        int Left(CrosshairBitmap b) => Array.FindIndex(b.Pixels, middle, p => p != 0);
        Assert.Equal(Left(solid), Left(hollow));
    }

    [Fact]
    public void Hollow_diamond_is_as_thick_as_asked()
    {
        var b = CrosshairRenderer.Render(Empty with { CenterShape = CenterShape.Diamond, CenterSize = 40, CenterFilled = false, CenterThickness = 5, Outline = 0 });
        // 45 derecelik kenar yatayda √2 kat geniş görünür: 5 × 1,41 ≈ 7.
        var row = b.Pixels.Skip(b.Size / 2 * b.Size + b.Size / 2).Take(b.Size / 2);
        Assert.InRange(row.Sum(p => (p >> 24) / 255.0), 6.5, 7.6);
    }

    [Fact]
    public void Nothing_enabled_gives_a_blank_image()
    {
        var b = CrosshairRenderer.Render(Empty);
        Assert.True(b.Size > 0);
        Assert.All(b.Pixels, p => Assert.Equal(0u, p));
    }

    [Fact]
    public void Out_of_range_design_is_clamped() =>
        Assert.True(CrosshairRenderer.Render(new() { LineLength = int.MaxValue, Outline = int.MaxValue }).Size < 200);
}
