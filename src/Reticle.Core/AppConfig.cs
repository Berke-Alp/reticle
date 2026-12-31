using System.Text.Json;
using System.Text.Json.Serialization;
using Reticle.Core.Localization;

namespace Reticle.Core;

public sealed record Preset(string Name, CrosshairDesign Design);

/// <summary>RegisterHotKey değerleri: Alt=1, Ctrl=2, Shift=4, Win=8 ve sanal tuş kodu.</summary>
public sealed record Hotkey(uint Modifiers, uint Key)
{
    public static Hotkey Default { get; } = new(3, 0x58); // Ctrl+Alt+X
}

/// <param name="ActivePreset">Etkin preset'in sırası, yoksa -1. Kurucuda olma nedeni <see cref="CrosshairDesign"/> ile aynı.</param>
public sealed record AppConfig(int ActivePreset = -1)
{
    public CrosshairDesign Current { get; init; } = CrosshairDesign.Default;
    public IReadOnlyList<Preset> Presets { get; init; } = [];

    /// <summary>Null ise Windows'un dili kullanılır.</summary>
    public string? Language { get; init; }
    public Hotkey Hotkey { get; init; } = Hotkey.Default;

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
        // JSON, null olamaz denen alanlara da null yazabilir.
        Preset[] presets = [.. (Presets ?? [])
            .Where(p => p is { Design: not null } && !string.IsNullOrWhiteSpace(p.Name))
            .Select(p => p with { Design = p.Design.Clamped() })];
        return this with
        {
            Current = (Current ?? CrosshairDesign.Default).Clamped(),
            Presets = presets,
            ActivePreset = ActivePreset >= 0 && ActivePreset < presets.Length ? ActivePreset : -1,
            Language = Language is not null && Strings.Languages.Contains(Language) ? Language : null,
            Hotkey = Hotkey is { Key: > 0 } ? Hotkey : Hotkey.Default,
        };
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppConfig))]
public sealed partial class ConfigJson : JsonSerializerContext;
