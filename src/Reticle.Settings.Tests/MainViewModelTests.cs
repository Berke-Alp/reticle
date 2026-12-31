using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "reticle-" + Guid.NewGuid());
    private readonly FakeOverlay _overlay = new();
    private readonly ConfigStore _store;

    public MainViewModelTests() => _store = new ConfigStore(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private MainViewModel Create(AppConfig? config = null) => new(_store, config ?? new AppConfig(), _overlay, "en");

    private static AppConfig WithGap(AppConfig config, int gap) => config with { Current = config.Current with { Gap = gap } };

    [Fact]
    public void Opening_saves_first_then_starts_a_missing_overlay()
    {
        _overlay.OnStart = () => Assert.True(_store.Exists);
        Create().Connect();
        Assert.Equal(1, _overlay.Starts);
    }

    [Fact]
    public void Opening_reuses_a_running_overlay()
    {
        _overlay.Visible = false;
        var vm = Create();
        vm.Connect();
        Assert.Equal(0, _overlay.Starts);
        Assert.False(vm.CrosshairVisible);
        Assert.Single(_overlay.Received);
    }

    [Fact]
    public void Changes_reach_the_overlay_at_once_and_the_disk_later()
    {
        _overlay.Visible = true;
        var vm = Create();
        vm.Connect();
        vm.Update(WithGap(vm.Config, 9));
        Assert.Equal(9, _overlay.Received[^1].Current.Gap);
        Assert.NotEqual(9, _store.Load(_folder).Current.Gap);
        vm.SaveNow();
        Assert.Equal(9, _store.Load(_folder).Current.Gap);
    }

    [Fact]
    public void A_taken_shortcut_is_not_kept()
    {
        _overlay.Visible = true;
        _overlay.TakenKey = 0x78;
        var vm = Create();
        var result = vm.Update(vm.Config with { Hotkey = new Hotkey(3, 0x78) });
        Assert.Equal(SendResult.HotkeyTaken, result);
        Assert.Equal(Hotkey.Default, vm.Config.Hotkey);
    }

    [Fact]
    public void An_overlay_that_appears_later_gets_the_latest_config()
    {
        var vm = Create();
        vm.Connect();
        vm.Update(WithGap(vm.Config, 7));
        _overlay.Visible = true;
        vm.RefreshVisibility();
        Assert.True(vm.CrosshairVisible);
        Assert.Equal(7, _overlay.Received[^1].Current.Gap);
        var count = _overlay.Received.Count;
        vm.RefreshVisibility();
        Assert.Equal(count, _overlay.Received.Count);
    }

    [Fact]
    public void The_switch_follows_the_overlay()
    {
        _overlay.Visible = true;
        var vm = Create();
        vm.Connect();
        vm.CrosshairVisible = false;
        Assert.False(_overlay.Visible);
        _overlay.Visible = true; // kısayolla açıldı
        vm.RefreshVisibility();
        Assert.True(vm.CrosshairVisible);
        _overlay.Visible = null; // tray'den çıkıldı
        vm.RefreshVisibility();
        Assert.False(vm.CrosshairVisible);
        var starts = _overlay.Starts;
        vm.CrosshairVisible = true;
        Assert.Equal(starts + 1, _overlay.Starts);
    }

    [Fact]
    public void A_failed_save_is_reported_and_clears_after_a_good_one()
    {
        File.WriteAllText(_folder, "klasör yerine dosya");
        var vm = Create();
        vm.SaveNow();
        Assert.True(vm.SaveFailed);
        File.Delete(_folder);
        vm.SaveNow();
        Assert.False(vm.SaveFailed);
    }

    [Fact]
    public void Language_falls_back_to_windows_until_one_is_chosen()
    {
        Assert.Equal("en", Create().Language);
        Assert.Equal("ru", Create(new AppConfig { Language = "ru" }).Language);
    }

    private sealed class FakeOverlay : IOverlay
    {
        public bool? Visible;
        public uint TakenKey;
        public int Starts;
        public Action? OnStart;
        public List<AppConfig> Received { get; } = [];

        public SendResult Send(AppConfig config)
        {
            if (Visible is null)
                return SendResult.NotRunning;
            Received.Add(config);
            return config.Hotkey.Key == TakenKey ? SendResult.HotkeyTaken : SendResult.Applied;
        }

        public bool? IsVisible() => Visible;

        public bool? ToggleVisibility() => Visible = !Visible;

        public void Start()
        {
            Starts++;
            OnStart?.Invoke();
        }
    }
}
