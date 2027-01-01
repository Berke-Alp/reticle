using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class UpdateViewModelTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("reticle-").FullName;
    private readonly FakeUpdater _updater = new();

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private MainViewModel Open() => new(new ConfigStore(_folder), new AppConfig(), new FakeOverlay { Visible = true },
        new AutoStart("yok", @"Software\ReticleTests\yok"), _updater, "en");

    [Fact]
    public void Hidden_when_not_installed_with_the_setup()
    {
        _updater.IsInstalled = false;
        Assert.False(Open().Settings.Updates.IsAvailable);
    }

    [Fact]
    public async Task Finds_downloads_and_offers_a_restart()
    {
        var updates = Open().Settings.Updates;
        Assert.Equal(("Check for updates", true), (updates.ButtonText, updates.CanPress));
        var work = updates.Press();
        Assert.Equal(("Checking for updates…", false), (updates.Note, updates.CanPress));
        await updates.Press(); // ikinci tıklama yeni iş başlatmaz
        Assert.Equal(1, _updater.Checks);
        _updater.Progress!(40);
        Assert.Equal("Downloading the update… 40%", updates.Note);
        _updater.Server.SetResult("2.1.0");
        await work;
        Assert.Equal(("Version 2.1.0 is ready.", "Restart and update", true), (updates.Note, updates.ButtonText, updates.CanPress));
        await updates.Press();
        Assert.Equal((1, 1), (_updater.Checks, _updater.Restarts));
    }

    [Fact]
    public async Task Says_when_there_is_nothing_new_or_no_connection()
    {
        var updates = Open().Settings.Updates;
        var work = updates.Press();
        _updater.Server.SetResult(null);
        await work;
        Assert.Equal(("You have the latest version.", false), (updates.Note, updates.HasFailed));
        work = updates.Press();
        _updater.Server.SetException(new HttpRequestException());
        await work;
        Assert.Equal(("Couldn’t check for updates. Check your connection and try again.", true, true), (updates.Note, updates.HasFailed, updates.CanPress));
    }

    [Fact]
    public async Task An_update_downloaded_earlier_is_offered_and_changes_are_saved_first()
    {
        _updater.ReadyVersion = "2.1.0";
        var main = Open();
        Assert.Equal("Restart and update", main.Settings.Updates.ButtonText);
        main.Settings.Language = "tr";
        Assert.Equal("2.1.0 sürümü hazır.", main.Settings.Updates.Note);
        await main.Settings.Updates.Press();
        Assert.Equal(1, _updater.Restarts);
        Assert.Equal("tr", new ConfigStore(_folder).Load(_folder).Language);
    }
}
