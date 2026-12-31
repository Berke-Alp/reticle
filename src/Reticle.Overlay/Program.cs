using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Overlay;

internal static class Program
{
    private static void Main()
    {
        using var single = new Mutex(false, @"Local\Reticle.Overlay", out var first);
        if (!first)
            return;
        // 1.0.5 ayarlarını exe'nin yanında tutuyordu; yenisi onun üstüne kopyalanırsa devralınır.
        var config = new ConfigStore(AppInfo.DataFolder).LoadOrDefault(AppContext.BaseDirectory);
        new OverlayWindow(config, SystemLanguage.Detect()).Run();
    }
}
