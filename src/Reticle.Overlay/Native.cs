using System.Runtime.InteropServices;

namespace Reticle.Overlay;

/// <summary>Overlay'in kullandığı Win32 çağrıları.</summary>
internal static unsafe partial class Native
{
    public const uint WM_DESTROY = 0x0002, WM_COPYDATA = 0x004A, WM_DISPLAYCHANGE = 0x007E, WM_TIMER = 0x0113,
        WM_LBUTTONDBLCLK = 0x0203, WM_RBUTTONUP = 0x0205, WM_HOTKEY = 0x0312, WM_APP = 0x8000;

    [StructLayout(LayoutKind.Sequential)]
    public struct WNDCLASSW
    {
        public uint Style;
        public delegate* unmanaged<nint, uint, nint, nint, nint> WndProc;
        public int ClassExtra, WindowExtra;
        public nint Instance, Icon, Cursor, Background;
        public char* MenuName, ClassName;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public nint Window;
        public uint Message;
        public nint WParam, LParam;
        public uint Time;
        public POINT Point;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct STARTUPINFOW
    {
        public int Size;
        public nint Reserved, Desktop, Title;
        public int X, Y, Width, Height, CharsX, CharsY, Fill, Flags;
        public short ShowWindow, ReservedLength;
        public nint ReservedBytes, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION { public nint Process, Thread; public int ProcessId, ThreadId; }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO { public int Size; public RECT Monitor, Work; public uint Flags; }

    [StructLayout(LayoutKind.Sequential)]
    public struct COPYDATASTRUCT { public nint Data; public int Length; public byte* Bytes; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFO
    {
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, ImageSize, XPerMeter, YPerMeter, ColorsUsed, ColorsImportant, Colors;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BLENDFUNCTION { public byte Operation, Flags, SourceAlpha, Format; }

    [StructLayout(LayoutKind.Sequential)]
    public struct NOTIFYICONDATAW
    {
        public int Size;
        public nint Window;
        public uint Id, Flags, CallbackMessage;
        public nint Icon;
        public fixed char Tip[128];
        public uint State, StateMask;
        public fixed char Info[256];
        public uint Version;
        public fixed char InfoTitle[64];
        public uint InfoFlags;
        public Guid Guid;
        public nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GdiplusStartupInput { public uint Version; public nint DebugCallback; public int NoThread, NoCodecs; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BitmapData { public int Width, Height, Stride, PixelFormat; public void* Scan0; public nint Reserved; }

    [LibraryImport("kernel32")] public static partial nint GetModuleHandleW(char* name);

    [LibraryImport("user32")] public static partial ushort RegisterClassW(WNDCLASSW* windowClass);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint CreateWindowExW(uint exStyle, string className, string title, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32")] public static partial nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);
    [LibraryImport("user32")] public static partial int DestroyWindow(nint window);
    [LibraryImport("user32")] public static partial void PostQuitMessage(int code);
    [LibraryImport("user32")] public static partial int GetMessageW(MSG* message, nint window, uint min, uint max);
    [LibraryImport("user32")] public static partial nint DispatchMessageW(MSG* message);
    [LibraryImport("user32")] public static partial int PostMessageW(nint window, uint message, nint wParam, nint lParam);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint RegisterWindowMessageW(string name);
    [LibraryImport("user32")] public static partial int ShowWindow(nint window, int command);
    [LibraryImport("user32")] public static partial int SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [LibraryImport("user32")] public static partial int SetForegroundWindow(nint window);
    [LibraryImport("user32")] public static partial nint SetTimer(nint window, nint id, uint milliseconds, nint callback);
    [LibraryImport("user32")] public static partial int KillTimer(nint window, nint id);
    [LibraryImport("user32")] public static partial int RegisterHotKey(nint window, int id, uint modifiers, uint key);
    [LibraryImport("user32")] public static partial int UnregisterHotKey(nint window, int id);
    [LibraryImport("user32")] public static partial nint MonitorFromPoint(POINT point, uint flags);
    [LibraryImport("user32")] public static partial int GetMonitorInfoW(nint monitor, MONITORINFO* info);
    [LibraryImport("user32")] public static partial int GetSystemMetrics(int index);
    [LibraryImport("user32")] public static partial int GetCursorPos(POINT* point);
    [LibraryImport("user32")] public static partial nint LoadImageW(nint instance, nint name, uint type, int width, int height, uint flags);
    [LibraryImport("user32")] public static partial nint CreatePopupMenu();
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int AppendMenuW(nint menu, uint flags, nint id, string? text);
    [LibraryImport("user32")] public static partial int SetMenuDefaultItem(nint menu, uint item, uint byPosition);
    [LibraryImport("user32")] public static partial int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint rect);
    [LibraryImport("user32")] public static partial int DestroyMenu(nint menu);
    [LibraryImport("user32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int MessageBoxW(nint window, string text, string caption, uint type);
    [LibraryImport("user32")] public static partial nint GetDC(nint window);
    [LibraryImport("user32")] public static partial int ReleaseDC(nint window, nint dc);
    [LibraryImport("user32")] public static partial int UpdateLayeredWindow(nint window, nint screen, POINT* position, POINT* size,
        nint source, POINT* sourcePosition, uint colorKey, BLENDFUNCTION* blend, uint flags);

    [LibraryImport("gdi32")] public static partial nint CreateCompatibleDC(nint dc);
    [LibraryImport("gdi32")] public static partial int DeleteDC(nint dc);
    [LibraryImport("gdi32")] public static partial nint CreateDIBSection(nint dc, BITMAPINFO* info, uint usage, uint** bits, nint section, uint offset);
    [LibraryImport("gdi32")] public static partial nint SelectObject(nint dc, nint item);
    [LibraryImport("gdi32")] public static partial int DeleteObject(nint item);

    [LibraryImport("shell32")] public static partial int Shell_NotifyIconW(uint message, NOTIFYICONDATAW* data);
    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int CreateProcessW(string file, char* commandLine, nint processSecurity, nint threadSecurity,
        int inheritHandles, uint flags, nint environment, string folder, STARTUPINFOW* startup, PROCESS_INFORMATION* process);

    [LibraryImport("kernel32")]
    public static partial int CloseHandle(nint handle);

    [LibraryImport("gdiplus")] public static partial int GdiplusStartup(nint* token, GdiplusStartupInput* input, nint output);
    [LibraryImport("gdiplus")] public static partial void GdiplusShutdown(nint token);
    [LibraryImport("gdiplus", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int GdipCreateBitmapFromFile(string file, nint* bitmap);
    [LibraryImport("gdiplus")] public static partial int GdipGetImageWidth(nint image, int* width);
    [LibraryImport("gdiplus")] public static partial int GdipGetImageHeight(nint image, int* height);
    [LibraryImport("gdiplus")] public static partial int GdipBitmapLockBits(nint bitmap, RECT* area, uint mode, int format, BitmapData* data);
    [LibraryImport("gdiplus")] public static partial int GdipBitmapUnlockBits(nint bitmap, BitmapData* data);
    [LibraryImport("gdiplus")] public static partial int GdipDisposeImage(nint image);
}
