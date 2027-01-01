using System.Runtime.InteropServices;
using Reticle.Core;
using Reticle.Core.Localization;
using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

/// <summary>
/// Hiç görünmeyen ana pencere: ayar penceresinden, kısayoldan ve tray'den gelenleri karşılar,
/// seçili ekrandaki nişangâhı (<see cref="CrosshairWindow"/>) yönetir.
/// </summary>
internal sealed unsafe class OverlayWindow
{
    private const nint TopmostTimer = 1, ScreensTimer = 2;

    private static OverlayWindow? s_instance;

    private readonly nint _window;
    private readonly uint _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    private readonly TrayIcon _tray;
    private readonly HotkeyBinding _hotkey;
    private readonly string _windowsLanguage;
    private readonly CrosshairWindow _crosshair = new();
    private AppConfig _config;
    private IReadOnlyList<ScreenInfo> _connected = Screens.List();
    private bool _visible;

    public OverlayWindow(AppConfig config, string windowsLanguage)
    {
        _config = config;
        _windowsLanguage = windowsLanguage;

        const uint toolWindow = 0x80, popup = 0x80000000;
        var instance = GetModuleHandleW(null);
        fixed (char* name = OverlayProtocol.WindowClass)
        {
            var windowClass = new WNDCLASSW { WndProc = &WndProc, Instance = instance, ClassName = name };
            RegisterClassW(&windowClass);
        }
        _window = CreateWindowExW(toolWindow, OverlayProtocol.WindowClass, AppInfo.Name, popup, 0, 0, 0, 0, 0, 0, instance, 0);
        if (_window == 0)
            throw new InvalidOperationException($"Overlay penceresi açılamadı ({Marshal.GetLastSystemError()}).");

        _tray = new TrayIcon(_window);
        _hotkey = new HotkeyBinding(_window);
        s_instance = this;

        Draw();
        SetVisible(true);
        if (!TryChangeHotkey(config.Hotkey))
            _tray.Notify(string.Format(Say(Text.ShortcutUnavailable), HotkeyText.Format(config.Hotkey)));
    }

    public void Run()
    {
        MSG message;
        while (GetMessageW(&message, 0, 0, 0) > 0)
            DispatchMessageW(&message);
    }

    [UnmanagedCallersOnly]
    private static nint WndProc(nint window, uint message, nint wParam, nint lParam) =>
        s_instance?.Handle(message, wParam, lParam) ?? DefWindowProcW(window, message, wParam, lParam);

    /// <returns>Null ise mesaj Windows'un varsayılan davranışına bırakılır.</returns>
    private nint? Handle(uint message, nint wParam, nint lParam)
    {
        switch (message)
        {
            case WM_COPYDATA:
                return Receive((COPYDATASTRUCT*)lParam);
            case WM_HOTKEY:
            case OverlayProtocol.ToggleVisibility:
                SetVisible(!_visible);
                return _visible ? 1 : 0;
            case OverlayProtocol.QueryVisibility:
                return _visible ? 1 : 0;
            case WM_TIMER when wParam == ScreensTimer:
                KillTimer(_window, ScreensTimer);
                ReadScreens();
                return 0;
            case WM_TIMER:
                _crosshair.BringToTop();
                return 0;
            case WM_DISPLAYCHANGE:
                ReadScreens();
                // Yeni takılan monitörün kimliği bazen biraz sonra hazır oluyor.
                SetTimer(_window, ScreensTimer, 1500, 0);
                return 0;
            case TrayIcon.CallbackMessage when lParam == (nint)WM_LBUTTONDBLCLK:
                OpenSettings();
                return 0;
            case TrayIcon.CallbackMessage when lParam == (nint)WM_RBUTTONUP:
                ShowMenu();
                return 0;
            case WM_DESTROY:
                _tray.Remove();
                PostQuitMessage(0);
                return 0;
            default:
                if (message != _taskbarCreated)
                    return null;
                _tray.Show();
                return 0;
        }
    }

    private nint Receive(COPYDATASTRUCT* data)
    {
        if (data->Data != OverlayProtocol.ConfigData || data->Length is < 1 or > OverlayProtocol.MaxConfigBytes
            || AppConfig.FromUtf8(new ReadOnlySpan<byte>(data->Bytes, data->Length)) is not { } next)
            return 0;

        var redraw = next.ShownImage != _config.ShownImage || next.ShownImage is null && next.Current != _config.Current
            || next.Screen != _config.Screen;
        _config = next;
        if (redraw)
            Draw();
        return TryChangeHotkey(next.Hotkey) ? OverlayProtocol.Applied : OverlayProtocol.AppliedHotkeyTaken;
    }

    private bool TryChangeHotkey(Hotkey hotkey)
    {
        var changed = _hotkey.TryChange(hotkey);
        _tray.SetTip(_hotkey.Current is { } current ? $"{AppInfo.Name} ({HotkeyText.Format(current)})" : AppInfo.Name);
        return changed;
    }

    private void SetVisible(bool visible)
    {
        _visible = visible;
        _crosshair.SetVisible(visible);
        if (visible)
        {
            _crosshair.BringToTop();
            SetTimer(_window, TopmostTimer, 2000, 0);
        }
        else
        {
            KillTimer(_window, TopmostTimer);
        }
    }

    private void ReadScreens()
    {
        _connected = Screens.List();
        _crosshair.Forget();
        Draw();
    }

    private void Draw()
    {
        if (Screens.Shown(_connected, _config.Screen) is { } screen)
            _crosshair.Draw(_config, screen);
    }

    private void ShowMenu()
    {
        var toggle = Say(Text.TrayShowHide);
        if (_hotkey.Current is { } hotkey)
            toggle += "\t" + HotkeyText.Format(hotkey);
        switch (_tray.ShowMenu(Say(Text.Settings) + "...", toggle, Say(Text.TrayExit)))
        {
            case TrayCommand.Settings:
                OpenSettings();
                break;
            case TrayCommand.Toggle:
                SetVisible(!_visible);
                break;
            case TrayCommand.Exit:
                ExitSignal.Send();
                DestroyWindow(_window);
                break;
        }
    }

    public void OpenSettings()
    {
        const uint warning = 0x30;
        if (!StartSettings(argument: null))
            MessageBoxW(0, Say(Text.SettingsMissing), AppInfo.Name, warning);
    }

    /// <summary>
    /// Güncelleme denetimi ayrı ve kısa ömürlü bir process'tir; ağ kodu sürekli açık duran overlay'in RAM'ini büyütmesin.
    /// </summary>
    public static void CheckForUpdates()
    {
        // Velopack kurulumunda uygulama bir alt klasördedir, yanında Update.exe olur.
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "..", "Update.exe")))
            StartSettings(AppInfo.UpdateArgument);
    }

    private static bool StartSettings(string? argument)
    {
        // ShellExecute değil: Windows kabuğunu yükleyip overlay'in RAM'ini 1,2 MB artırıyor.
        var exe = Path.Combine(AppContext.BaseDirectory, AppInfo.SettingsExe);
        var startup = new STARTUPINFOW { Size = sizeof(STARTUPINFOW) };
        PROCESS_INFORMATION process;
        fixed (char* commandLine = $"\"{exe}\" {argument}")
        {
            if (CreateProcessW(exe, commandLine, 0, 0, 0, 0, 0, AppContext.BaseDirectory, &startup, &process) == 0)
                return false;
        }
        CloseHandle(process.Thread);
        CloseHandle(process.Process);
        return true;
    }

    private string Say(Text key) => Strings.Get(_config.Language ?? _windowsLanguage, key);
}
