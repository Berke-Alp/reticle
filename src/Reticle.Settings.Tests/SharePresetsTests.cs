using Reticle.Core;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class SharePresetsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("reticle-test-").FullName;
    private readonly MainViewModel _main;
    private readonly PresetsViewModel _presets;

    public SharePresetsTests()
    {
        var config = new AppConfig { Presets = [new("A", new() { Gap = 1 }), new("B", new() { Gap = 2 })], ActivePreset = 1, Language = "en" };
        _main = new MainViewModel(new ConfigStore(Path.Combine(_folder, "data")), config, new FakeOverlay { Visible = true }, new AutoStart("yok", @"Software\ReticleTests\yok"), new FakeUpdater(), "en");
        _presets = _main.Presets;
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Target => Path.Combine(_folder, "x.reticle");
    private IEnumerable<string> Names => _main.Config.Presets.Select(p => p.Name);

    [Fact]
    public void Imported_presets_are_added_and_never_replace_anything()
    {
        _presets.ExportAll(Target);
        Assert.Equal(("Saved to x.reticle", false), (_presets.Note, _presets.NoteIsWarning));
        _presets.Cards[0].NameInput = "";
        _presets.Import(Target);
        Assert.Equal(("Crosshairs added: 2", false), (_presets.Note, _presets.NoteIsWarning));
        Assert.Equal(["A", "B", "A 2", "B 2"], Names);
        Assert.Equal((1, 2), (_main.Config.ActivePreset, _main.Config.Presets[3].Design.Gap));
        _presets.Import(Target);
        Assert.Equal(["A", "B", "A 2", "B 2", "A 3", "B 3"], Names);
        Assert.Equal("en", _main.Config.Language);
    }

    [Fact]
    public void One_card_can_be_shared_alone()
    {
        _presets.Export(_presets.Cards[1], Target);
        _presets.Import(Target);
        Assert.Equal(["A", "B", "B 2"], Names);
    }

    [Fact]
    public void A_bad_file_adds_nothing_and_says_so()
    {
        File.WriteAllText(Target, "merhaba");
        var before = _main.Config;
        foreach (var file in new[] { Target, Path.Combine(_folder, "yok.reticle") })
        {
            _presets.Import(file);
            Assert.Same(before, _main.Config);
            Assert.True(_presets.NoteIsWarning);
            Assert.StartsWith("That file can’t be opened", _presets.Note);
        }
    }

    [Fact]
    public void Failed_exports_are_reported()
    {
        _presets.ExportAll(Path.Combine(_folder, "yok", "x.reticle"));
        Assert.Equal((true, "x.reticle can’t be saved. Try another folder."), (_presets.NoteIsWarning, _presets.Note));
        _main.Update(_main.Config with { Presets = [new("Kayıp", new(), new CustomImage(Path.Combine(_folder, "yok.png")))], ActivePreset = -1 });
        _presets.ExportAll(Target);
        Assert.Equal((true, "Nothing was saved, the image of “Kayıp” is missing."), (_presets.NoteIsWarning, _presets.Note));
    }

    [Fact]
    public void The_note_gives_way_to_the_count_again()
    {
        Assert.Equal("Saved crosshairs: 2", _presets.Note);
        _presets.ExportAll(Target);
        _presets.Cards[0].Delete();
        Assert.Equal("Saved crosshairs: 1", _presets.Note);
        _presets.ExportAll(Target);
        _main.Page = Page.Settings;
        Assert.Equal("Saved crosshairs: 1", _presets.Note);
    }

    [Theory]
    [InlineData("Benim nişanım", "Benim nişanım")]
    [InlineData("a/b:c?", "a_b_c_")]
    [InlineData(" . ", "Reticle")]
    public void File_names_are_suggested_from_the_preset(string name, string expected) =>
        Assert.Equal(expected, PresetsViewModel.FileNameFor(name));
}
