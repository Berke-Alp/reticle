namespace Reticle.Core;

/// <summary>Kare görüntü; pikseller premultiplied 0xAARRGGBB (bellekte BGRA).</summary>
public sealed record CrosshairBitmap(int Size, uint[] Pixels);
