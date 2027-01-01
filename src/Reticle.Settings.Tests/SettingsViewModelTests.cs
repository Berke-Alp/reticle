using Microsoft.Win32;
using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class SettingsViewModelTests : IDisposable
{
    private const uint Ctrl = 2, Shift = 4, KeyA = 0x41, F6 = 0x75, F12 = 0x7B, F13 = 0x7C;

    private readonly string _runKey = @"Software\ReticleTests\" + Guid.NewGuid();
    private readonly FakeOverlay _overlay = new() { Visible = true };
    private readonly MainViewModel _main;
    private readonly SettingsViewModel _settings;

    public SettingsViewModelTests()
    {
        _main = new MainViewModel(new ConfigStore(Path.Combine(Path.GetTempPath(), "reticle-kullanilmaz")), new AppConfig(),
            _overlay, new AutoStart(@"C:\Oyun\Reticle.exe", _runKey), new FakeUpdater(), "en");
        _settings = _main.Settings;
    }

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_runKey, throwOnMissingSubKey: false);

    [Fact]
    public void Choosing_a_language_applies_everywhere_at_once()
    {
        Assert.Equal("en", _settings.Language);
        _settings.Language = "ru";
        Assert.Equal(("ru", "ru", "Редактор"), (_main.Config.Language, _overlay.Received[^1].Language, _main.PageTitle));
        Assert.Equal("Нажмите на поле и введите новое сочетание.", _settings.ShortcutNote);
    }

    [Fact]
    public void Start_with_windows_is_written_and_removed()
    {
        Assert.False(_settings.StartWithWindows);
        _settings.StartWithWindows = true;
        Assert.True(_settings.StartWithWindows);
        Assert.True(new AutoStart(@"C:\Oyun\Reticle.exe", _runKey).IsEnabled);
        _settings.StartWithWindows = false;
        Assert.False(new AutoStart(@"C:\Oyun\Reticle.exe", _runKey).IsEnabled);
    }

    [Fact]
    public void Pressing_new_keys_changes_the_shortcut()
    {
        Assert.Equal("Ctrl + Alt + X", _settings.ShortcutText);
        _settings.Listen();
        Assert.Equal("Press keys…", _settings.ShortcutText);
        _settings.Capture(new Hotkey(Ctrl | Shift, KeyA));
        Assert.Equal((false, "Ctrl + Shift + A", false), (_settings.IsListening, _settings.ShortcutText, _settings.HasShortcutWarning));
        Assert.Equal(new Hotkey(Ctrl | Shift, KeyA), _overlay.Received[^1].Hotkey);
        _settings.ResetShortcut();
        Assert.Equal(Hotkey.Default, _main.Config.Hotkey);
    }

    [Theory]
    [InlineData(KeyA, false)]
    [InlineData(F12, false)] // Windows tek başına F12'yi hata ayıklayıcıya ayırıyor
    [InlineData(F6, true)]
    [InlineData(F13, true)] // oyun farelerinin makro tuşları
    public void Only_function_keys_work_alone(uint key, bool allowed)
    {
        _settings.Listen();
        _settings.Capture(new Hotkey(0, key));
        Assert.False(_settings.IsListening);
        Assert.Equal(!allowed, _settings.HasShortcutWarning);
        Assert.Equal(allowed ? new Hotkey(0, key) : Hotkey.Default, _main.Config.Hotkey);
        if (!allowed)
            Assert.Equal("Combine it with Ctrl, Alt or Shift.", _settings.ShortcutNote);
    }

    [Fact]
    public void A_taken_shortcut_warns_and_keeps_the_old_one()
    {
        _overlay.TakenKey = KeyA;
        _settings.Listen();
        _settings.Capture(new Hotkey(Ctrl, KeyA));
        Assert.True(_settings.HasShortcutWarning);
        Assert.Equal("Ctrl + A is used by another program. Your old shortcut still works.", _settings.ShortcutNote);
        Assert.Equal("Ctrl + Alt + X", _settings.ShortcutText);
        _settings.Listen(); // yeniden denerken eski uyarı kalmasın
        Assert.False(_settings.HasShortcutWarning);
        _settings.StopListening();
        Assert.Equal("Ctrl + Alt + X", _settings.ShortcutText);
    }

    [Fact]
    public void A_shortcut_that_never_worked_is_reported_honestly()
    {
        _overlay.TakenKey = Hotkey.Default.Key;
        _main.Connect();
        Assert.True(_settings.HasShortcutWarning);
        Assert.Equal("Ctrl + Alt + X is used by another program. Pick another shortcut in Settings.", _settings.ShortcutNote);
        _settings.Capture(new Hotkey(Ctrl, KeyA));
        Assert.False(_settings.HasShortcutWarning);
    }

    [Fact]
    public void The_warning_clears_when_the_other_program_lets_go()
    {
        _overlay.TakenKey = Hotkey.Default.Key;
        _main.Connect();
        _overlay.TakenKey = 0;
        _main.Editor.TStyle = true; // her değişiklikte overlay yeniden dener
        Assert.False(_settings.HasShortcutWarning);
    }
}
