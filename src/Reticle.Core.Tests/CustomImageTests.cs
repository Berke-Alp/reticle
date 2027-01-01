using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class CustomImageTests
{
    [Fact]
    public void Image_settings_survive_the_trip_to_the_overlay()
    {
        var image = new CustomImage(@"C:\a\b.png", "nişan.png", X: -120, Y: 45, Size: 250, Opacity: 60);
        var sent = new AppConfig(UseImage: true) { Image = image, Presets = [new("Resim", new(), image), new("Çizim", new())] };
        var received = AppConfig.FromUtf8(sent.ToUtf8())!;
        Assert.Equal(image, received.ShownImage);
        Assert.Equal([image, null], received.Presets.Select(p => p.Image));
        Assert.Null((received with { UseImage = false }).ShownImage);
    }

    [Fact]
    public void Values_out_of_range_are_repaired()
    {
        var c = AppConfig.FromUtf8("""
            { "UseImage": true, "Image": { "Path": "a.png", "X": 999999, "Y": -999999, "Size": 0, "Opacity": 500 },
              "Presets": [{ "Name": "A", "Design": {}, "Image": { "Path": null } }] }
            """u8)!;
        Assert.Equal(new CustomImage("a.png", "", CustomImage.MaxOffset, -CustomImage.MaxOffset, 10, 100), c.ShownImage);
        Assert.Null(c.Presets[0].Image);
    }

    [Fact]
    public void Using_an_image_that_is_not_there_is_turned_off()
    {
        var c = AppConfig.FromUtf8("""{ "UseImage": true, "Image": { "Path": "" } }"""u8)!;
        Assert.Equal((null, false), (c.Image, c.UseImage));
    }

    /// <summary>1.0.0'da görsel, çizimin bir ayarıydı ve opaklığı onunla ortaktı.</summary>
    [Fact]
    public void Images_saved_by_the_first_release_are_moved()
    {
        var c = AppConfig.FromUtf8("""
            { "Current": { "Gap": 9, "Opacity": 70, "ImagePath": "C:\\x\\a.png" },
              "Presets": [{ "Name": "R", "Design": { "Opacity": 50, "ImagePath": "C:\\x\\b.png" } }, { "Name": "Ç", "Design": { "Gap": 3 } }],
              "ActivePreset": 0 }
            """u8)!;
        Assert.Equal(new CustomImage(@"C:\x\a.png", "a.png", Opacity: 70), c.ShownImage);
        Assert.Equal((9, null), (c.Current.Gap, c.Current.ImagePath));
        Assert.Equal(new Preset("R", new(), new CustomImage(@"C:\x\b.png", "b.png", Opacity: 50)), c.Presets[0]);
        Assert.Equal(new Preset("Ç", new() { Gap = 3 }), c.Presets[1]);
        Assert.Equal(0, c.ActivePreset);
        Assert.DoesNotContain("ImagePath", System.Text.Encoding.UTF8.GetString(c.ToUtf8()));
    }

    [Fact]
    public void Applying_a_preset_changes_only_its_own_side()
    {
        var image = new CustomImage("a.png", X: 5);
        var c = new AppConfig { Current = new() { Gap = 9 }, Presets = [new("Resim", new(), image), new("Çizim", new() { Gap = 2 })] };
        var withImage = c.Apply(0);
        Assert.Equal((image, 9, 0), (withImage.ShownImage, withImage.Current.Gap, withImage.ActivePreset));
        var drawn = withImage.Apply(1);
        Assert.Equal((null, image, 2, 1), (drawn.ShownImage, drawn.Image, drawn.Current.Gap, drawn.ActivePreset));
    }

    [Theory]
    // ortada, kaydırılmış, büyütülmüş, tek sayılı boyut
    [InlineData(0, 0, 100, 944, 532, 32, 16)]
    [InlineData(-200, 15, 100, 744, 547, 32, 16)]
    [InlineData(0, 0, 250, 920, 520, 80, 40)]
    [InlineData(0, 0, 10, 958, 539, 3, 2)]
    [InlineData(0, 0, 400, 896, 508, 128, 64)]
    public void Placed_around_the_center_of_the_screen(int x, int y, int size, int left, int top, int width, int height)
    {
        var image = new CustomImage("a.png", X: x, Y: y, Size: size);
        Assert.Equal(new Placement(left, top, width, height), image.Place(32, 16, 1920, 1080));
    }

    [Fact]
    public void Never_leaves_the_screen_completely()
    {
        var image = new CustomImage("a.png", X: 5000, Y: -5000);
        Assert.Equal(new Placement(1904, -8, 32, 16), image.Place(32, 16, 1920, 1080));
        Assert.Equal(new Placement(0, 1079, 1, 1), new CustomImage("a.png", X: -960, Y: 540).Place(1, 1, 1920, 1080));
    }

    [Fact]
    public void Only_the_part_on_the_screen_is_drawn()
    {
        Assert.Equal(new Placement(0, 0, 1920, 1080), new Placement(-500, -200, 3000, 2000).Within(1920, 1080));
        Assert.Equal(new Placement(1904, 0, 16, 8), new Placement(1904, -8, 32, 16).Within(1920, 1080));
        Assert.Equal(new Placement(5, 6, 7, 8), new Placement(5, 6, 7, 8).Within(1920, 1080));
    }
}
