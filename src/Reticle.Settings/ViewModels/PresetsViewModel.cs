using System.Collections.ObjectModel;
using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

public sealed class PresetsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly ConfigStore _store;
    private Func<string>? _result;

    public PresetsViewModel(MainViewModel main, ConfigStore store)
    {
        _main = main;
        _store = store;
        Sync();
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Config))
            {
                Tell(null);
                Sync();
            }
            else if (e.PropertyName == nameof(MainViewModel.Page))
            {
                Tell(null);
            }
            else if (e.PropertyName == nameof(MainViewModel.Language))
            {
                Raise(nameof(CountText));
                Raise(nameof(Note));
                foreach (var card in Cards)
                    card.RefreshTexts();
            }
        };
    }

    public ObservableCollection<PresetCard> Cards { get; } = [];

    public string CountText => string.Format(Localizer.Say(Text.PresetCount), Cards.Count);

    public bool IsEmpty => Cards.Count == 0;

    /// <summary>Son paylaşma işleminin sonucu; yoksa kayıtlı nişangâh sayısı.</summary>
    public string Note => _result?.Invoke() ?? CountText;

    public bool NoteIsWarning { get; private set => Set(ref field, value); }

    /// <summary>Kaydetme penceresinde önerilecek, Windows'un kabul ettiği dosya adı.</summary>
    public static string FileNameFor(string preset)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string([.. preset.Select(c => invalid.Contains(c) ? '_' : c)]).Trim(' ', '.');
        return name.Length > 0 ? name : AppInfo.Name;
    }

    public void Export(PresetCard card, string file) => Export([card.Preset], file);

    public void ExportAll(string file) => Export(_main.Config.Presets, file);

    private void Export(IEnumerable<Preset> presets, string file)
    {
        var name = Path.GetFileName(file);
        try
        {
            ConfigStore.Export(presets, file);
            Tell(() => string.Format(Localizer.Say(Text.SavedTo), name));
        }
        catch (MissingImageException e)
        {
            Tell(() => string.Format(Localizer.Say(Text.ExportImageMissing), e.Preset), warning: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tell(() => string.Format(Localizer.Say(Text.ExportFailed), name), warning: true);
        }
    }

    /// <summary>Dosyadakileri sona ekler; var olanlara ve ekrandaki nişangâha dokunmaz.</summary>
    public void Import(string file)
    {
        IReadOnlyList<Preset>? added = null;
        try
        {
            added = _store.ReadShared(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Okunamayan dosya da bozuk dosya gibi bildirilir.
        }
        if (added is null)
        {
            Tell(() => Localizer.Say(Text.ImportFailed), warning: true);
            return;
        }
        var all = _main.Config.Presets.ToList();
        foreach (var preset in added)
            all.Add(preset with { Name = CrosshairPage.FreeName(all, n => n == 1 ? preset.Name : $"{preset.Name} {n}", 1) });
        _main.Update(_main.Config with { Presets = all });
        Tell(() => string.Format(Localizer.Say(Text.PresetsAdded), added.Count));
    }

    public void SaveCurrent() => _main.Shown.SaveAsNew();

    /// <summary>Kartları yeniden kurmak yerine değişenleri günceller; sürgü sürüklerken hiçbiri değişmez.</summary>
    private void Sync()
    {
        var presets = _main.Config.Presets;
        var before = Cards.Count;
        while (Cards.Count > presets.Count)
            Cards.RemoveAt(Cards.Count - 1);
        for (var i = 0; i < presets.Count; i++)
        {
            var isActive = _main.Config.IsOnScreen(i);
            if (i < Cards.Count)
                Cards[i].Refresh(presets[i], isActive);
            else
                Cards.Add(new PresetCard(_main, i, presets[i], isActive));
        }
        if (Cards.Count == before)
            return;
        Raise(nameof(CountText));
        Raise(nameof(Note));
        Raise(nameof(IsEmpty));
    }

    /// <param name="result">Null ise sayıya döner. Dil değişince yeniden okunsun diye metin değil fonksiyon.</param>
    private void Tell(Func<string>? result, bool warning = false)
    {
        if (result is null && _result is null)
            return;
        _result = result;
        NoteIsWarning = warning;
        Raise(nameof(Note));
    }
}
