using Reticle.Core;
using Reticle.Core.Localization;
using Reticle.Settings.ViewModels;
using Xunit;

namespace Reticle.Settings.Tests;

public sealed class EditorViewModelTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("reticle-test-").FullName;
    private readonly FakeOverlay _overlay = new() { Visible = true };
    private readonly MainViewModel _main;
    private readonly EditorViewModel _editor;

    public EditorViewModelTests()
    {
        _main = new MainViewModel(new ConfigStore(Path.Combine(_folder, "data")), new AppConfig(), _overlay, new AutoStart("yok", @"Software\ReticleTests\yok"), new FakeUpdater(), "en");
        _editor = _main.Editor;
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private CrosshairDesign Sent => _overlay.Received[^1].Current;

    private IEnumerable<SettingSlider> AllSliders =>
        [.. _editor.LineSliders, .. _editor.CenterSliders, .. _editor.RingSliders, .. _editor.LookSliders];

    [Fact]
    public void Every_slider_changes_its_own_setting_within_the_allowed_range()
    {
        var seen = new HashSet<CrosshairDesign>();
        foreach (var slider in AllSliders)
        {
            _editor.Reset();
            foreach (var value in new[] { slider.Minimum, slider.Maximum })
            {
                slider.Value = value;
                Assert.Equal(value, slider.Value);
                Assert.Equal(_main.Config.Current.Clamped(), _main.Config.Current);
            }
            Assert.True(seen.Add(_main.Config.Current), $"{slider.Label} başka bir sürgüyle aynı ayarı değiştiriyor");
        }
        Assert.Equal(12, seen.Count);
    }

    [Fact]
    public void Slider_values_are_shown_with_their_units()
    {
        string Show(IEnumerable<SettingSlider> sliders, int index, double value)
        {
            var slider = sliders.ElementAt(index);
            slider.Value = value;
            return slider.Display;
        }
        Assert.Equal("Off", Show(_editor.LineSliders, 0, 0));
        Assert.Equal("12 px", Show(_editor.LineSliders, 0, 12));
        Assert.Equal("45°", Show(_editor.LineSliders, 3, 45));
        Assert.Equal("Full", Show(_editor.RingSliders, 2, 1));
        Assert.Equal("3", Show(_editor.RingSliders, 2, 3));
        Assert.Equal("80%", Show(_editor.LookSliders, 0, 80));
        _main.Update(_main.Config with { Language = "tr" });
        Assert.Equal("%80", _editor.LookSliders[0].Display);
        Assert.Equal("Opaklık", _editor.LookSliders[0].Label);
    }

    [Theory]
    [InlineData(CenterShape.Circle, 4)]
    [InlineData(CenterShape.Heart, 16)]
    [InlineData(CenterShape.Hexagon, 16)]
    public void Picking_a_shape_turns_the_center_on_at_a_readable_size(CenterShape shape, int size)
    {
        Assert.Null(_editor.Shape);
        _editor.Shape = shape;
        Assert.Equal((shape, size), (Sent.CenterShape, Sent.CenterSize));
        _editor.CenterSliders[0].Value = 9;
        _editor.Shape = CenterShape.Star;
        Assert.Equal((CenterShape.Star, 9), (Sent.CenterShape, Sent.CenterSize));
    }

    [Fact]
    public void More_ring_segments_leave_less_room_for_the_gap()
    {
        SettingSlider segments = _editor.RingSliders[2], gap = _editor.RingSliders[3];
        Assert.Equal(80, gap.Maximum);
        segments.Value = 16;
        Assert.Equal((16, 20), (Sent.RingSegments, Sent.RingGapDegrees));
        Assert.Equal((20, 20), (gap.Maximum, gap.Value));
    }

    [Fact]
    public void Hex_applies_only_when_it_is_a_whole_color()
    {
        _editor.Hex = "ff00a";
        Assert.True(_editor.HexInvalid);
        Assert.Equal("#00FF00", _main.Config.Current.Color);
        _editor.Hex = "ff00aa";
        Assert.False(_editor.HexInvalid);
        Assert.Equal("#FF00AA", Sent.Color);
        Assert.Equal("ff00aa", _editor.Hex); // yazarken metin değişmesin
        _editor.TidyHex();
        Assert.Equal("#FF00AA", _editor.Hex);
        _editor.Hex = "bozuk";
        _editor.TidyHex();
        Assert.Equal(("#FF00AA", false), (_editor.Hex, _editor.HexInvalid));
    }

    [Fact]
    public void Picking_a_swatch_updates_the_hex_box()
    {
        _editor.Hex = "yarım";
        _editor.Swatch = "#40E0D0";
        Assert.Equal(("#40E0D0", "#40E0D0", false), (Sent.Color, _editor.Hex, _editor.HexInvalid));
        _editor.Hex = "#123456";
        Assert.Null(_editor.Swatch);
        _editor.Swatch = null; // liste seçimi kalkınca renk değişmesin
        Assert.Equal("#123456", _main.Config.Current.Color);
    }

    [Fact]
    public void Rgb_sliders_mix_the_color_and_follow_it()
    {
        Assert.Equal(["R", "G", "B"], _editor.RgbSliders.Select(s => s.Label));
        Assert.Equal([0.0, 255, 0], _editor.RgbSliders.Select(s => s.Value));
        _editor.RgbSliders[0].Value = 18;
        _editor.RgbSliders[1].Value = 171;
        _editor.RgbSliders[2].Value = 205;
        Assert.Equal(("#12ABCD", "#12ABCD"), (Sent.Color, _editor.Hex));
        Assert.Equal("171", _editor.RgbSliders[1].Display);
        _editor.Swatch = "#FF8C00";
        Assert.Equal([255.0, 140, 0], _editor.RgbSliders.Select(s => s.Value));
    }

    [Fact]
    public void The_color_panel_can_edit_the_outline_instead()
    {
        _editor.ColorTarget = ColorTarget.Outline;
        Assert.Equal(("#000000", "#000000"), (_editor.Hex, _editor.Swatch));
        _editor.Swatch = "#FFFFFF";
        _editor.RgbSliders[2].Value = 0;
        Assert.Equal(("#00FF00", "#FFFF00"), (Sent.Color, Sent.OutlineColor));
        _editor.Hex = "ff0000";
        Assert.Equal("#FF0000", Sent.OutlineColor);
        _editor.ColorTarget = ColorTarget.Crosshair;
        Assert.Equal(("#00FF00", "#00FF00"), (_editor.Hex, _editor.Swatch));
    }

    [Fact]
    public void Coloring_a_hidden_outline_turns_it_on()
    {
        _editor.LookSliders[1].Value = 0;
        _editor.ColorTarget = ColorTarget.Outline;
        Assert.Equal(0, _main.Config.Current.Outline);
        _editor.Swatch = "#FF0000";
        Assert.Equal((1, "#FF0000"), (Sent.Outline, Sent.OutlineColor));
    }

    [Fact]
    public void Center_can_be_hollow()
    {
        var thickness = _editor.CenterSliders[1];
        Assert.Equal((true, "Thickness", false), (_editor.CenterFilled, thickness.Label, thickness.IsEnabled));
        _editor.CenterFilled = false;
        Assert.False(Sent.CenterFilled);
        Assert.True(thickness.IsEnabled);
        _editor.CenterFilled = true;
        Assert.False(thickness.IsEnabled);
    }

    [Fact]
    public void Saving_updating_and_resetting_follow_the_active_preset()
    {
        Assert.Equal(("Unsaved crosshair", "Not saved as a preset yet", false), (_editor.ActiveName, _editor.ActiveNote, _editor.CanUpdate));
        _editor.SaveAsNew();
        Assert.Equal(("Crosshair 1", "Saved", false), (_editor.ActiveName, _editor.ActiveNote, _editor.CanUpdate));
        _editor.TStyle = true;
        Assert.Equal(("Changed since last save", true), (_editor.ActiveNote, _editor.CanUpdate));
        Assert.False(_main.Config.Presets[0].Design.TStyle);
        _editor.UpdateActive();
        Assert.True(_main.Config.Presets[0].Design.TStyle);
        Assert.False(_editor.CanUpdate);
        _editor.Reset();
        Assert.Equal((CrosshairDesign.Default, -1, 1), (_main.Config.Current, _main.Config.ActivePreset, _main.Config.Presets.Count));
    }

    [Fact]
    public void New_presets_do_not_reuse_a_taken_name()
    {
        _main.Update(_main.Config with { Presets = [new("Crosshair 2", new())] });
        _editor.SaveAsNew();
        Assert.Equal("Crosshair 3", _editor.ActiveName);
    }

    [Fact]
    public void A_picked_image_survives_the_original_being_deleted()
    {
        var source = Path.Combine(_folder, "nişan.png");
        File.WriteAllBytes(source, Png(32, 16));
        _editor.UseImage(source);
        File.Delete(source);
        Assert.False(_editor.ImageRejected);
        Assert.True(File.Exists(Sent.ImagePath));
        Assert.True(_editor.HasImage);
        Assert.False(_editor.LineSliders[0].IsEnabled);
        Assert.True(_editor.LookSliders[0].IsEnabled); // opaklık görselde de geçerli
        Assert.False(_editor.LookSliders[1].IsEnabled);
        _editor.RemoveImage();
        Assert.Null(Sent.ImagePath);
        Assert.True(_editor.LineSliders[0].IsEnabled);
    }

    [Fact]
    public void Unusable_images_are_rejected_and_nothing_changes()
    {
        var file = Path.Combine(_folder, "x.png");
        foreach (var content in new[] { "png değil"u8.ToArray(), Png(1025, 10), [] })
        {
            File.WriteAllBytes(file, content);
            _editor.UseImage(file);
            Assert.True(_editor.ImageRejected);
            Assert.Null(_main.Config.Current.ImagePath);
        }
        _editor.UseImage(Path.Combine(_folder, "yok.png"));
        Assert.True(_editor.ImageRejected);
    }

    /// <summary>Boyut kontrolüne yetecek kadar PNG: imza ve IHDR.</summary>
    private static byte[] Png(int width, int height) =>
        [0x89, .. "PNG\r\n\x1A\n"u8, 0, 0, 0, 13, .. "IHDR"u8,
         (byte)(width >> 24), (byte)(width >> 16), (byte)(width >> 8), (byte)width,
         (byte)(height >> 24), (byte)(height >> 16), (byte)(height >> 8), (byte)height, 8, 6, 0, 0, 0];
}
