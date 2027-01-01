using Microsoft.Win32;
using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class LegacyInstallTests : IDisposable
{
    private readonly string _root = @"Software\ReticleTest-" + Guid.NewGuid().ToString("N");
    private readonly TempFolder _old = new();

    private string RunKey => _root + @"\Run";
    private string UninstallKey => _root + @"\Uninstall";

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);
        _old.Dispose();
    }

    [Fact]
    public void Nothing_is_found_without_an_old_copy() => Assert.Null(LegacyInstall.FindFolder(RunKey, UninstallKey));

    [Fact]
    public void Found_through_the_startup_entry()
    {
        File.WriteAllText(Path.Combine(_old.Path, "crosshair.ini"), "[c]");
        new AutoStart(Path.Combine(_old.Path, "Reticle.exe"), RunKey).IsEnabled = true;
        Assert.Equal(_old.Path, LegacyInstall.FindFolder(RunKey, UninstallKey));
    }

    [Fact]
    public void Found_through_the_uninstall_entry()
    {
        File.WriteAllText(Path.Combine(_old.Path, "presets.txt"), "");
        using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            key.SetValue("UninstallString", $"\"{_old.Path}\\Uninstall.exe\"");
        Assert.Equal(_old.Path, LegacyInstall.FindFolder(RunKey, UninstallKey));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"")]
    [InlineData("Reticle.exe")]
    [InlineData("\"C:\\yok\\bo|zuk\\Reticle.exe\" --x")]
    public void Entries_that_lead_nowhere_are_ignored(string command)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            key.SetValue("Reticle", command);
        Assert.Null(LegacyInstall.FindFolder(RunKey, UninstallKey));
    }
}
