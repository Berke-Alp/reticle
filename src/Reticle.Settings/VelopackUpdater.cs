using Reticle.Core;
using Velopack;
using Velopack.Sources;

namespace Reticle.Settings;

/// <summary>Güncellemeleri GitHub Releases'tan alır.</summary>
internal sealed class VelopackUpdater : IUpdater
{
    private readonly UpdateManager _manager = new(new GithubSource(AppInfo.Repository, accessToken: null, prerelease: false));

    public bool IsInstalled => _manager.IsInstalled;

    public string? ReadyVersion => IsInstalled ? _manager.UpdatePendingRestart?.Version.ToString() : null;

    /// <summary>Her şeyden önce çağrılır; Velopack kurulum klasörünü burada tanır.</summary>
    public static void Initialize(string[] args) =>
        VelopackApp.Build().SetArgs(args).SetAutoApplyOnStartup(false).Run();

    /// <summary>Overlay açılırken penceresiz çalışır: bekleyen sürümü kurar, yoksa yenisini indirip sonraki açılışa bırakır.</summary>
    public static void RunSilently()
    {
        var updater = new VelopackUpdater();
        if (!updater.IsInstalled)
            return;
        if (updater.ReadyVersion is not null)
        {
            // Kurulum az önce denendiyse yeniden deneme, başarısız kurulum sonsuz döngüye girerdi.
            // Açık ayar penceresi de kullanıcının elinden alınmaz; orada zaten düğmesi var.
            if (Environment.GetEnvironmentVariable("VELOPACK_RESTART") is null && !SingleInstance.IsOpen)
                updater._manager.ApplyUpdatesAndRestart(toApply: null);
            return;
        }
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                updater.DownloadAsync(_ => { }).GetAwaiter().GetResult();
                return;
            }
            catch (Exception)
            {
                // Windows yeni açıldıysa internet henüz gelmemiş olabilir. Olmazsa sonraki açılışta bakılır.
                Thread.Sleep(TimeSpan.FromSeconds(30));
            }
        }
    }

    public async Task<string?> DownloadAsync(Action<int> progress)
    {
        if (await _manager.CheckForUpdatesAsync() is not { } update)
            return null;
        var ui = SynchronizationContext.Current;
        await _manager.DownloadUpdatesAsync(update, percent =>
        {
            if (ui is null)
                progress(percent);
            else
                ui.Post(_ => progress(percent), null);
        });
        return update.TargetFullRelease.Version.ToString();
    }

    public void ApplyAndRestart() => _manager.ApplyUpdatesAndRestart(toApply: null, [AppInfo.OpenSettingsArgument]);
}
