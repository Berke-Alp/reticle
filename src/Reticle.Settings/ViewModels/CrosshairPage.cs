using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

/// <summary>Düzenleyici ile özel nişangâh sayfasının ortak yanı: önizleme zemini ve preset olarak kaydetme.</summary>
public abstract class CrosshairPage : ViewModelBase
{
    protected CrosshairPage(MainViewModel main)
    {
        Main = main;
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.CrosshairVisible))
                Raise(nameof(PreviewOpacity));
            else if (e.PropertyName == nameof(MainViewModel.Config))
                Refresh();
        };
    }

    protected MainViewModel Main { get; }

    /// <summary>Önizlemenin arkasındaki oyun zeminleri: koyu, açık, çimen, tuğla, gökyüzü.</summary>
    public IReadOnlyList<string> Grounds { get; } = ["#131715", "#D9DEDB", "#3E6B45", "#8A4A42", "#4A6EA8"];

    public string Ground
    {
        get;
        set
        {
            if (value is not null)
                Set(ref field, value);
        }
    } = "#131715";

    /// <summary>Bu sayfadaki nişangâh ekranda değilken önizleme soluklaşır ama düzenlenebilir kalır.</summary>
    public abstract double PreviewOpacity { get; }

    public string ActiveName => Active?.Name ?? Localizer.Say(Text.Unsaved);

    public string ActiveNote => Localizer.Say(
        Active is null ? Text.UnsavedNote : CanUpdate ? Text.ChangedSinceSave : Text.Saved);

    public bool CanUpdate => Active is { } active && Capture(active.Name) is { } now && now != active;

    /// <summary>Etkin preset bu sayfanın türündense o; çizim sayfası görsel preset'ini değiştirmesin.</summary>
    protected Preset? Active => Main.Config.ActivePreset is >= 0 and var index && IsMine(Main.Config.Presets[index])
        ? Main.Config.Presets[index] : null;

    /// <summary>Sayfadaki nişangâhın preset hali; kaydedilecek bir şey yoksa null.</summary>
    public abstract Preset? Capture(string name);

    protected abstract bool IsMine(Preset preset);

    protected abstract void Refresh();

    /// <summary>Yeni preset olarak kaydeder ve ekrana getirir.</summary>
    public void SaveAsNew()
    {
        var presets = Main.Config.Presets;
        var name = FreeName(presets, number => string.Format(Localizer.Say(Text.NewPresetName), number), presets.Count + 1);
        if (Capture(name) is { } preset)
            Main.Update((Main.Config with { Presets = [.. presets, preset] }).Apply(presets.Count));
    }

    public void UpdateActive()
    {
        var index = Main.Config.ActivePreset;
        if (Active is { } active && Capture(active.Name) is { } now)
            Main.Update((Main.Config with { Presets = [.. Main.Config.Presets.Select((p, i) => i == index ? now : p)] }).Apply(index));
    }

    /// <summary>Numarayı, preset'lerin hiçbirinde olmayan bir ad çıkana kadar artırır.</summary>
    internal static string FreeName(IReadOnlyCollection<Preset> taken, Func<int, string> name, int number)
    {
        while (taken.Any(p => p.Name == name(number)))
            number++;
        return name(number);
    }

    protected static string Percent(int value) => Localizer.Language == "tr" ? $"%{value}" : $"{value}%";
}
