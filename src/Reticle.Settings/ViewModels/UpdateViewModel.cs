using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

/// <summary>Ayarlar sayfasındaki güncelleme satırı: tek düğme önce denetler, sonra kurar.</summary>
public sealed class UpdateViewModel : ViewModelBase
{
    private enum State { Idle, Checking, Downloading, UpToDate, Ready, Failed }

    private readonly MainViewModel _main;
    private readonly IUpdater _updater;
    private State _state;
    private int _percent;
    private string? _ready;

    public UpdateViewModel(MainViewModel main, IUpdater updater)
    {
        _main = main;
        _updater = updater;
        IsAvailable = updater.IsInstalled;
        _ready = updater.ReadyVersion;
        _state = _ready is null ? State.Idle : State.Ready;
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Language))
                RaiseAll();
        };
    }

    /// <summary>Kurulu olmayan kopyada satır gizlenir.</summary>
    public bool IsAvailable { get; }

    public bool CanPress => _state is not (State.Checking or State.Downloading);

    public bool HasFailed => _state == State.Failed;

    public string ButtonText => Localizer.Say(_state == State.Ready ? Text.UpdateRestart : Text.UpdateCheck);

    public string Note => _state switch
    {
        State.Checking => Localizer.Say(Text.UpdateChecking),
        State.Downloading => string.Format(Localizer.Say(Text.UpdateDownloading), _percent),
        State.UpToDate => Localizer.Say(Text.UpdateNone),
        State.Ready => string.Format(Localizer.Say(Text.UpdateReady), _ready),
        State.Failed => Localizer.Say(Text.UpdateFailed),
        _ => string.Format(Localizer.Say(Text.UpdateVersion), MainViewModel.Version),
    };

    public async Task Press()
    {
        if (!CanPress)
            return;
        try
        {
            if (_state == State.Ready)
            {
                _main.Flush();
                _updater.ApplyAndRestart();
                return;
            }
            Move(State.Checking);
            _ready = await _updater.DownloadAsync(ShowProgress);
            Move(_ready is null ? State.UpToDate : State.Ready);
        }
        catch (Exception) // Ağ, disk ve paket hatalarının hepsi kullanıcı için aynı: olmadı, yeniden dene.
        {
            Move(State.Failed);
        }
    }

    private void ShowProgress(int percent)
    {
        if (CanPress)
            return;
        _percent = percent;
        Move(State.Downloading);
    }

    private void Move(State state)
    {
        _state = state;
        RaiseAll();
    }

    private void RaiseAll()
    {
        Raise(nameof(CanPress));
        Raise(nameof(HasFailed));
        Raise(nameof(ButtonText));
        Raise(nameof(Note));
    }
}
