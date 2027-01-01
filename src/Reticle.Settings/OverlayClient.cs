using System.Runtime.InteropServices;
using Reticle.Core;

namespace Reticle.Settings;

/// <summary>Overlay ile pencere mesajları üzerinden konuşur (<see cref="OverlayProtocol"/>).</summary>
internal sealed unsafe partial class OverlayClient : IOverlay
{
    private const uint CopyData = 0x004A;

    public SendResult Send(AppConfig config)
    {
        // Overlay preset'leri kullanmaz; yüzlercesi içe aktarılsa da mesaj küçük kalsın.
        var bytes = (config with { Presets = [], ActivePreset = -1 }).ToUtf8();
        fixed (byte* start = bytes)
        {
            var data = new CopyDataStruct { Data = OverlayProtocol.ConfigData, Length = bytes.Length, Bytes = start };
            return Ask(CopyData, (nint)(&data)) switch
            {
                OverlayProtocol.Applied => SendResult.Applied,
                OverlayProtocol.AppliedHotkeyTaken => SendResult.HotkeyTaken,
                _ => SendResult.NotRunning,
            };
        }
    }

    public bool? IsVisible() => Ask(OverlayProtocol.QueryVisibility) is { } answer ? answer == 1 : null;

    public bool? ToggleVisibility() => Ask(OverlayProtocol.ToggleVisibility) is { } answer ? answer == 1 : null;

    public void Start()
    {
        const int showNormal = 1;
        ShellExecuteW(0, null, Path.Combine(AppContext.BaseDirectory, AppInfo.OverlayExe), null, AppContext.BaseDirectory, showNormal);
    }

    private static nint? Ask(uint message, nint lParam = 0)
    {
        var window = FindWindowW(OverlayProtocol.WindowClass, null);
        if (window == 0)
            return null;
        // Overlay takılırsa bu pencere de donmasın.
        const uint abortIfHung = 2;
        nint answer;
        return SendMessageTimeoutW(window, message, 0, lParam, abortIfHung, 500, &answer) != 0 ? answer : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CopyDataStruct { public nint Data; public int Length; public byte* Bytes; }

    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowW(string className, string? title);

    [LibraryImport("user32")]
    private static partial nint SendMessageTimeoutW(nint window, uint message, nint wParam, nint lParam, uint flags, uint timeout, nint* answer);

    [LibraryImport("shell32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint ShellExecuteW(nint window, string? verb, string file, string? parameters, string? folder, int show);
}
