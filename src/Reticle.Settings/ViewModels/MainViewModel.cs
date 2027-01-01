using Avalonia.Threading;
using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Settings.ViewModels;

public enum Page { Editor, Image, Presets, Settings, About }

/// <summary>Ayarların tek sahibi: her değişiklik buradan overlay'e ve diske gider.</summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly ConfigStore _store;
    private readonly IOverlay _overlay;
    private readonly string _windowsLanguage;
    private readonly DispatcherTimer _saveTimer;
    private bool? _overlayVisible;

    public MainViewModel(ConfigStore store, AppConfig config, IOverlay overlay, AutoStart autoStart, IUpdater updater, string windowsLanguage)
    {
        _store = store;
        _overlay = overlay;
        _windowsLanguage = windowsLanguage;
        Config = config;
        Localizer.Language = Language;
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _saveTimer.Tick += (_, _) => SaveNow();
        Editor = new EditorViewModel(this);
        Image = new ImageViewModel(this, store);
        Presets = new PresetsViewModel(this, store);
        Settings = new SettingsViewModel(this, autoStart, updater);
    }

    public EditorViewModel Editor { get; }
    public ImageViewModel Image { get; }
    public PresetsViewModel Presets { get; }
    public SettingsViewModel Settings { get; }

    /// <summary>Ekrandaki nişangâhın sayfası.</summary>
    public CrosshairPage Shown => Config.ShownImage is null ? Editor : Image;

    public AppConfig Config { get; private set; }

    /// <summary>Takılı monitörler; pencere açılınca ve düzen değişince yenilenir.</summary>
    public IReadOnlyList<ScreenInfo> ConnectedScreens
    {
        get;
        set
        {
            field = value;
            Raise();
        }
    } = [];

    public string Language => Config.Language ?? _windowsLanguage;

    public Page Page
    {
        get;
        set
        {
            if (Set(ref field, value))
                Raise(nameof(PageTitle));
        }
    }

    public string PageTitle => Localizer.Say(Page switch
    {
        Page.Editor => Text.Editor,
        Page.Image => Text.CustomCrosshair,
        Page.Presets => Text.Presets,
        Page.Settings => Text.Settings,
        _ => Text.About,
    });

    public string VersionText => string.Format(Localizer.Say(Text.AboutVersion), Version);

    public static string Version { get; } = typeof(AppInfo).Assembly.GetName().Version!.ToString(3);

    /// <summary>Kayıtlı kısayol başka programda olduğu için şu an çalışmıyor.</summary>
    public bool HotkeyBroken { get; private set => Set(ref field, value); }

    public bool SaveFailed { get; private set => Set(ref field, value); }

    /// <summary>Üst çubuktaki anahtar. Overlay kapalıyken açılırsa overlay'i başlatır.</summary>
    public bool CrosshairVisible
    {
        get => _overlayVisible == true;
        set
        {
            if (value == CrosshairVisible)
                return;
            // Kısayol az önce değiştirmiş olabilir; bildiğimize değil overlay'e bakılır.
            var visible = _overlay.IsVisible();
            if (visible is null)
                _overlay.Start(); // Açılınca RefreshVisibility fark eder.
            SetOverlayVisible(visible is null || visible == value ? visible : _overlay.ToggleVisibility());
            Raise();
        }
    }

    /// <summary>Pencere açılırken bir kez çağrılır.</summary>
    public void Connect()
    {
        // İlk açılışta eski sürümden aktarılanlar da kaydedilsin; overlay aynı dosyayı okuyacak.
        if (!_store.Exists)
            SaveNow();
        RefreshVisibility();
        if (_overlayVisible is null)
            _overlay.Start();
    }

    /// <summary>Kısayol veya tray değişikliklerini ve overlay'in açılıp kapanmasını yakalar.</summary>
    public void RefreshVisibility()
    {
        var wasRunning = _overlayVisible is not null;
        SetOverlayVisible(_overlay.IsVisible());
        if (!wasRunning && _overlayVisible is not null)
            Send(Config);
    }

    /// <summary>Değişikliği hemen uygular, diske gecikmeyle yazar.</summary>
    public SendResult Update(AppConfig next)
    {
        var result = Send(next);
        if (result == SendResult.HotkeyTaken)
            next = next with { Hotkey = Config.Hotkey };
        Config = next;
        var newLanguage = Localizer.Language != Language;
        Localizer.Language = Language;
        Raise(nameof(Config));
        if (newLanguage)
        {
            Raise(nameof(Language));
            Raise(nameof(PageTitle));
            Raise(nameof(VersionText));
        }
        _saveTimer.Stop();
        _saveTimer.Start();
        return result;
    }

    /// <summary>Bekleyen kayıt varsa yazar; pencere kapanırken çağrılır.</summary>
    public void Flush()
    {
        if (_saveTimer.IsEnabled)
            SaveNow();
    }

    public void SaveNow()
    {
        _saveTimer.Stop();
        try
        {
            _store.Save(Config);
            SaveFailed = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            SaveFailed = true;
            _saveTimer.Start(); // Geçici bir kilit olabilir, tekrar dene.
        }
    }

    private SendResult Send(AppConfig next)
    {
        var result = _overlay.Send(next);
        if (result == SendResult.Applied)
            HotkeyBroken = false;
        else if (result == SendResult.HotkeyTaken && next.Hotkey == Config.Hotkey)
            HotkeyBroken = true;
        return result;
    }

    private void SetOverlayVisible(bool? visible)
    {
        if (_overlayVisible == visible)
            return;
        _overlayVisible = visible;
        Raise(nameof(CrosshairVisible));
    }
}
