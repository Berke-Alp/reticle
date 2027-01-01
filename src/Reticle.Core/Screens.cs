using System.Runtime.InteropServices;

namespace Reticle.Core;

/// <param name="Id">Monitörün Windows'taki kalıcı yolu; takılıp çıkarılınca değişmez.</param>
/// <param name="Number">\\.\DISPLAY2 için 2.</param>
public sealed record ScreenInfo(string Id, int Number, int Left, int Top, int Width, int Height, bool IsMain);

/// <summary>Takılı monitörler ve nişangâhın hangisinde görüneceği.</summary>
public static unsafe partial class Screens
{
    /// <param name="chosen">Null ise ana ekran. Seçilen takılı değilse de ana ekran.</param>
    /// <returns>Nişangâhın gösterileceği ekran; takılı ekran yoksa null.</returns>
    public static ScreenInfo? Shown(IReadOnlyList<ScreenInfo> connected, string? chosen) =>
        connected.FirstOrDefault(s => s.Id == chosen) ?? connected.FirstOrDefault(s => s.IsMain) ?? connected.FirstOrDefault();

    public static IReadOnlyList<ScreenInfo> List()
    {
        var screens = new List<ScreenInfo>();
        var handle = GCHandle.Alloc(screens);
        EnumDisplayMonitors(0, 0, &Add, GCHandle.ToIntPtr(handle));
        handle.Free();
        return screens;
    }

    [UnmanagedCallersOnly]
    private static int Add(nint monitor, nint dc, nint area, nint list)
    {
        const uint isMain = 1, interfaceName = 1;
        var info = new MonitorInfo { Size = sizeof(MonitorInfo) };
        if (GetMonitorInfoW(monitor, &info) == 0)
            return 1;
        var name = new string(info.Device);
        var device = new DisplayDevice { Size = sizeof(DisplayDevice) };
        var id = EnumDisplayDevicesW(info.Device, 0, &device, interfaceName) != 0 ? new string(device.Id) : "";
        _ = int.TryParse(name.AsSpan(name.LastIndexOf('Y') + 1), out var number);
        ((List<ScreenInfo>)GCHandle.FromIntPtr(list).Target!).Add(new ScreenInfo(id.Length > 0 ? id : name, number,
            info.Left, info.Top, info.Right - info.Left, info.Bottom - info.Top, (info.Flags & isMain) != 0));
        return 1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size, Left, Top, Right, Bottom, WorkLeft, WorkTop, WorkRight, WorkBottom;
        public uint Flags;
        public fixed char Device[32];
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DisplayDevice
    {
        public int Size;
        public fixed char Name[32];
        public fixed char Description[128];
        public uint Flags;
        public fixed char Id[128];
        public fixed char Key[128];
    }

    [LibraryImport("user32")]
    private static partial int EnumDisplayMonitors(nint dc, nint clip, delegate* unmanaged<nint, nint, nint, nint, int> found, nint data);

    [LibraryImport("user32")]
    private static partial int GetMonitorInfoW(nint monitor, MonitorInfo* info);

    [LibraryImport("user32")]
    private static partial int EnumDisplayDevicesW(char* device, uint index, DisplayDevice* found, uint flags);
}
