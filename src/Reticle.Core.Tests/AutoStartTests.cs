using Microsoft.Win32;
using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class AutoStartTests : IDisposable
{
    // Gerçek Run anahtarına dokunmaz.
    private readonly string _key = @"Software\ReticleTest-" + Guid.NewGuid().ToString("N");

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_key, throwOnMissingSubKey: false);

    [Fact]
    public void Can_be_turned_on_and_off()
    {
        var start = new AutoStart(@"C:\Program Files\Reticle\Reticle.exe", _key);
        Assert.False(start.IsEnabled);
        start.IsEnabled = true;
        Assert.True(start.IsEnabled);
        using (var key = Registry.CurrentUser.OpenSubKey(_key))
            Assert.Equal("\"C:\\Program Files\\Reticle\\Reticle.exe\"", key!.GetValue("Reticle"));
        start.IsEnabled = false;
        start.IsEnabled = false;
        Assert.False(start.IsEnabled);
    }

    [Fact]
    public void Entry_of_an_old_copy_does_not_count_but_is_replaced()
    {
        new AutoStart(@"C:\Eski\Reticle.exe", _key).IsEnabled = true;
        var start = new AutoStart(@"C:\Yeni\Reticle.exe", _key);
        Assert.False(start.IsEnabled);
        start.IsEnabled = true;
        Assert.True(start.IsEnabled);
    }
}
