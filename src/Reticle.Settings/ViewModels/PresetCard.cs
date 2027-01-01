using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

/// <summary>Kayıtlılar sayfasındaki tek bir nişangâh.</summary>
public sealed class PresetCard(MainViewModel main, int index, Preset preset, bool isActive) : ViewModelBase
{
    private Preset _preset = preset;

    public Preset Preset => _preset;
    public string Name => _preset.Name;
    public CrosshairDesign Design => _preset.Design;
    public CustomImage? Image => _preset.Image;
    public string ApplyLabel => $"{Localizer.Say(Text.Apply)}: {Name}";
    public string ShareLabel => $"{Localizer.Say(Text.Share)}: {Name}";

    public bool IsActive { get; private set => Set(ref field, value); } = isActive;

    public bool IsEditing { get; private set => Set(ref field, value); }

    /// <summary>Yeniden adlandırma kutusundaki metin.</summary>
    public string NameInput { get; set => Set(ref field, value); } = "";

    public void Apply() => main.Update(main.Config.Apply(index));

    public void BeginRename()
    {
        NameInput = Name;
        IsEditing = true;
    }

    public void EndRename()
    {
        if (!IsEditing)
            return;
        IsEditing = false;
        var name = NameInput?.Trim();
        if (!string.IsNullOrEmpty(name) && name != Name)
            main.Update(main.Config with { Presets = Replaced(_preset with { Name = name }) });
    }

    public void CancelRename() => IsEditing = false;

    public void ReplaceWithCurrent() => main.Update(main.Config with
    {
        Presets = Replaced(main.Shown.Capture(Name) ?? _preset),
        ActivePreset = index,
    });

    public void Delete()
    {
        var active = main.Config.ActivePreset;
        main.Update(main.Config with
        {
            Presets = [.. main.Config.Presets.Where((_, i) => i != index)],
            ActivePreset = active == index ? -1 : active > index ? active - 1 : active,
        });
    }

    internal void Refresh(Preset preset, bool isActive)
    {
        if (preset != _preset)
        {
            IsEditing = false;
            _preset = preset;
            Raise(nameof(Name));
            Raise(nameof(Design));
            Raise(nameof(Image));
            RefreshTexts();
        }
        IsActive = isActive;
    }

    internal void RefreshTexts()
    {
        Raise(nameof(ApplyLabel));
        Raise(nameof(ShareLabel));
    }

    private Preset[] Replaced(Preset next) => [.. main.Config.Presets.Select((p, i) => i == index ? next : p)];
}
