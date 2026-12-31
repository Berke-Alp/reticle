using Reticle.Core;

namespace Reticle.Settings;

public enum SendResult { NotRunning, Applied, HotkeyTaken }

/// <summary>Ekrandaki nişangâhı gösteren diğer process.</summary>
public interface IOverlay
{
    SendResult Send(AppConfig config);

    /// <returns>Overlay çalışmıyorsa null.</returns>
    bool? IsVisible();

    /// <returns>Yeni görünürlük; overlay çalışmıyorsa null.</returns>
    bool? ToggleVisibility();

    void Start();
}
