using System.Buffers.Binary;

namespace Reticle.Core;

public static class PngInfo
{
    /// <summary>Overlay daha büyük görselleri göstermez.</summary>
    public const int MaxSide = 1024;

    /// <summary>İçeriği çözmeden, yalnızca başlığa bakar.</summary>
    public static bool IsUsable(ReadOnlySpan<byte> file)
    {
        ReadOnlySpan<byte> signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];
        if (file.Length < 24 || !file.StartsWith(signature))
            return false;
        // İlk bölüm hep IHDR'dir: 4 bayt uzunluk, 4 bayt ad, genişlik, yükseklik.
        var width = BinaryPrimitives.ReadUInt32BigEndian(file[16..]);
        var height = BinaryPrimitives.ReadUInt32BigEndian(file[20..]);
        return width is > 0 and <= MaxSide && height is > 0 and <= MaxSide;
    }
}
