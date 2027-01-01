using Reticle.Core;
using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

internal enum TrayCommand { None, Settings, Toggle, Exit }

internal sealed unsafe class TrayIcon
{
    public const uint CallbackMessage = WM_APP + 16;

    private const uint Add = 0, Modify = 1, Delete = 2;
    private const uint HasMessage = 1, HasIcon = 2, HasTip = 4, HasInfo = 16;

    private readonly nint _window;
    private readonly nint _icon;
    private string _tip = AppInfo.Name;

    public TrayIcon(nint window)
    {
        _window = window;
        const int applicationIcon = 32512, smallIconWidth = 49, smallIconHeight = 50;
        const uint image = 1;
        _icon = LoadImageW(GetModuleHandleW(null), applicationIcon, image,
            GetSystemMetrics(smallIconWidth), GetSystemMetrics(smallIconHeight), 0);
        Show();
    }

    /// <summary>Explorer yeniden başladığında da çağrılır; görev çubuğu ikonları unutur.</summary>
    public void Show()
    {
        var data = NewData(HasMessage | HasIcon | HasTip);
        data.CallbackMessage = CallbackMessage;
        data.Icon = _icon;
        CopyTip(&data);
        Shell_NotifyIconW(Add, &data);
    }

    /// <summary>Simgenin üstüne gelince çıkan yazı.</summary>
    public void SetTip(string tip)
    {
        if (tip == _tip)
            return;
        _tip = tip;
        var data = NewData(HasTip);
        CopyTip(&data);
        Shell_NotifyIconW(Modify, &data);
    }

    public void Notify(string text)
    {
        var data = NewData(HasInfo);
        text.AsSpan(0, Math.Min(text.Length, 255)).CopyTo(new Span<char>(data.Info, 255));
        AppInfo.Name.CopyTo(new Span<char>(data.InfoTitle, 63));
        Shell_NotifyIconW(Modify, &data);
    }

    public void Remove()
    {
        var data = NewData(0);
        Shell_NotifyIconW(Delete, &data);
    }

    public TrayCommand ShowMenu(string settings, string toggle, string exit)
    {
        const uint separator = 0x800, returnCommand = 0x100, rightButton = 2, noNotify = 0x80;
        var menu = CreatePopupMenu();
        AppendMenuW(menu, 0, (nint)TrayCommand.Settings, settings);
        AppendMenuW(menu, 0, (nint)TrayCommand.Toggle, toggle);
        AppendMenuW(menu, separator, 0, null);
        AppendMenuW(menu, 0, (nint)TrayCommand.Exit, exit);
        SetMenuDefaultItem(menu, (uint)TrayCommand.Settings, 0);

        POINT cursor;
        GetCursorPos(&cursor);
        // Bu ikisi olmadan menü, dışına tıklanınca kapanmaz (TrackPopupMenu belgesindeki bilinen durum).
        SetForegroundWindow(_window);
        var command = TrackPopupMenu(menu, returnCommand | rightButton | noNotify, cursor.X, cursor.Y, 0, _window, 0);
        PostMessageW(_window, 0, 0, 0);
        DestroyMenu(menu);
        return (TrayCommand)command;
    }

    private void CopyTip(NOTIFYICONDATAW* data) =>
        _tip.AsSpan(0, Math.Min(_tip.Length, 127)).CopyTo(new Span<char>(data->Tip, 127));

    private NOTIFYICONDATAW NewData(uint flags) =>
        new() { Size = sizeof(NOTIFYICONDATAW), Window = _window, Id = 1, Flags = flags };
}
