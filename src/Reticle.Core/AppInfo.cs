namespace Reticle.Core;

/// <summary>İsim değişirse tek yerden değişsin diye uygulama kimliği burada durur.</summary>
public static class AppInfo
{
    public const string Name = "Reticle";
    public const string OverlayExe = "Reticle.exe";
    public const string SettingsExe = "Reticle.Settings.exe";

    /// <summary>%AppData% altındadır; %LocalAppData%\Reticle kurulum klasörüdür ve kaldırılınca silinir.</summary>
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name);
}
