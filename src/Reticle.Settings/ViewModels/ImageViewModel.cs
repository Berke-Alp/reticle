using System.Globalization;
using Avalonia;
using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

/// <summary>Özel nişangâh sayfası: kullanıcının PNG'si, ekrandaki yeri, boyutu ve opaklığı.</summary>
public sealed class ImageViewModel : CrosshairPage
{
    private readonly ConfigStore _store;
    private PixelSize _typedFor;

    public ImageViewModel(MainViewModel main, ConfigStore store) : base(main)
    {
        _store = store;
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.ConnectedScreens))
                Refresh();
        };
        XText = Show(X);
        YText = Show(Y);
        Sliders =
        [
            new(() => Localizer.Say(Text.Size), CustomImage.MinSize, () => CustomImage.MaxSize,
                () => Image?.Size ?? 100, v => Change(image => image with { Size = v }), Percent, () => HasImage),
            new(() => Localizer.Say(Text.Opacity), CustomImage.MinOpacity, () => 100,
                () => Image?.Opacity ?? 100, v => Change(image => image with { Opacity = v }), Percent, () => HasImage),
        ];
    }

    public CustomImage? Image => Main.Config.Image;

    public bool HasImage => Image is not null;

    public bool NoImage => !HasImage;

    public string ImageName => Image is null ? Localizer.Say(Text.NoImage)
        : Image.Name.Length > 0 ? Image.Name : Path.GetFileName(Image.Path);

    /// <summary>Kapalıyken çizim gösterilir, görsel unutulmaz.</summary>
    public bool UseImage
    {
        get => Main.Config.UseImage;
        set
        {
            if (value != UseImage && HasImage)
                Main.Update(Main.Config with { UseImage = value });
            else
                Raise(); // Açılamadıysa anahtar eski yerine dönsün.
        }
    }

    public bool ImageRejected { get; private set => Set(ref field, value); }

    public IReadOnlyList<SettingSlider> Sliders { get; }

    public override double PreviewOpacity => UseImage && Main.CrosshairVisible ? 1 : 0.35;

    /// <summary>Nişangâhın göründüğü ekranın piksel boyutu.</summary>
    public PixelSize Screen => Screens.Shown(Main.ConnectedScreens, Main.Config.Screen) is { } screen
        ? new PixelSize(screen.Width, screen.Height) : new PixelSize(1920, 1080);

    public string ScreenText => $"{Screen.Width} × {Screen.Height}";

    /// <summary>Daha büyük bir ekranda konduysa bu ekranın kenarında görünür; asıl yeri oynatılana kadar saklanır.</summary>
    public int X => LimitX(Image?.X ?? 0);
    public int Y => LimitY(Image?.Y ?? 0);

    /// <summary>Kutudaki metin; yalnızca tam bir sayı olduğunda uygulanır.</summary>
    public string XText
    {
        get;
        set
        {
            if (Set(ref field, value ?? "") && TryRead(field, out var x) && LimitX(x) != X)
                MoveTo(x, Y);
        }
    }

    public string YText
    {
        get;
        set
        {
            if (Set(ref field, value ?? "") && TryRead(field, out var y) && LimitY(y) != Y)
                MoveTo(X, y);
        }
    }

    public bool CanSave => HasImage;

    /// <summary>Görselin ortası ekranın dışına çıkamaz.</summary>
    public void MoveTo(int x, int y) => Change(image => image with { X = LimitX(x), Y = LimitY(y) });

    public void Nudge(int x, int y) => MoveTo(X + x, Y + y);

    public void ToCenter() => MoveTo(0, 0);

    /// <summary>Kutudan çıkınca: yarım kalan veya sınırı aşan metin yerine geçerli değeri gösterir.</summary>
    public void TidyPosition()
    {
        XText = Show(X);
        YText = Show(Y);
    }

    public void UseFile(string file)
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
            Main.Update(Main.Config with { Image = new CustomImage(copy, Path.GetFileName(file)), UseImage = true });
        ImageRejected = copy is null;
    }

    public void Remove() => Main.Update(Main.Config with
    {
        Image = null,
        UseImage = false,
        ActivePreset = Active is null ? Main.Config.ActivePreset : -1,
    });

    public override Preset? Capture(string name) => Image is null ? null : new Preset(name, CrosshairDesign.Default, Image);

    protected override bool IsMine(Preset preset) => preset.Image is not null;

    protected override void Refresh()
    {
        ImageRejected = false;
        // Kullanıcı yazarken, yazdığı değer uygulanmışsa kutuya dokunma. Ekran değiştiyse sınırlar da değişmiştir.
        var screenChanged = _typedFor != Screen;
        _typedFor = Screen;
        if (screenChanged || !TryRead(XText, out var x) || LimitX(x) != X)
            XText = Show(X);
        if (screenChanged || !TryRead(YText, out var y) || LimitY(y) != Y)
            YText = Show(Y);
        foreach (var slider in Sliders)
            slider.Refresh();
        Raise(null);
    }

    private void Change(Func<CustomImage, CustomImage> change)
    {
        if (Image is { } image && change(image) is var next && next != image)
            Main.Update(Main.Config with { Image = next });
    }

    private int LimitX(int x) => Math.Clamp(x, -Screen.Width / 2, Screen.Width / 2);
    private int LimitY(int y) => Math.Clamp(y, -Screen.Height / 2, Screen.Height / 2);

    private static bool TryRead(string text, out int value) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

    private static string Show(int value) => value.ToString(CultureInfo.InvariantCulture);
}
