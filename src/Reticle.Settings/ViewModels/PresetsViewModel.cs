using System.Collections.ObjectModel;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

public sealed class PresetsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;

    public PresetsViewModel(MainViewModel main)
    {
        _main = main;
        Sync();
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Config))
            {
                Sync();
            }
            else if (e.PropertyName == nameof(MainViewModel.Language))
            {
                Raise(nameof(CountText));
                foreach (var card in Cards)
                    card.RefreshTexts();
            }
        };
    }

    public ObservableCollection<PresetCard> Cards { get; } = [];

    public string CountText => string.Format(Localizer.Say(Text.PresetCount), Cards.Count);

    public bool IsEmpty => Cards.Count == 0;

    public void SaveCurrent() => _main.Editor.SaveAsNew();

    /// <summary>Kartları yeniden kurmak yerine değişenleri günceller; sürgü sürüklerken hiçbiri değişmez.</summary>
    private void Sync()
    {
        var presets = _main.Config.Presets;
        var before = Cards.Count;
        while (Cards.Count > presets.Count)
            Cards.RemoveAt(Cards.Count - 1);
        for (var i = 0; i < presets.Count; i++)
        {
            var isActive = i == _main.Config.ActivePreset;
            if (i < Cards.Count)
                Cards[i].Refresh(presets[i], isActive);
            else
                Cards.Add(new PresetCard(_main, i, presets[i], isActive));
        }
        if (Cards.Count == before)
            return;
        Raise(nameof(CountText));
        Raise(nameof(IsEmpty));
    }
}
