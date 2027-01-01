using System.Runtime.InteropServices;
using Reticle.Core;
using Reticle.Core.Localization;
using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

/// <summary>Ana ekranın ortasında duran, tıklamayı geçiren, hep üstteki nişangâh penceresi.</summary>
internal sealed unsafe class OverlayWindow
{
    // Layered, transparent (tıklama geçer), topmost, tool window (Alt+Tab'da yok), no activate.
    private const uint ExStyle = 0x080800A8, Popup = 0x80000000;
    private const nint TopmostTimer = 1;

    private static OverlayWindow? s_instance;

    private delegate void Painter(uint* pixels);

    /// <summary>Penceredeki görsel ve dosyasının boyutu.</summary>
    private readonly record struct DrawnImage(CustomImage Image, int FileWidth, int FileHeight);

    private readonly nint _window;
    private readonly uint _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    private readonly TrayIcon _tray;
    private readonly HotkeyBinding _hotkey;
    private readonly string _windowsLanguage;
    private AppConfig _config;
    private bool _visible;
    private DrawnImage? _drawn;

    public OverlayWindow(AppConfig config, string windowsLanguage)
    {
        _config = config;
        _windowsLanguage = windowsLanguage;

        var instance = GetModuleHandleW(null);
        fixed (char* name = OverlayProtocol.WindowClass)
        {
            var windowClass = new WNDCLASSW { WndProc = &WndProc, Instance = instance, ClassName = name };
            RegisterClassW(&windowClass);
        }
        _window = CreateWindowExW(ExStyle, OverlayProtocol.WindowClass, AppInfo.Name, Popup, 0, 0, 1, 1, 0, 0, instance, 0);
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
            case WM_TIMER:
                BringToTop();
                return 0;
            case WM_DISPLAYCHANGE:
                _drawn = null;
                Draw();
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

        var redraw = next.ShownImage != _config.ShownImage || next.ShownImage is null && next.Current != _config.Current;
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
        const int hide = 0, showWithoutActivating = 4;
        _visible = visible;
        ShowWindow(_window, visible ? showWithoutActivating : hide);
        if (visible)
        {
            BringToTop();
            SetTimer(_window, TopmostTimer, 2000, 0);
        }
        else
        {
            KillTimer(_window, TopmostTimer);
        }
    }

    /// <summary>Kendini sonradan üste alan oyun pencereleri nişangâhı örtmesin diye tekrarlanır.</summary>
    private void BringToTop()
    {
        const nint topmost = -1;
        const uint noSizeNoMoveNoActivate = 0x13;
        SetWindowPos(_window, topmost, 0, 0, 0, 0, noSizeNoMoveNoActivate);
    }

    private void Draw()
    {
        const uint primaryMonitor = 1;
        var monitor = new MONITORINFO { Size = sizeof(MONITORINFO) };
        GetMonitorInfoW(MonitorFromPoint(default, primaryMonitor), &monitor);
        var screen = monitor.Monitor;

        if (_config.ShownImage is { } image && (TryMove(image, screen) || TryDrawImage(image, screen)))
            return;
        _drawn = null;
        var design = CrosshairRenderer.Render(_config.Current);
        var size = design.Size;
        var place = new Placement((screen.Right - screen.Left - size) / 2, (screen.Bottom - screen.Top - size) / 2, size, size);
        Present(screen, place, 255, pixels => design.Pixels.CopyTo(new Span<uint>(pixels, size * size)));
    }

    /// <summary>Yalnızca yeri değiştiyse dosyayı yeniden okumadan pencereyi kaydırır; fareyle sürüklerken böyle olur.</summary>
    private bool TryMove(CustomImage image, RECT screen)
    {
        if (_drawn is not { } drawn || image != drawn.Image with { X = image.X, Y = image.Y })
            return false;
        var (place, visible) = Place(image, drawn.FileWidth, drawn.FileHeight, screen);
        var (before, visibleBefore) = Place(drawn.Image, drawn.FileWidth, drawn.FileHeight, screen);
        if (place != visible || before != visibleBefore)
            return false; // Kenardan taşan parça pencerede yok, yeniden çizilmeli.
        const uint noSizeNoOrderNoActivate = 0x15;
        SetWindowPos(_window, 0, screen.Left + place.Left, screen.Top + place.Top, 0, 0, noSizeNoOrderNoActivate);
        _drawn = drawn with { Image = image };
        return true;
    }

    /// <returns>Dosya açılamadıysa false; o zaman çizim gösterilir.</returns>
    private bool TryDrawImage(CustomImage image, RECT screen)
    {
        using var file = PngFile.TryOpen(image.Path);
        if (file is null)
            return false;
        var (place, visible) = Place(image, file.Width, file.Height, screen);
        Present(screen, visible, (byte)(image.Opacity * 255 / 100), pixels => file.Draw(pixels, place, visible));
        _drawn = new DrawnImage(image, file.Width, file.Height);
        return true;
    }

    /// <summary>Ekrandan taşan parça çizilmez: hem yandaki monitöre geçmesin hem de RAM harcamasın.</summary>
    private static (Placement Place, Placement Visible) Place(CustomImage image, int width, int height, RECT screen)
    {
        int screenWidth = screen.Right - screen.Left, screenHeight = screen.Bottom - screen.Top;
        var place = image.Place(width, height, screenWidth, screenHeight);
        return (place, place.Within(screenWidth, screenHeight));
    }

    /// <param name="place">Pencerenin monitördeki yeri.</param>
    /// <param name="paint">Sıfırlanmış, <paramref name="place"/> boyutunda premultiplied pikselleri doldurur.</param>
    private void Present(RECT monitor, Placement place, byte alpha, Painter paint)
    {
        const uint useAlpha = 2;
        var info = new BITMAPINFO { Size = 40, Width = place.Width, Height = -place.Height, Planes = 1, BitCount = 32 };
        uint* bits;
        var screen = GetDC(0);
        var source = CreateCompatibleDC(screen);
        var bitmap = CreateDIBSection(screen, &info, 0, &bits, 0, 0);
        if (bitmap != 0)
        {
            paint(bits);
            var previous = SelectObject(source, bitmap);
            var position = new POINT { X = monitor.Left + place.Left, Y = monitor.Top + place.Top };
            var size = new POINT { X = place.Width, Y = place.Height };
            var origin = default(POINT);
            var blend = new BLENDFUNCTION { SourceAlpha = alpha, Format = 1 };
            UpdateLayeredWindow(_window, screen, &position, &size, source, &origin, 0, &blend, useAlpha);
            SelectObject(source, previous);
            DeleteObject(bitmap);
        }
        DeleteDC(source);
        ReleaseDC(0, screen);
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
