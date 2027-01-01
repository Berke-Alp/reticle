using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

/// <summary>Ayarlar sayfasındaki ekran seçimi: monitörlerin Windows'taki dizilişinin küçük haritası.</summary>
public sealed class ScreensViewModel : ViewModelBase
{
    private const double MaxWidth = 320, MaxHeight = 130;

    private readonly MainViewModel _main;

    public ScreensViewModel(MainViewModel main)
    {
        _main = main;
        main.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(MainViewModel.ConnectedScreens):
                    Rebuild();
                    break;
                case nameof(MainViewModel.Config) or nameof(MainViewModel.Language):
                    foreach (var tile in Tiles)
                        tile.Refresh();
                    break;
            }
        };
    }

    /// <summary>Tek monitörde seçecek bir şey yok.</summary>
    public bool IsAvailable => Tiles.Count > 1;

    public IReadOnlyList<ScreenTile> Tiles { get; private set; } = [];

    public double MapWidth { get; private set; }
    public double MapHeight { get; private set; }

    internal ScreenInfo? Shown => Screens.Shown(_main.ConnectedScreens, _main.Config.Screen);

    /// <summary>Ana ekran seçilirse yazılmaz ki Windows'ta ana ekran değişince nişangâh da taşınsın.</summary>
    internal void Choose(ScreenInfo screen) => _main.Update(_main.Config with { Screen = screen.IsMain ? null : screen.Id });

    private void Rebuild()
    {
        var screens = _main.ConnectedScreens;
        if (screens.Count > 0)
        {
            int left = screens.Min(s => s.Left), top = screens.Min(s => s.Top);
            int width = screens.Max(s => s.Left + s.Width) - left, height = screens.Max(s => s.Top + s.Height) - top;
            var scale = Math.Min(MaxWidth / width, MaxHeight / height);
            (MapWidth, MapHeight) = (width * scale, height * scale);
            Tiles = [.. screens.Select(s => new ScreenTile(this, s, (s.Left - left) * scale, (s.Top - top) * scale, s.Width * scale, s.Height * scale))];
        }
        else
        {
            Tiles = [];
        }
        Raise(null);
    }
}

/// <summary>Haritadaki tek bir monitör.</summary>
public sealed class ScreenTile(ScreensViewModel map, ScreenInfo screen, double left, double top, double width, double height) : ViewModelBase
{
    public double Left => left;
    public double Top => top;
    public double Width => width;
    public double Height => height;
    public string Name => screen.IsMain ? Localizer.Say(Text.MainScreen) : $"{Localizer.Say(Text.Screen)} {screen.Number}";
    public string SizeText => $"{screen.Width} × {screen.Height}";
    public string Label => $"{Name}, {SizeText}";

    public bool IsSelected
    {
        get => map.Shown == screen;
        set
        {
            if (value && !IsSelected)
                map.Choose(screen);
        }
    }

    internal void Refresh() => Raise(null);
}
