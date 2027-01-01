using Microsoft.Win32;

namespace Reticle.Core;

/// <summary>Windows ile başlatma kaydı.</summary>
public sealed class AutoStart(string overlayExe, string runKey = AutoStart.RunKey)
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly string _command = $"\"{overlayExe}\"";

    /// <summary>Başka klasördeki eski bir kopyanın kaydı açık sayılmaz, açılınca üzerine yazılır.</summary>
    public bool IsEnabled
    {
        get => string.Equals(Entry, _command, StringComparison.OrdinalIgnoreCase);
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(runKey);
            if (value)
                key.SetValue(AppInfo.Name, _command);
            else
                key.DeleteValue(AppInfo.Name, throwOnMissingValue: false);
        }
    }

    private string? Entry
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(runKey);
            return key?.GetValue(AppInfo.Name) as string;
        }
    }

    /// <summary>Kaldırılırken çağrılır; başka bir kopyanın kaydına dokunmaz.</summary>
    public void RemoveOwn()
    {
        if (IsEnabled)
            IsEnabled = false;
    }

    /// <summary>Eski sürüm Windows ile açılıyorsa artık bu kopya açılır; yoksa ekranda iki nişangâh olurdu.</summary>
    public void TakeOver()
    {
        if (Entry is not null)
            IsEnabled = true;
    }
}
