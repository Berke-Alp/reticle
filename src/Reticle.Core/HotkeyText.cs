using System.Runtime.InteropServices;

namespace Reticle.Core;

public static partial class HotkeyText
{
    /// <summary>"Ctrl + Alt + X" gibi; tuş adı kullanıcının klavye düzenine göredir.</summary>
    public static string Format(Hotkey hotkey)
    {
        var parts = new List<string>();
        if ((hotkey.Modifiers & 2) != 0) parts.Add("Ctrl");
        if ((hotkey.Modifiers & 1) != 0) parts.Add("Alt");
        if ((hotkey.Modifiers & 4) != 0) parts.Add("Shift");
        if ((hotkey.Modifiers & 8) != 0) parts.Add("Win");
        parts.Add(KeyName(hotkey.Key));
        return string.Join(" + ", parts);
    }

    private static unsafe string KeyName(uint key)
    {
        const uint virtualKeyToScanCodeEx = 4;
        var scan = MapVirtualKeyW(key, virtualKeyToScanCodeEx);
        // Windows ok tuşları gibi bazılarında E0 ön ekini vermiyor; bu bit olmadan adları numpad tuşu çıkıyor.
        var extended = scan >> 8 is 0xE0 or 0xE1 || key is >= 0x21 and <= 0x28 or 0x2C or 0x2D or 0x2E or 0x6F or 0x90
            ? 1 << 24
            : 0;
        var buffer = stackalloc char[64];
        var length = GetKeyNameTextW((int)(scan & 0xFF) << 16 | extended, buffer, 64);
        return length > 0 ? new string(buffer, 0, length) : $"0x{key:X2}";
    }

    [LibraryImport("user32")]
    private static partial uint MapVirtualKeyW(uint code, uint mapType);

    [LibraryImport("user32")]
    private static unsafe partial int GetKeyNameTextW(int lParam, char* text, int size);
}
