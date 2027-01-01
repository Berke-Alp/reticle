using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class ImageViewModelTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("reticle-test-").FullName;
    private readonly FakeOverlay _overlay = new() { Visible = true };
    private readonly MainViewModel _main;
    private readonly ImageViewModel _page;

    public ImageViewModelTests()
    {
        _main = new MainViewModel(new ConfigStore(Path.Combine(_folder, "data")), new AppConfig(), _overlay, new AutoStart("yok", @"Software\ReticleTests\yok"), new FakeUpdater(), "en");
        _page = _main.Image;
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private CustomImage? Sent => _overlay.Received[^1].ShownImage;

    private void Pick(string name = "nişan.png")
    {
        var source = Path.Combine(_folder, name);
        File.WriteAllBytes(source, Png(32, 16));
        _page.UseFile(source);
        File.Delete(source); // asıl dosya silinse de görsel kalmalı
    }

    [Fact]
    public void Picking_a_file_shows_it_in_the_center()
    {
        Assert.Equal((false, false, "No image selected"), (_page.HasImage, _page.UseImage, _page.ImageName));
        Pick();
        Assert.True(File.Exists(Sent!.Path));
        Assert.Equal(("nişan.png", 0, 0, 100, 100), (Sent.Name, Sent.X, Sent.Y, Sent.Size, Sent.Opacity));
        Assert.Equal((true, true, false), (_page.HasImage, _page.UseImage, _page.ImageRejected));
    }

    [Fact]
    public void Turning_it_off_brings_the_drawing_back_and_keeps_the_image()
    {
        Pick();
        _page.MoveTo(30, -20);
        _page.UseImage = false;
        Assert.Null(Sent);
        Assert.Equal((true, 30), (_page.HasImage, _main.Config.Image!.X));
        _page.UseImage = true;
        Assert.Equal((30, -20), (Sent!.X, Sent.Y));
    }

    [Fact]
    public void Removing_forgets_it()
    {
        _page.UseImage = true; // görsel yokken açılamaz
        Assert.False(_page.UseImage);
        Pick();
        _page.Remove();
        Assert.Equal((false, false, null), (_page.HasImage, _page.UseImage, _main.Config.Image));
        Pick();
        _page.SaveAsNew();
        _page.Remove();
        Assert.Equal((-1, 1, "Unsaved crosshair"), (_main.Config.ActivePreset, _main.Config.Presets.Count, _page.ActiveName));
    }

    [Fact]
    public void Moving_stops_at_the_screen_edges()
    {
        Pick();
        _main.ConnectedScreens = [new("x", 1, 0, 0, 2560, 1440, IsMain: true)];
        _page.Nudge(1, 0);
        _page.Nudge(0, -10);
        Assert.Equal((1, -10), (Sent!.X, Sent.Y));
        _page.MoveTo(5000, -5000);
        Assert.Equal((1280, -720), (Sent!.X, Sent.Y));
        _page.ToCenter();
        Assert.Equal((0, 0), (Sent!.X, Sent.Y));
    }

    [Fact]
    public void Position_can_be_typed()
    {
        Pick();
        _page.XText = "-";
        Assert.Equal(("-", 0), (_page.XText, Sent!.X)); // yarım metin silinmez
        _page.XText = "-120";
        _page.YText = "9999";
        Assert.Equal((-120, 540), (Sent!.X, Sent.Y));
        Assert.Equal("9999", _page.YText); // yazarken kutuya dokunulmaz
        _page.TidyPosition();
        Assert.Equal(("-120", "540"), (_page.XText, _page.YText));
        _page.YText = "abc";
        _page.TidyPosition();
        Assert.Equal("540", _page.YText);
        _page.MoveTo(7, 8);
        Assert.Equal(("7", "8"), (_page.XText, _page.YText));
    }

    [Fact]
    public void Size_and_opacity_have_their_own_sliders()
    {
        Assert.False(_page.Sliders[0].IsEnabled);
        Pick();
        _page.Sliders[0].Value = 250;
        _page.Sliders[1].Value = 40;
        Assert.Equal((250, 40, 100), (Sent!.Size, Sent.Opacity, _main.Config.Current.Opacity));
        Assert.Equal(("Size", "250%", 10, 400), (_page.Sliders[0].Label, _page.Sliders[0].Display, _page.Sliders[0].Minimum, _page.Sliders[0].Maximum));
    }

    [Fact]
    public void Saved_and_updated_as_a_preset()
    {
        Assert.False(_page.CanSave);
        Pick();
        Assert.Equal((true, "Unsaved crosshair"), (_page.CanSave, _page.ActiveName));
        _page.SaveAsNew();
        Assert.Equal(("Crosshair 1", "Saved", false), (_page.ActiveName, _page.ActiveNote, _page.CanUpdate));
        _page.Nudge(1, 0);
        Assert.True(_page.CanUpdate);
        _page.UpdateActive();
        Assert.Equal(1, _main.Config.Presets[0].Image!.X);
        Assert.Equal("Unsaved crosshair", _main.Editor.ActiveName);
    }

    [Fact]
    public void Unusable_images_are_rejected_and_nothing_changes()
    {
        Pick();
        var before = _main.Config;
        var file = Path.Combine(_folder, "x.png");
        foreach (var content in new[] { "png değil"u8.ToArray(), Png(1025, 10), [] })
        {
            File.WriteAllBytes(file, content);
            _page.UseFile(file);
            Assert.True(_page.ImageRejected);
            Assert.Same(before, _main.Config);
        }
        _page.UseFile(Path.Combine(_folder, "yok.png"));
        Assert.True(_page.ImageRejected);
        Pick();
        Assert.False(_page.ImageRejected);
    }

    /// <summary>Boyut kontrolüne yetecek kadar PNG: imza ve IHDR.</summary>
    private static byte[] Png(int width, int height) =>
        [0x89, .. "PNG\r\n\x1A\n"u8, 0, 0, 0, 13, .. "IHDR"u8,
         (byte)(width >> 24), (byte)(width >> 16), (byte)(width >> 8), (byte)width,
         (byte)(height >> 24), (byte)(height >> 16), (byte)(height >> 8), (byte)height, 8, 6, 0, 0, 0];
}
