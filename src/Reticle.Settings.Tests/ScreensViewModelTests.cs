using Avalonia;
using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class ScreensViewModelTests
{
    private static readonly ScreenInfo Big = new("büyük", 1, -3840, 0, 3840, 2160, IsMain: false);
    private static readonly ScreenInfo Main = new("ana", 2, 0, 0, 1920, 1080, IsMain: true);

    private readonly FakeOverlay _overlay = new() { Visible = true };
    private readonly MainViewModel _main;
    private readonly ScreensViewModel _screens;

    public ScreensViewModelTests()
    {
        _main = new MainViewModel(new ConfigStore(Path.Combine(Path.GetTempPath(), "reticle-kullanilmaz")), new AppConfig(), _overlay, new AutoStart("yok", @"Software\ReticleTests\yok"), new FakeUpdater(), "en");
        _screens = _main.Settings.Screens;
    }

    [Fact]
    public void Hidden_with_a_single_screen()
    {
        Assert.False(_screens.IsAvailable);
        _main.ConnectedScreens = [Main];
        Assert.False(_screens.IsAvailable);
        _main.ConnectedScreens = [Big, Main];
        Assert.True(_screens.IsAvailable);
    }

    [Fact]
    public void The_map_is_a_scaled_copy_of_the_windows_arrangement()
    {
        _main.ConnectedScreens = [Big, Main];
        var (big, main) = (_screens.Tiles[0], _screens.Tiles[1]);
        Assert.Equal((0, 0), (big.Left, big.Top));
        Assert.Equal((2, 2), (big.Width / main.Width, big.Height / main.Height));
        Assert.Equal(big.Width, main.Left);
        Assert.Equal((_screens.MapWidth, _screens.MapHeight), (main.Left + main.Width, big.Height));
        Assert.True(_screens.MapWidth <= 320 && _screens.MapHeight <= 130);
        Assert.Equal(("Screen 1", "Main screen", "1920 × 1080"), (big.Name, main.Name, main.SizeText));
    }

    [Fact]
    public void Only_one_screen_is_chosen_at_a_time()
    {
        _main.ConnectedScreens = [Big, Main];
        var (big, main) = (_screens.Tiles[0], _screens.Tiles[1]);
        Assert.Equal((false, true), (big.IsSelected, main.IsSelected));
        big.IsSelected = true;
        main.IsSelected = false; // düğmeler birbirini kapatırken gelir, seçimi değiştirmez
        Assert.Equal("büyük", _overlay.Received[^1].Screen);
        Assert.Equal((true, false), (big.IsSelected, main.IsSelected));
        big.IsSelected = false;
        Assert.True(big.IsSelected);
        // Ana ekran yazılmaz ki Windows'ta ana ekran değişince nişangâh da taşınsın.
        main.IsSelected = true;
        Assert.Null(_main.Config.Screen);
        Assert.Equal((false, true), (big.IsSelected, main.IsSelected));
    }

    [Fact]
    public void The_image_page_shows_the_chosen_screen_and_reaches_its_corners()
    {
        Assert.Equal(new PixelSize(1920, 1080), _main.Image.Screen);
        _main.ConnectedScreens = [Big, Main];
        _main.Update(_main.Config with { Image = new("a.png"), UseImage = true });
        Assert.Equal(new PixelSize(1920, 1080), _main.Image.Screen);
        _screens.Tiles[0].IsSelected = true;
        Assert.Equal((new PixelSize(3840, 2160), "3840 × 2160"), (_main.Image.Screen, _main.Image.ScreenText));
        _main.Image.MoveTo(-9999, -9999);
        Assert.Equal((-1920, -1080), (_main.Image.X, _main.Image.Y));

        // Küçük ekrana geçince kenarda görünür ama büyük ekrandaki yeri unutulmaz.
        _screens.Tiles[1].IsSelected = true;
        Assert.Equal((-960, -540, "-960"), (_main.Image.X, _main.Image.Y, _main.Image.XText));
        _screens.Tiles[0].IsSelected = true;
        Assert.Equal((-1920, "-1920"), (_main.Image.X, _main.Image.XText));
    }
}
