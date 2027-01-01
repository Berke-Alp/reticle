namespace Reticle.Core;

/// <summary>İsim değişirse tek yerden değişsin diye uygulama kimliği burada durur.</summary>
public static class AppInfo
{
    public const string Name = "Reticle";
    public const string OverlayExe = "Reticle.exe";
    public const string SettingsExe = "Reticle.Settings.exe";

    /// <summary>
    /// Kurulumun kimliği; %LocalAppData% altındaki klasörü de budur. 1.0.5 kurulumu "Reticle" adını
    /// kullandığı için farklıdır. İlk sürümden sonra değişirse güncellemeler kopar.
    /// </summary>
    public const string PackageId = "ReticleCrosshair";

    /// <summary>Yeni sürümlerin yayınlandığı yer.</summary>
    public const string Repository = "https://github.com/Berke-Alp/reticle";

    /// <summary>Overlay'e: açılınca ayar penceresini de aç.</summary>
    public const string OpenSettingsArgument = "--settings";

    /// <summary>Ayar uygulamasına: pencere açmadan güncellemeye bak.</summary>
    public const string UpdateArgument = "--update";

    /// <summary>Kurulum klasörünün dışındadır; güncellemede ve kaldırmada silinmez.</summary>
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);
}
