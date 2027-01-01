using System.Security;
using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

/// <summary>Dil, Windows ile başlatma, göster/gizle kısayolu ve güncellemeler.</summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly AutoStart _autoStart;
    private (Text Message, Hotkey Tried)? _problem;

    public SettingsViewModel(MainViewModel main, AutoStart autoStart, IUpdater updater)
    {
        _main = main;
        _autoStart = autoStart;
        Screens = new ScreensViewModel(main);
        Updates = new UpdateViewModel(main, updater);
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Language))
                Raise(nameof(Language));
            if (e.PropertyName is nameof(MainViewModel.Language) or nameof(MainViewModel.HotkeyBroken))
                RaiseShortcut();
        };
    }

    public ScreensViewModel Screens { get; }

    public UpdateViewModel Updates { get; }

    public string Language
    {
        get => _main.Language;
        set => _main.Update(_main.Config with { Language = value });
    }

    public bool StartWithWindows
    {
        get
        {
            try
            {
                return _autoStart.IsEnabled;
            }
            catch (Exception e) when (IsDenied(e))
            {
                return false;
            }
        }
        set
        {
            try
            {
                _autoStart.IsEnabled = value;
            }
            catch (Exception e) when (IsDenied(e))
            {
                // Kayıt kilitliyse anahtar aşağıda gerçek durumuna döner.
            }
            Raise();
        }
    }

    public bool IsListening { get; private set; }

    public string ShortcutText => IsListening ? Localizer.Say(Text.PressKeys) : HotkeyText.Format(_main.Config.Hotkey);

    public string ShortcutNote => Problem is var (message, tried)
        ? string.Format(Localizer.Say(message), HotkeyText.Format(tried))
        : Localizer.Say(Text.ShortcutNote);

    public bool HasShortcutWarning => Problem is not null;

    private (Text Message, Hotkey Tried)? Problem =>
        IsListening ? null
        : _problem ?? (_main.HotkeyBroken ? (Text.ShortcutUnavailable, _main.Config.Hotkey) : null);

    public void Listen()
    {
        _problem = null;
        IsListening = true;
        RaiseShortcut();
    }

    public void StopListening()
    {
        if (!IsListening)
            return;
        IsListening = false;
        RaiseShortcut();
    }

    /// <summary>Basılan tuşları yeni kısayol yapar; olmuyorsa nedenini söyler ve eskisini korur.</summary>
    public void Capture(Hotkey hotkey)
    {
        IsListening = false;
        _problem = null;
        if (hotkey.Modifiers == 0 && !WorksAlone(hotkey.Key))
            _problem = (Text.ShortcutNeedsModifier, hotkey);
        // Aynı kısayol da yeniden denenir: o arada boşalmış olabilir.
        else if (_main.Update(_main.Config with { Hotkey = hotkey }) == SendResult.HotkeyTaken && hotkey != _main.Config.Hotkey)
            _problem = (_main.HotkeyBroken ? Text.ShortcutUnavailable : Text.ShortcutTaken, hotkey);
        RaiseShortcut();
    }

    public void ResetShortcut() => Capture(Hotkey.Default);

    /// <summary>F1–F24; Windows tek başına F12'yi hata ayıklayıcılara ayırır.</summary>
    private static bool WorksAlone(uint key) => key is >= 0x70 and <= 0x87 and not 0x7B;

    private static bool IsDenied(Exception e) => e is UnauthorizedAccessException or SecurityException or IOException;

    private void RaiseShortcut()
    {
        Raise(nameof(IsListening));
        Raise(nameof(ShortcutText));
        Raise(nameof(ShortcutNote));
        Raise(nameof(HasShortcutWarning));
    }
}
