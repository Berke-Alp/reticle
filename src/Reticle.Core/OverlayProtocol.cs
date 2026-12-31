namespace Reticle.Core;

/// <summary>Ayar penceresi ile overlay arasındaki pencere mesajları.</summary>
public static class OverlayProtocol
{
    public const string WindowClass = "ReticleOverlay";

    /// <summary>WM_COPYDATA dwData değeri; içerik <see cref="AppConfig.ToUtf8"/>.</summary>
    public const nint ConfigData = 1;
    public const int MaxConfigBytes = 1 << 20;

    // WM_COPYDATA cevapları. 0, overlay'in mesajı işlemediği anlamına gelir.
    public const nint Applied = 1;
    /// <summary>Görünüm uygulandı ama kısayol başka programda; eski kısayol geçerli.</summary>
    public const nint AppliedHotkeyTaken = 2;

    /// <summary>WM_APP+1: göster/gizle. Cevap yeni durumdur (1 görünür, 0 gizli).</summary>
    public const uint ToggleVisibility = 0x8001;
    /// <summary>WM_APP+2: görünür mü? (1/0)</summary>
    public const uint QueryVisibility = 0x8002;
}
