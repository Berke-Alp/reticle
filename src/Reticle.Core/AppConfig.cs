using System.Text.Json;
using System.Text.Json.Serialization;
using Reticle.Core.Localization;

namespace Reticle.Core;

/// <param name="Image">Doluysa preset bir görseldir, <paramref name="Design"/> kullanılmaz.</param>
public sealed record Preset(string Name, CrosshairDesign Design,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CustomImage? Image = null)
{
    /// <summary>JSON, null olamaz denen alanlara da null yazabilir.</summary>
    internal static bool IsUsable(Preset? preset) => preset is { Design: not null } && !string.IsNullOrWhiteSpace(preset.Name);

    internal Preset Repaired() => Design.ImagePath is { } path
        ? new Preset(Name, CrosshairDesign.Default, FromFirstRelease(path, Design))
        : Image?.Clamped() is { } image ? new Preset(Name, CrosshairDesign.Default, image)
        : new Preset(Name, Design.Clamped());

    internal static CustomImage? FromFirstRelease(string path, CrosshairDesign design) =>
        new CustomImage(path, Path.GetFileName(path), Opacity: design.Opacity).Clamped();
}

/// <summary>RegisterHotKey değerleri: Alt=1, Ctrl=2, Shift=4, Win=8 ve sanal tuş kodu.</summary>
public sealed record Hotkey(uint Modifiers, uint Key)
{
    public static Hotkey Default { get; } = new(3, 0x58); // Ctrl+Alt+X
}

/// <param name="ActivePreset">Son uygulanan veya kaydedilen preset'in sırası, yoksa -1. Kurucuda olma nedeni <see cref="CrosshairDesign"/> ile aynı.</param>
/// <param name="UseImage">Ekranda çizim değil <see cref="Image"/> gösterilir.</param>
public sealed record AppConfig(int ActivePreset = -1, bool UseImage = false)
{
    public CrosshairDesign Current { get; init; } = CrosshairDesign.Default;

    /// <summary>Kapatılsa da unutulmaz, yeniden açılabilir.</summary>
    public CustomImage? Image { get; init; }

    /// <summary>Ekrandaki görsel; çizim gösteriliyorsa null.</summary>
    [JsonIgnore]
    public CustomImage? ShownImage => UseImage ? Image : null;

    public IReadOnlyList<Preset> Presets { get; init; } = [];

    /// <summary>Nişangâhın görüneceği ekranın <see cref="ScreenInfo.Id"/> değeri; null ise ana ekran.</summary>
    public string? Screen { get; init; }

    /// <summary>Null ise Windows'un dili kullanılır.</summary>
    public string? Language { get; init; }
    public Hotkey Hotkey { get; init; } = Hotkey.Default;

    /// <summary>Preset'i ekrana getirir; çizim preset'i görseli, görsel preset'i çizimi değiştirmez.</summary>
    public AppConfig Apply(int index) => Presets[index] is { Image: { } image }
        ? this with { Image = image, UseImage = true, ActivePreset = index }
        : this with { Current = Presets[index].Design, UseImage = false, ActivePreset = index };

    /// <summary>Etkin preset çizimse ama görsel gösteriliyorsa (veya tersi) ekrandaki o değildir.</summary>
    public bool IsOnScreen(int preset) =>
        preset == ActivePreset && Presets[preset].Image is null == ShownImage is null;

    public byte[] ToUtf8() => JsonSerializer.SerializeToUtf8Bytes(this, ConfigJson.Default.AppConfig);

    /// <returns>Geçersiz JSON için null; geçerli ama sınır dışı değerler düzeltilir.</returns>
    public static AppConfig? FromUtf8(ReadOnlySpan<byte> json)
    {
        // Not Defteri gibi editörler dosyanın başına BOM ekleyebilir.
        if (json.StartsWith("\uFEFF"u8))
            json = json[3..];
        try
        {
            return JsonSerializer.Deserialize(json, ConfigJson.Default.AppConfig)?.Repaired();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Elle düzenlenmiş veya eski dosyalardan gelebilecek geçersiz değerleri düzeltir.</summary>
    private AppConfig Repaired()
    {
        Preset[] presets = [.. (Presets ?? [])
            .Where(Preset.IsUsable)
            .Select(p => p.Repaired())];
        var current = Current ?? CrosshairDesign.Default;
        var image = current.ImagePath is { } path ? Preset.FromFirstRelease(path, current) : Image?.Clamped();
        return this with
        {
            Current = current.Clamped() with { ImagePath = null },
            Image = image,
            UseImage = image is not null && (UseImage || current.ImagePath is not null),
            Presets = presets,
            ActivePreset = ActivePreset >= 0 && ActivePreset < presets.Length ? ActivePreset : -1,
            Language = Language is not null && Strings.Languages.Contains(Language) ? Language : null,
            Hotkey = Hotkey is { Key: > 0 } ? Hotkey : Hotkey.Default,
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppConfig))]
[JsonSerializable(typeof(Preset[]))]
public sealed partial class ConfigJson : JsonSerializerContext;
