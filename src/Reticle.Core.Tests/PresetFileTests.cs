using System.Security.Cryptography;
using System.Text;
using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class PresetFileTests : IDisposable
{
    private readonly TempFolder _mine = new(), _friend = new();

    public void Dispose()
    {
        _mine.Dispose();
        _friend.Dispose();
    }

    private ConfigStore Mine => new(Path.Combine(_mine.Path, "veri"));
    private ConfigStore Friend => new(Path.Combine(_friend.Path, "veri"));
    private string SharedFile => Path.Combine(_mine.Path, "paylas.reticle");

    /// <summary>Kendi klasörümdeki kopyasıyla bir görsel.</summary>
    private CustomImage Keep(string name, byte extra = 0)
    {
        var source = Path.Combine(_mine.Path, name);
        File.WriteAllBytes(source, [.. Png, extra]);
        return new CustomImage(Mine.KeepImage(source)!, name, X: 12, Y: -7, Size: 150, Opacity: 60);
    }

    [Fact]
    public void A_friend_gets_the_same_crosshairs_with_their_images()
    {
        var image = Keep("gülen yüz.png");
        Preset[] presets =
        [
            new("Çatı", new() { CenterShape = CenterShape.Roof, CenterSize = 20, Color = "#FF69B4" }),
            new("Görsel", CrosshairDesign.Default, image),
            new("Aynı görsel", CrosshairDesign.Default, image with { X = 0 }),
            new("Başka görsel", CrosshairDesign.Default, Keep("b.png", 1)),
        ];
        ConfigStore.Export(presets, SharedFile);
        Directory.Delete(Path.Combine(_mine.Path, "veri"), recursive: true); // her şey dosyanın içinde olmalı

        var got = Friend.ReadShared(SharedFile)!;
        Assert.Equal(presets[0], got[0]);
        Assert.Equal(["Çatı", "Görsel", "Aynı görsel", "Başka görsel"], got.Select(p => p.Name));
        Assert.Equal(image with { Path = got[1].Image!.Path }, got[1].Image);
        Assert.StartsWith(_friend.Path, got[1].Image!.Path);
        Assert.Equal([.. Png, 0], File.ReadAllBytes(got[1].Image!.Path));
        Assert.Equal(got[1].Image!.Path, got[2].Image!.Path);
        Assert.Equal([.. Png, 1], File.ReadAllBytes(got[3].Image!.Path));
    }

    [Fact]
    public void Nothing_personal_is_in_the_file_and_an_image_is_stored_once()
    {
        var image = Keep("a.png");
        ConfigStore.Export([new("A", new(), image), new("B", new(), image)], SharedFile);
        var text = Encoding.Latin1.GetString(File.ReadAllBytes(SharedFile));
        Assert.DoesNotContain(Path.GetFileName(image.Path), text);
        Assert.DoesNotContain("veri", text);
        Assert.Equal(2, text.Split("IHDR").Length);
    }

    [Fact]
    public void A_damaged_file_is_refused_and_leaves_nothing_behind()
    {
        ConfigStore.Export([new("A", new()), new("B", new(), Keep("a.png"))], SharedFile);
        var good = File.ReadAllBytes(SharedFile);
        for (var i = 0; i < good.Length; i++)
        {
            byte[] bad = [.. good];
            bad[i] ^= 0x20;
            Refused(bad);
        }
        for (var length = 0; length < good.Length; length += 5)
            Refused(good[..length]);
        Refused([.. good, 0]);
        Refused("bu bir reticle dosyası değil"u8.ToArray());
        File.WriteAllBytes(SharedFile, good[..^1]);
        Assert.Null(Friend.ReadShared(SharedFile));
        Assert.False(Directory.Exists(Path.Combine(_friend.Path, "veri")));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""[{"Name":"A","Design":null}]""")]
    [InlineData("""[{"Name":"A","Design":{},"Image":{"Path":"0"}}]""")]
    [InlineData("""[{"Name":"A","Design":{},"Image":{"Path":"C:\\Windows\\win.ini"}}]""")]
    [InlineData("""[{"Name":"A","Design":{"ImagePath":"C:\\a.png"}}]""")]
    public void A_handmade_file_cannot_point_outside_itself(string json) => Refused(Sealed(json));

    [Fact]
    public void Values_out_of_range_are_corrected()
    {
        File.WriteAllBytes(SharedFile, Sealed("""[{"Name":"A","Design":{"LineLength":9999}},{"Name":"B","Design":{},"Image":{"Path":"0","Size":9999}}]""", Png));
        var got = Friend.ReadShared(SharedFile)!;
        Assert.True(got[0].Design.LineLength < 100);
        Assert.Equal(400, got[1].Image!.Size);
    }

    [Fact]
    public void An_image_that_is_not_a_png_is_refused() =>
        Refused(Sealed("""[{"Name":"B","Design":{},"Image":{"Path":"0"}}]""", "exe"u8.ToArray()));

    [Fact]
    public void A_missing_image_is_reported_by_preset_name()
    {
        var lost = new Preset("Kayıp", new(), new CustomImage(Path.Combine(_mine.Path, "yok.png")));
        var error = Assert.Throws<MissingImageException>(() => ConfigStore.Export([new("A", new()), lost], SharedFile));
        Assert.Equal("Kayıp", error.Preset);
        Assert.False(File.Exists(SharedFile));
    }

    private static void Refused(byte[] file) => Assert.Null(PresetFile.Read(new MemoryStream(file)));

    /// <summary>Özeti doğru ama içeriği istediğimiz gibi olan bir dosya.</summary>
    private static byte[] Sealed(string json, params byte[][] images)
    {
        var text = Encoding.UTF8.GetBytes(json);
        byte[] body = [.. BitConverter.GetBytes(text.Length), .. text, .. images.SelectMany(i => (byte[])[.. BitConverter.GetBytes(i.Length), .. i])];
        return [.. "RETICLE"u8, 1, .. SHA256.HashData(body)[..8], .. body];
    }

    private static readonly byte[] Png =
        [0x89, .. "PNG\r\n\x1A\n"u8, 0, 0, 0, 13, .. "IHDR"u8, 0, 0, 0, 32, 0, 0, 0, 16, 8, 6, 0, 0, 0];
}
