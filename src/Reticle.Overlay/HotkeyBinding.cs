using Reticle.Core;
using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

/// <summary>Sistem genelindeki göster/gizle kısayolu.</summary>
internal sealed class HotkeyBinding(nint window)
{
    private const uint NoRepeat = 0x4000;
    private int _id = 1;

    /// <summary>Kayıtlı kısayol; hiçbiri kaydedilemediyse null.</summary>
    public Hotkey? Current { get; private set; }

    /// <returns>Kısayol başka programdaysa false; önceki kısayol çalışmaya devam eder.</returns>
    public bool TryChange(Hotkey next)
    {
        if (next == Current)
            return true;
        // Eskisi, yenisi kesinleşmeden bırakılmasın diye iki kimlik dönüşümlü kullanılır.
        var nextId = 3 - _id;
        if (RegisterHotKey(window, nextId, next.Modifiers & 0xF | NoRepeat, next.Key) == 0)
            return false;
        if (Current is not null)
            UnregisterHotKey(window, _id);
        _id = nextId;
        Current = next;
        return true;
    }
}
