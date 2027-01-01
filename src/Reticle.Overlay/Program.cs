using System.Security;
using Reticle.Core;
using Reticle.Core.Localization;

namespace Reticle.Overlay;

internal static class Program
{
    private static void Main(string[] args)
    {
        var autoStart = new AutoStart(Path.Combine(AppContext.BaseDirectory, AppInfo.OverlayExe));
        // Kurulum programı her aşamada exe'yi böyle çağırıp kapanmasını bekler. Velopack kütüphanesi
        // overlay'e 1 MB RAM eklediği için burada elle karşılanır.
        if (args.Length > 0 && args[0].StartsWith("--veloapp-", StringComparison.Ordinal))
        {
            if (args[0] == "--veloapp-uninstall")
                IgnoreDenied(autoStart.RemoveOwn);
            return;
        }

        using var single = new Mutex(false, @"Local\Reticle.Overlay", out var first);
        if (!first)
            return;

        var window = new OverlayWindow(LoadConfig(autoStart), SystemLanguage.Detect());
        // Kurulumdan hemen sonra sadece bir nişangâh belirmesin, ayarlar da açılsın.
        if (args.Contains(AppInfo.OpenSettingsArgument) || Environment.GetEnvironmentVariable("VELOPACK_FIRSTRUN") is not null)
            window.OpenSettings();
        OverlayWindow.CheckForUpdates();
        window.Run();
    }

    private static AppConfig LoadConfig(AutoStart autoStart)
    {
        var store = new ConfigStore(AppInfo.DataFolder);
        if (store.Exists)
            return store.LoadOrDefault(legacyFolder: null);

        var legacy = LegacyInstall.FindFolder();
        var config = store.LoadOrDefault(legacy);
        if (legacy is not null)
            IgnoreDenied(() =>
            {
                // Başlangıç kaydı değişince eski klasör bir daha bulunamayabilir; önce kaydet.
                store.Save(config);
                autoStart.TakeOver();
            });
        return config;
    }

    /// <summary>Kayıt defteri veya disk kilitliyse nişangâh yine de açılsın.</summary>
    private static void IgnoreDenied(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is UnauthorizedAccessException or SecurityException or IOException)
        {
        }
    }
}
