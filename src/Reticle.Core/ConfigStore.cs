namespace Reticle.Core;

/// <summary>Ayarları verilen klasörde reticle.json olarak tutar.</summary>
public sealed class ConfigStore(string folder)
{
    private readonly string _file = Path.Combine(folder, "reticle.json");

    public bool Exists => File.Exists(_file);

    /// <summary>Dosya okunamıyorsa (ör. başka program kilitlediyse) kısa süre bekler, olmazsa varsayılanları verir.</summary>
    public AppConfig LoadOrDefault(string legacyFolder)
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

    /// <param name="legacyFolder">Kayıt yoksa 1.0.5 dosyalarının aranacağı klasör.</param>
    public AppConfig Load(string legacyFolder)
    {
        if (!Exists)
            return Import(legacyFolder) ?? Fresh();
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

    private static AppConfig Fresh() => new() { Presets = LegacyImporter.StarterPresets };

    private AppConfig? Import(string legacyFolder)
    {
        var config = LegacyImporter.TryImport(legacyFolder);
        if (config?.Current.ImagePath is not { } source)
            return config;
        // Eski klasör silinse de görsel kaybolmasın.
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, "crosshair.png");
        File.Copy(source, copy, overwrite: true);
        return config with { Current = config.Current with { ImagePath = copy } };
    }
}
