using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace Reticle.Core;

/// <summary>
/// Paylaşılan preset dosyası (.reticle). Sırasıyla: "RETICLE", sürüm (1 bayt), kalanının SHA-256 özetinin ilk
/// 8 baytı, preset'lerin JSON'u ve görseller. Son ikisinin önünde 4 baytlık uzunlukları yazar.
/// JSON'da görselin yolu değil dosyadaki sırası durur; başkasının klasör adları paylaşılmasın.
/// </summary>
public static class PresetFile
{
    public const string Extension = "reticle";
    private const int HashLength = 8, MaxNameLength = 64;

    private static ReadOnlySpan<byte> Header => "RETICLE\u0001"u8;

    /// <exception cref="MissingImageException">Bir preset'in görseli okunamadı.</exception>
    public static byte[] Write(IEnumerable<Preset> presets)
    {
        var paths = new List<string>();
        var images = new List<byte[]>();
        Preset[] numbered = [.. presets.Select(p => p.Image is null ? p : p with { Image = Numbered(p.Name, p.Image) })];

        var file = new MemoryStream();
        file.Write(Header);
        file.Write(stackalloc byte[HashLength]);
        WritePart(JsonSerializer.SerializeToUtf8Bytes(numbered, ConfigJson.Default.PresetArray));
        images.ForEach(WritePart);
        var result = file.ToArray();
        Hash(result).CopyTo(result.AsSpan(Header.Length));
        return result;

        CustomImage Numbered(string preset, CustomImage image)
        {
            var index = paths.IndexOf(image.Path);
            if (index < 0)
            {
                index = paths.Count;
                paths.Add(image.Path);
                try
                {
                    images.Add(File.ReadAllBytes(image.Path));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    throw new MissingImageException(preset, e);
                }
            }
            return image with { Path = index.ToString(CultureInfo.InvariantCulture) };
        }

        void WritePart(byte[] part)
        {
            Span<byte> length = stackalloc byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, part.Length);
            file.Write(length);
            file.Write(part);
        }
    }

    /// <returns>Görsel yolları <c>Images</c> içindeki sıradır. Dosya bozuk veya yabancıysa null.</returns>
    public static (Preset[] Presets, byte[][] Images)? Read(Stream stream)
    {
        // Yanlışlıkla seçilen dev bir dosya belleğe alınmasın diye önce yalnızca başına bakılır.
        Span<byte> header = stackalloc byte[Header.Length];
        if (stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) < header.Length || !header.SequenceEqual(Header))
            return null;
        var rest = new MemoryStream();
        rest.Write(header);
        stream.CopyTo(rest);
        var file = rest.ToArray();
        var body = Header.Length + HashLength;
        if (file.Length < body || !Hash(file).SequenceEqual(file.AsSpan(Header.Length, HashLength)))
            return null;

        var parts = new List<byte[]>();
        for (var at = body; at < file.Length;)
        {
            if (file.Length - at < 4)
                return null;
            var length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at));
            at += 4;
            if (length < 0 || length > file.Length - at)
                return null;
            parts.Add(file[at..(at + length)]);
            at += length;
        }
        if (parts is not [var json, .. var images] || !images.All(i => PngInfo.IsUsable(i)) || ReadPresets(json) is not { Length: > 0 } presets)
            return null;
        return presets.All(p => p.Image is null || ImageIndex(p.Image) < images.Count) ? (presets, [.. images]) : null;
    }

    /// <returns>Yol bir sıra numarası değilse hiçbir diziye sığmayan bir sayı.</returns>
    public static int ImageIndex(CustomImage image) =>
        int.TryParse(image.Path, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? index : int.MaxValue;

    /// <returns>İçlerinden biri bile geçersizse null.</returns>
    private static Preset[]? ReadPresets(byte[] json)
    {
        try
        {
            var presets = JsonSerializer.Deserialize(json, ConfigJson.Default.PresetArray);
            return presets is not null && presets.All(Preset.IsUsable)
                ? [.. presets.Select(p => p.Repaired()).Select(p => p with { Name = p.Name.Length > MaxNameLength ? p.Name[..MaxNameLength] : p.Name })]
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static byte[] Hash(byte[] file) => SHA256.HashData(file.AsSpan(Header.Length + HashLength))[..HashLength];
}

/// <summary>Paylaşılmak istenen preset'in görseli diskte yok veya okunamıyor.</summary>
public sealed class MissingImageException(string preset, Exception inner) : Exception($"{preset}: görsel okunamadı", inner)
{
    public string Preset { get; } = preset;
}
