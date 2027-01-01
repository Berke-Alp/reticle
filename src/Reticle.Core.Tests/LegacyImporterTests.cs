using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class LegacyImporterTests : IDisposable
{
    // 1.0.5'in gerçek çıktısı.
    private const string Ini = """
        [app]
        IconVer=4
        [ui]
        Active=-1
        [c]
        Length=0
        Thickness=2
        Gap=4
        Outline=1
        Center dot=3
        Red=255
        Green=0
        Blue=0
        Opacity %=100
        TStyle=0
        UsePng=0
        Shape=1
        Custom=0
        ColorIdx=3
        """;
    private const string Presets =
        "Classic Green\t8\t2\t4\t1\t0\t0\t255\t0\t100\t0\t0\t0\t0\t1\n" +
        "Tiny Dot\t0\t1\t0\t1\t4\t255\t255\t255\t100\t0\t0\t1\t0\t0\n" +
        "Turquoise T\t10\t2\t3\t1\t2\t64\t224\t208\t100\t1\t0\t2\t0\t4\n";

    private readonly TempFolder _old = new();

    public void Dispose() => _old.Dispose();

    private AppConfig Import() => LegacyImporter.TryImport(_old.Path) ?? throw new InvalidOperationException("aktarılmadı");

    [Fact]
    public void Empty_folder_has_nothing_to_import() => Assert.Null(LegacyImporter.TryImport(_old.Path));

    [Fact]
    public void Current_crosshair_is_imported_with_the_same_look()
    {
        _old.Write("crosshair.ini", Ini);
        var c = Import().Current;
        Assert.Equal((0, 2, 4, 1), (c.LineLength, c.LineThickness, c.Gap, c.Outline));
        // 1.0.5 bu ayarda 3 değil 4 px çiziyordu (kalınlık çift olduğu için).
        Assert.Equal((CenterShape.Circle, 4), (c.CenterShape, c.CenterSize));
        Assert.Equal("#FF0000", c.Color);
        Assert.Equal(0, c.RingRadius);
    }

    [Fact]
    public void Presets_are_imported_in_order()
    {
        _old.Write("crosshair.ini", Ini);
        _old.Write("presets.txt", Presets);
        var p = Import().Presets;
        Assert.Equal(["Classic Green", "Tiny Dot", "Turquoise T"], p.Select(x => x.Name));
        Assert.Equal(CrosshairDesign.Default, p[0].Design);
        Assert.Equal((true, CenterShape.Diamond, "#40E0D0"), (p[2].Design.TStyle, p[2].Design.CenterShape, p[2].Design.Color));
    }

    [Fact]
    public void Custom_rgb_wins_over_color_index()
    {
        _old.Write("crosshair.ini", Ini.Replace("Custom=0", "Custom=1").Replace("Blue=0", "Blue=17"));
        Assert.Equal("#FF0011", Import().Current.Color);
    }

    [Fact]
    public void Out_of_range_and_missing_values_fall_back()
    {
        _old.Write("crosshair.ini", "[c]\nLength=999\nGap=abc\nColorIdx=77\n");
        var c = Import().Current;
        Assert.Equal((40, 4, 2), (c.LineLength, c.Gap, c.LineThickness));
        Assert.Equal("#FF69B4", c.Color); // 1.0.5 gibi son renge çekilir
    }

    // 1.1.0'ın (hairline.cpp) yazdığı biçim: 0-7 şekiller, halka, dil ve kısayol.
    private const string NewerIni = """
        [app]
        IconVer=5
        [ui]
        Active=1
        Lang=2
        HkMods=6
        HkVk=117
        [c]
        Length=0
        Thickness=2
        Gap=4
        Outline=1
        Center dot=10
        Red=255
        Green=105
        Blue=180
        Opacity %=100
        TStyle=0
        UsePng=0
        Shape=6
        Custom=1
        ColorIdx=1
        RingSize=14
        RingWidth=3
        RingStyle=1
        """;

    [Fact]
    public void Newer_version_brings_ring_language_and_shortcut()
    {
        _old.Write("crosshair.ini", NewerIni);
        var config = Import();
        Assert.Equal(("ru", new Hotkey(6, 117)), (config.Language, config.Hotkey));
        var c = config.Current;
        Assert.Equal((CenterShape.Heart, "#FF69B4"), (c.CenterShape, c.Color));
        Assert.Equal((14, 3, 16, 9), (c.RingRadius, c.RingThickness, c.RingSegments, c.RingGapDegrees));
    }

    [Fact]
    public void Older_version_keeps_the_default_language_and_shortcut()
    {
        _old.Write("crosshair.ini", Ini);
        Assert.Equal((null, Hotkey.Default), (Import().Language, Import().Hotkey));
    }

    [Theory]
    [InlineData("HkMods=0")] // çalışmayan bir kısayol yerine varsayılan
    [InlineData("HkMods=abc")]
    public void Unusable_shortcut_falls_back(string line)
    {
        _old.Write("crosshair.ini", NewerIni.Replace("HkMods=6", line));
        Assert.Equal(Hotkey.Default, Import().Hotkey);
    }

    // Aynı değerde bu şekiller eskisinde daha büyük çiziliyordu; ekrandaki boyut korunur.
    [Theory]
    [InlineData(0, CenterShape.Square, 20)]
    [InlineData(1, CenterShape.Circle, 20)]
    [InlineData(2, CenterShape.Diamond, 20)]
    [InlineData(3, CenterShape.Triangle, 24)]
    [InlineData(4, CenterShape.Roof, 28)]
    [InlineData(5, CenterShape.Star, 26)]
    [InlineData(6, CenterShape.Heart, 26)]
    [InlineData(7, CenterShape.Hexagon, 24)]
    public void Every_shape_keeps_its_kind_and_size(int old, CenterShape shape, int size)
    {
        _old.Write("crosshair.ini", NewerIni.Replace("Shape=6", $"Shape={old}").Replace("Center dot=10", "Center dot=20"));
        Assert.Equal((shape, size), (Import().Current.CenterShape, Import().Current.CenterSize));
    }

    [Theory]
    [InlineData(0, 1, 30)]
    [InlineData(1, 16, 9)]
    [InlineData(2, 4, 34)]
    public void Ring_styles_become_segments(int style, int segments, int gap)
    {
        _old.Write("crosshair.ini", NewerIni.Replace("RingStyle=1", $"RingStyle={style}"));
        Assert.Equal((segments, gap), (Import().Current.RingSegments, Import().Current.RingGapDegrees));
    }

    [Fact]
    public void Preset_with_the_custom_image_keeps_it()
    {
        _old.Write("crosshair.ini", Ini);
        _old.Write("presets.txt", Presets + "Resim\t8\t2\t4\t1\t0\t0\t255\t0\t100\t0\t1\t0\t1\t1\n");
        var png = _old.Write("crosshair.png", "png");
        Assert.Equal([null, null, null, png], Import().Presets.Select(p => p.Image?.Path));
    }

    [Fact]
    public void Starter_presets_show_off_the_ring_and_shapes()
    {
        var starters = LegacyImporter.StarterPresets;
        Assert.Equal(["Classic Green", "Tiny Dot", "Turquoise T", "Ring and Dot", "Star", "Heart"], starters.Select(p => p.Name));
        Assert.Equal((14, 1, CenterShape.Circle), (starters[3].Design.RingRadius, starters[3].Design.RingSegments, starters[3].Design.CenterShape));
        Assert.Equal((CenterShape.Star, "#FFE63C"), (starters[4].Design.CenterShape, starters[4].Design.Color));
        Assert.Equal((CenterShape.Heart, "#FF69B4"), (starters[5].Design.CenterShape, starters[5].Design.Color));
    }

    [Fact]
    public void Broken_preset_lines_do_not_stop_the_import()
    {
        _old.Write("crosshair.ini", Ini);
        _old.Write("presets.txt", "\n\t8\t2\nAdı çok kısa\nŞık Nişan\t12\t3\nx");
        var p = Import().Presets;
        Assert.Equal(["Şık Nişan"], p.Select(x => x.Name));
        Assert.Equal((12, 3, 4), (p[0].Design.LineLength, p[0].Design.LineThickness, p[0].Design.Gap));
    }

    [Theory]
    [InlineData("Active=1", 1)]
    [InlineData("Active=9", -1)]
    [InlineData("Active=-1", -1)]
    public void Active_preset_is_kept_only_when_it_exists(string line, int expected)
    {
        _old.Write("crosshair.ini", Ini.Replace("Active=-1", line));
        _old.Write("presets.txt", Presets);
        Assert.Equal(expected, Import().ActivePreset);
    }

    [Fact]
    public void Png_is_used_only_when_enabled_and_present()
    {
        _old.Write("crosshair.ini", Ini.Replace("UsePng=0", "UsePng=1"));
        Assert.Null(Import().ShownImage);
        var png = _old.Write("crosshair.png", "png");
        Assert.Equal((png, "crosshair.png", 100), (Import().ShownImage?.Path, Import().Image?.Name, Import().Image?.Size));
        _old.Write("crosshair.ini", Ini);
        Assert.Null(Import().ShownImage);
    }
}
