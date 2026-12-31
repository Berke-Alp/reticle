using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

/// <summary>Kendi PNG'sini kullananlar için. GDI+ yalnızca burada, yani gerekince yüklenir.</summary>
internal static unsafe class PngFile
{
    private const int MaxSide = 1024;

    /// <returns>Premultiplied pikseller; dosya okunamıyorsa veya çok büyükse null.</returns>
    public static (int Width, int Height, uint[] Pixels)? TryLoad(string path)
    {
        nint token, bitmap = 0;
        var input = new GdiplusStartupInput { Version = 1 };
        if (GdiplusStartup(&token, &input, 0) != 0)
            return null;
        try
        {
            int width, height;
            if (GdipCreateBitmapFromFile(path, &bitmap) != 0
                || GdipGetImageWidth(bitmap, &width) != 0 || GdipGetImageHeight(bitmap, &height) != 0
                || width is < 1 or > MaxSide || height is < 1 or > MaxSide)
                return null;

            const uint read = 1, intoOurBuffer = 4;
            const int premultipliedArgb = 0xE200B;
            var pixels = new uint[width * height];
            fixed (uint* buffer = pixels)
            {
                // GDI+ alan tipi x, y, genişlik, yükseklik; sıfırdan başladığı için RECT ile aynı.
                var area = new RECT { Right = width, Bottom = height };
                var data = new BitmapData { Width = width, Height = height, Stride = width * 4, PixelFormat = premultipliedArgb, Scan0 = buffer };
                if (GdipBitmapLockBits(bitmap, &area, read | intoOurBuffer, premultipliedArgb, &data) != 0)
                    return null;
                GdipBitmapUnlockBits(bitmap, &data);
            }
            return (width, height, pixels);
        }
        finally
        {
            if (bitmap != 0)
                GdipDisposeImage(bitmap);
            GdiplusShutdown(token);
        }
    }
}
