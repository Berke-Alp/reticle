using Microsoft.Win32;

namespace Reticle.Core;

/// <summary>Windows ile başlatma kaydı.</summary>
public sealed class AutoStart(string overlayExe, string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run")
{
    private readonly string _command = $"\"{overlayExe}\"";

    /// <summary>Başka klasördeki eski bir kopyanın kaydı açık sayılmaz, açılınca üzerine yazılır.</summary>
    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(runKey);
            return string.Equals(key?.GetValue(AppInfo.Name) as string, _command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(runKey);
            if (value)
                key.SetValue(AppInfo.Name, _command);
            else
                key.DeleteValue(AppInfo.Name, throwOnMissingValue: false);
        }
    }
}
