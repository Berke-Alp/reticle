using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class ScreensTests
{
    private static readonly ScreenInfo Main = new("ana", 1, 0, 0, 1920, 1080, IsMain: true);
    private static readonly ScreenInfo Left = new("sol", 2, -2560, 0, 2560, 1440, IsMain: false);
    private static readonly ScreenInfo Right = new("sağ", 3, 1920, 0, 1080, 1920, IsMain: false);
    private static readonly ScreenInfo[] All = [Left, Main, Right];

    private static string? Shown(ScreenInfo[] connected, string? chosen = null) => Screens.Shown(connected, chosen)?.Id;

    [Fact]
    public void The_main_screen_unless_told_otherwise()
    {
        Assert.Equal("ana", Shown(All));
        Assert.Equal("sol", Shown(All, "sol"));
    }

    [Fact]
    public void Falls_back_to_the_main_screen_while_the_chosen_one_is_unplugged()
    {
        Assert.Equal("ana", Shown([Right, Main], "sol"));
        Assert.Null(Shown([])); // uzak masaüstü kapanırken kısa süre ekran kalmayabilir
        Assert.Equal("sağ", Shown([Right])); // ana ekran bildirilmediyse eldeki
    }

    [Fact]
    public void This_computer_has_a_main_screen()
    {
        var screens = Screens.List();
        Assert.Single(screens, s => s.IsMain);
        Assert.All(screens, s => Assert.True(s.Width > 0 && s.Height > 0 && s.Id.Length > 0 && s.Number > 0));
        Assert.Equal(screens.Count, screens.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void The_choice_is_saved_with_the_settings()
    {
        Assert.Equal("sol", AppConfig.FromUtf8(new AppConfig { Screen = "sol" }.ToUtf8())!.Screen);
        Assert.Null(AppConfig.FromUtf8("{}"u8)!.Screen);
    }
}
