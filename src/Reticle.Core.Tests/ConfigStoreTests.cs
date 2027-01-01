using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly TempFolder _data = new(), _old = new();
    private readonly ConfigStore _store;

    public ConfigStoreTests() => _store = new ConfigStore(Path.Combine(_data.Path, "Reticle"));

    public void Dispose()
    {
        _data.Dispose();
        _old.Dispose();
    }

    private string JsonPath => Path.Combine(_data.Path, "Reticle", "reticle.json");

    [Fact]
    public void Fresh_install_starts_with_defaults_and_starter_presets()
    {
        var c = _store.Load(_old.Path);
        Assert.Equal(CrosshairDesign.Default, c.Current);
        Assert.Equal(["Classic Green", "Tiny Dot", "Turquoise T", "Ring and Dot", "Star", "Heart"], c.Presets.Select(p => p.Name));
        Assert.Null(c.Language);
        Assert.Equal(new Hotkey(3, 0x58), c.Hotkey);
    }

    [Fact]
    public void Saved_config_comes_back_unchanged()
    {
        var saved = new AppConfig
        {
            Current = new() { RingRadius = 20, RingSegments = 4, CenterShape = CenterShape.Heart, CenterSize = 12, Color = "#FF69B4" },
            Presets = [new("Çatı", new() { CenterShape = CenterShape.Roof }), new("Звезда", new() { CenterShape = CenterShape.Star })],
            ActivePreset = 1,
            Language = "ru",
            Hotkey = new(6, 0x48),
        };
        _store.Save(saved);
        var loaded = _store.Load(_old.Path);
        Assert.Equal(saved.Current, loaded.Current);
        Assert.Equal(saved.Presets, loaded.Presets);
        Assert.Equal((1, "ru", new Hotkey(6, 0x48)), (loaded.ActivePreset, loaded.Language, loaded.Hotkey));
    }

    [Fact]
    public void Existing_config_wins_over_legacy_files()
    {
        _store.Save(new AppConfig { Current = new() { Gap = 9 } });
        _old.Write("crosshair.ini", "[c]\nGap=1\n");
        Assert.Equal(9, _store.Load(_old.Path).Current.Gap);
    }

    [Fact]
    public void Deleted_presets_stay_deleted()
    {
        _store.Save(new AppConfig { Presets = [] });
        Assert.Empty(_store.Load(_old.Path).Presets);
    }

    [Theory]
    [InlineData("{ yarım kalmış")]
    [InlineData("")]
    [InlineData("null")]
    public void Broken_file_is_set_aside_and_defaults_are_used(string content)
    {
        _store.Save(new AppConfig());
        File.WriteAllText(JsonPath, content);
        Assert.Equal(CrosshairDesign.Default, _store.Load(_old.Path).Current);
        Assert.Equal(content, File.ReadAllText(JsonPath + ".bak"));
    }

    [Fact]
    public void Hand_edited_nonsense_is_repaired()
    {
        _store.Save(new AppConfig());
        File.WriteAllText(JsonPath, """
            { "Current": { "LineLength": 5000, "Color": null }, "Presets": [null, { "Name": null, "Design": null }, { "Name": "A", "Design": { "Gap": -4 } }],
              "ActivePreset": 12, "Language": "xx", "Hotkey": null, "Bilinmeyen": 1 }
            """);
        var c = _store.Load(_old.Path);
        Assert.Equal((40, "#00FF00"), (c.Current.LineLength, c.Current.Color));
        var preset = Assert.Single(c.Presets);
        Assert.Equal(("A", 0), (preset.Name, preset.Design.Gap));
        Assert.Equal((-1, null, new Hotkey(3, 0x58)), (c.ActivePreset, c.Language, c.Hotkey));
    }

    [Fact]
    public void File_saved_with_a_byte_order_mark_still_loads()
    {
        _store.Save(new AppConfig());
        File.WriteAllText(JsonPath, """{ "Current": { "Gap": 9 } }""", System.Text.Encoding.UTF8);
        Assert.Equal(9, _store.Load(_old.Path).Current.Gap);
    }

    /// <summary>Yeni sürümde eklenen bir ayar eski dosyalarda bulunmaz.</summary>
    [Fact]
    public void Settings_missing_from_the_file_take_their_defaults()
    {
        var c = AppConfig.FromUtf8("""{ "Current": { "Gap": 9 }, "Presets": [{ "Name": "A", "Design": {} }] }"""u8)!;
        Assert.Equal(new CrosshairDesign { Gap = 9 }, c.Current);
        Assert.Equal(CrosshairDesign.Default, c.Presets[0].Design);
        Assert.Equal(-1, c.ActivePreset);
    }

    [Fact]
    public void Imported_png_is_copied_next_to_the_config()
    {
        _old.Write("crosshair.ini", "[c]\nUsePng=1\n");
        _old.Write("presets.txt", "Resim\t8\t2\t4\t1\t0\t0\t255\t0\t100\t0\t1\t0\t1\t1\n");
        var source = _old.Write("crosshair.png", "png");
        var config = _store.Load(_old.Path);
        var copy = config.Current.ImagePath;
        Assert.Equal(copy, config.Presets[0].Design.ImagePath);
        Assert.Equal(Path.Combine(_data.Path, "Reticle", "crosshair.png"), copy);
        Assert.Equal("png", File.ReadAllText(copy!));
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void Config_survives_the_trip_to_the_overlay()
    {
        var sent = new AppConfig { Current = new() { RingRadius = 12 }, Language = "tr", Hotkey = new(5, 0x70) };
        var received = AppConfig.FromUtf8(sent.ToUtf8());
        Assert.Equal((sent.Current, "tr", sent.Hotkey), (received!.Current, received.Language, received.Hotkey));
        Assert.Null(AppConfig.FromUtf8("bozuk"u8));
        Assert.Null(AppConfig.FromUtf8([]));
    }
}
