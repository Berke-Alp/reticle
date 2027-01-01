using System.Security.Cryptography;

namespace Reticle.Core;

/// <summary>Ayarları verilen klasörde reticle.json olarak tutar.</summary>
public sealed class ConfigStore(string folder)
{
    private readonly string _file = Path.Combine(folder, "reticle.json");

    public bool Exists => File.Exists(_file);

    /// <summary>Dosya okunamıyorsa (ör. başka program kilitlediyse) kısa süre bekler, olmazsa varsayılanları verir.</summary>
    public AppConfig LoadOrDefault(string? legacyFolder)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                return Load(legacyFolder);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(100);
            }
        }
        return Fresh();
    }

    /// <param name="legacyFolder">Kayıt yoksa 1.0.5 dosyalarının aranacağı klasör (<see cref="LegacyInstall"/>).</param>
    public AppConfig Load(string? legacyFolder)
    {
        if (!Exists)
            return (legacyFolder is null ? null : Import(legacyFolder)) ?? Fresh();
        if (AppConfig.FromUtf8(File.ReadAllBytes(_file)) is { } config)
            return config;
        File.Copy(_file, _file + ".bak", overwrite: true);
        return Fresh();
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(folder);
        // Yarıda kesilirse eski dosya sağlam kalsın diye önce yanına yazılır.
        var temp = _file + ".tmp";
        File.WriteAllBytes(temp, config.ToUtf8());
        File.Move(temp, _file, overwrite: true);
    }

    /// <summary>
    /// Görseli ayar klasörüne kopyalar; asıl dosya taşınsa da nişangâh bozulmaz. Adı içeriğinden
    /// türetilir: aynı görsel bir kez saklanır, farklı görsel eski bir preset'inkini ezmez.
    /// </summary>
    /// <returns>Kopyanın yolu; dosya kullanılabilir bir PNG değilse null.</returns>
    public string? KeepImage(string source)
    {
        const long maxBytes = 16 << 20;
        if (new FileInfo(source) is not { Exists: true, Length: <= maxBytes })
            return null;
        var content = File.ReadAllBytes(source);
        return PngInfo.IsUsable(content) ? KeepImage(content) : null;
    }

    /// <summary>Preset'leri görselleriyle birlikte tek dosyaya yazar.</summary>
    /// <exception cref="MissingImageException">Bir preset'in görseli okunamadı; dosya yazılmadı.</exception>
    public static void Export(IEnumerable<Preset> presets, string file) => File.WriteAllBytes(file, PresetFile.Write(presets));

    /// <summary>Paylaşılan dosyadaki preset'leri verir; görselleri ayar klasörüne kopyalar.</summary>
    /// <returns>Dosya bozuksa veya Reticle'ın değilse null.</returns>
    public IReadOnlyList<Preset>? ReadShared(string file)
    {
        using var stream = File.OpenRead(file);
        if (PresetFile.Read(stream) is not var (presets, images))
            return null;
        string[] copies = [.. images.Select(KeepImage)];
        return [.. presets.Select(p => p.Image is null ? p : p with { Image = p.Image with { Path = copies[PresetFile.ImageIndex(p.Image)] } })];
    }

    private string KeepImage(byte[] content)
    {
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, Convert.ToHexString(SHA256.HashData(content), 0, 8) + ".png");
        File.WriteAllBytes(copy, content);
        return copy;
    }

    private static AppConfig Fresh() => new() { Presets = LegacyImporter.StarterPresets };

    private AppConfig? Import(string legacyFolder)
    {
        var config = LegacyImporter.TryImport(legacyFolder);
        // Eskisinde tek görsel vardı; kullanan bütün tasarımlar aynı dosyayı gösterir.
        if (config is null || config.Presets.Select(p => p.Image).Append(config.Image)
                .FirstOrDefault(image => image is not null)?.Path is not { } source)
            return config;
        // Eski klasör silinse de görsel kaybolmasın.
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, "crosshair.png");
        File.Copy(source, copy, overwrite: true);
        return config with
        {
            Image = Moved(config.Image),
            Presets = [.. config.Presets.Select(p => p with { Image = Moved(p.Image) })],
        };

        CustomImage? Moved(CustomImage? image) => image is null ? null : image with { Path = copy };
    }
}
