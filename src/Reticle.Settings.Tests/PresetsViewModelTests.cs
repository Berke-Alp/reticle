using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class PresetsViewModelTests
{
    private static readonly CrosshairDesign Dot = new() { LineLength = 0, CenterSize = 4 };
    private static readonly CrosshairDesign Wide = new() { Gap = 9 };

    private readonly FakeOverlay _overlay = new() { Visible = true };
    private readonly MainViewModel _main;
    private readonly PresetsViewModel _presets;

    public PresetsViewModelTests()
    {
        var config = new AppConfig { Presets = [new("A", Dot), new("B", Wide), new("C", new())], ActivePreset = 1, Current = Wide };
        // Hiçbir test diske yazmaz.
        _main = new MainViewModel(new ConfigStore(Path.Combine(Path.GetTempPath(), "reticle-kullanilmaz")), config, _overlay, new AutoStart("yok", @"Software\ReticleTests\yok"), new FakeUpdater(), "en");
        _presets = _main.Presets;
    }

    private IEnumerable<string> Names => _main.Config.Presets.Select(p => p.Name);

    [Fact]
    public void Cards_mirror_the_saved_presets()
    {
        Assert.Equal(["A", "B", "C"], _presets.Cards.Select(c => c.Name));
        Assert.Equal([false, true, false], _presets.Cards.Select(c => c.IsActive));
        Assert.Equal((Dot, "Apply: A"), (_presets.Cards[0].Design, _presets.Cards[0].ApplyLabel));
        Assert.Equal("Saved crosshairs: 3", _presets.CountText);
        Assert.False(_presets.IsEmpty);
    }

    [Fact]
    public void Applying_shows_the_preset_at_once()
    {
        _presets.Cards[0].Apply();
        Assert.Equal((Dot, 0), (_overlay.Received[^1].Current, _main.Config.ActivePreset));
        Assert.Equal([true, false, false], _presets.Cards.Select(c => c.IsActive));
        Assert.Equal("A", _main.Editor.ActiveName);
    }

    [Fact]
    public void Saving_from_here_or_the_editor_adds_a_card()
    {
        _presets.SaveCurrent();
        _main.Editor.SaveAsNew();
        Assert.Equal(["A", "B", "C", "Crosshair 4", "Crosshair 5"], _presets.Cards.Select(c => c.Name));
        Assert.True(_presets.Cards[4].IsActive);
    }

    [Theory]
    [InlineData("  Yeni ad ", "Yeni ad")]
    [InlineData("   ", "A")]
    public void Renaming_trims_and_never_leaves_a_blank_name(string typed, string expected)
    {
        var card = _presets.Cards[0];
        card.BeginRename();
        Assert.Equal((true, "A"), (card.IsEditing, card.NameInput));
        card.NameInput = typed;
        card.EndRename();
        Assert.False(card.IsEditing);
        Assert.Equal([expected, "B", "C"], Names);
        Assert.Equal(1, _main.Config.ActivePreset);
    }

    [Fact]
    public void Escaping_a_rename_keeps_the_old_name_even_when_focus_leaves()
    {
        var card = _presets.Cards[0];
        card.BeginRename();
        card.NameInput = "X";
        card.CancelRename();
        card.EndRename(); // kutu kaybolunca odak kaybı da bildirilir
        Assert.Equal(["A", "B", "C"], Names);
    }

    [Fact]
    public void Replacing_stores_the_current_crosshair_and_makes_it_active()
    {
        _presets.Cards[2].ReplaceWithCurrent();
        Assert.Equal((Wide, 2), (_main.Config.Presets[2].Design, _main.Config.ActivePreset));
        Assert.Equal("C", _presets.Cards[2].Name);
        Assert.Equal(Wide, _presets.Cards[2].Design);
    }

    [Theory]
    [InlineData(0, 0)] // etkin olan bir sıra kayar
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    public void Deleting_keeps_the_right_preset_active(int delete, int activeAfter)
    {
        _presets.Cards[delete].Delete();
        Assert.Equal(2, _presets.Cards.Count);
        Assert.Equal(activeAfter, _main.Config.ActivePreset);
        Assert.Equal(Wide, _main.Config.Current); // ekrandaki nişangâh değişmez
        if (activeAfter >= 0)
            Assert.Equal("B", _presets.Cards.Single(c => c.IsActive).Name);
    }

    [Fact]
    public void Deleting_everything_shows_the_empty_note()
    {
        while (_presets.Cards.Count > 0)
            _presets.Cards[0].Delete();
        Assert.True(_presets.IsEmpty);
    }

    [Fact]
    public void Editing_the_crosshair_does_not_touch_the_cards()
    {
        var changes = 0;
        _presets.Cards[0].PropertyChanged += (_, _) => changes++;
        _presets.Cards.CollectionChanged += (_, _) => changes++;
        _main.Editor.LineSliders[0].Value = 20;
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Images_are_saved_shown_and_applied_like_drawings()
    {
        var image = new CustomImage("a.png", X: 40, Size: 150);
        _main.Update(_main.Config with { Image = image, UseImage = true });
        Assert.DoesNotContain(_presets.Cards, c => c.IsActive); // ekranda B değil görsel var
        _presets.SaveCurrent();
        Assert.Equal((image, true), (_presets.Cards[3].Image, _presets.Cards[3].IsActive));
        _presets.Cards[1].Apply();
        Assert.Equal((null, Wide), (_main.Config.ShownImage, _main.Config.Current));
        Assert.Equal([false, true, false, false], _presets.Cards.Select(c => c.IsActive));
        _presets.Cards[3].Apply();
        Assert.Equal(image, _overlay.Received[^1].ShownImage);
        _presets.Cards[0].ReplaceWithCurrent();
        Assert.Equal(image, _main.Config.Presets[0].Image);
    }

    [Fact]
    public void Texts_follow_the_language()
    {
        _main.Update(_main.Config with { Language = "tr" });
        Assert.Equal(("Kayıtlı nişangâh: 3", "Uygula: A"), (_presets.CountText, _presets.Cards[0].ApplyLabel));
    }
}
