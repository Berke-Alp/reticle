namespace Reticle.Settings;

/// <summary>Yeni sürümü bulan, indiren ve kuran taraf.</summary>
public interface IUpdater
{
    /// <summary>Setup.exe ile kurulmadıysa (ör. geliştirirken) güncelleme yapılamaz.</summary>
    bool IsInstalled { get; }

    /// <summary>İndirilmiş, kurulmayı bekleyen sürüm; yoksa null.</summary>
    string? ReadyVersion { get; }

    /// <param name="progress">İndirme yüzdesi; başka bir thread'den gelebilir.</param>
    /// <returns>İndirilen sürüm; yenisi yoksa null.</returns>
    Task<string?> DownloadAsync(Action<int> progress);

    /// <summary>Bekleyen sürümü kurar. İki uygulama da kapanır, sonra yeniden açılır.</summary>
    void ApplyAndRestart();
}
