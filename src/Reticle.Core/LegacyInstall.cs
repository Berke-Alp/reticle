using Microsoft.Win32;

namespace Reticle.Core;

/// <summary>Eski C++ sürümünü bulur. Ayarlarını kendi exe'sinin yanında tutuyordu.</summary>
public static class LegacyInstall
{
    /// <returns>Eski ayarların olduğu klasör; yoksa null.</returns>
    public static string? FindFolder(string runKey = AutoStart.RunKey,
        string uninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Reticle")
    {
        // Eski kurulum 32 bit'ti; herkes için kurulduysa kaydı 32 bit bölümündedir.
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
        string?[] folders =
        [
            AppContext.BaseDirectory, // Yenisi eskisinin üstüne kopyalanmış olabilir.
            FolderOf(Read(Registry.CurrentUser, runKey, AppInfo.Name)),
            FolderOf(Read(Registry.CurrentUser, uninstallKey, "UninstallString")),
            FolderOf(Read(machine, uninstallKey, "UninstallString")),
        ];
        return folders.FirstOrDefault(folder => folder is not null && LegacyImporter.HasFiles(folder));
    }

    private static string? Read(RegistryKey root, string path, string value)
    {
        using var key = root.OpenSubKey(path);
        return key?.GetValue(value) as string;
    }

    /// <param name="command">Yol tırnak içinde, arkasında parametre olabilir.</param>
    private static string? FolderOf(string? command) =>
        command is ['"', .. var quoted] ? Path.GetDirectoryName(quoted.Split('"')[0]) : Path.GetDirectoryName(command);
}
