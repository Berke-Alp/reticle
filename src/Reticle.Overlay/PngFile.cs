using Reticle.Core;
using static Reticle.Core.PngInfo;
using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

/// <summary>Özel nişangâhın görseli. GDI+ yalnızca burada, yani gerekince yüklenir.</summary>
internal sealed unsafe class PngFile : IDisposable
{
    private const int PremultipliedArgb = 0xE200B;

    private nint _token;
    private nint _bitmap;

    private PngFile() { }

    public int Width { get; private set; }
    public int Height { get; private set; }

    /// <returns>Dosya okunamıyorsa veya çok büyükse null.</returns>
    public static PngFile? TryOpen(string path)
    {
        var file = new PngFile();
        if (file.Load(path))
            return file;
        file.Dispose();
        return null;
    }

    /// <summary>Görseli <paramref name="place"/> dikdörtgenine ölçekleyip <paramref name="visible"/> parçasını çizer.</summary>
    /// <param name="pixels">Sıfırlanmış, <paramref name="visible"/> boyutunda; sonuç premultiplied olur.</param>
    public void Draw(uint* pixels, Placement place, Placement visible)
    {
        const int nearest = 5, smooth = 7, halfPixel = 4, mirrorEdges = 3, pixelUnit = 2;
        nint target = 0, graphics = 0, edges = 0;
        if (GdipCreateBitmapFromScan0(visible.Width, visible.Height, visible.Width * 4, PremultipliedArgb, pixels, &target) == 0
            && GdipGetImageGraphicsContext(target, &graphics) == 0
            && GdipCreateImageAttributes(&edges) == 0)
        {
            // Kendi boyutunda pikseller aynen kalsın.
            GdipSetInterpolationMode(graphics, (place.Width, place.Height) == (Width, Height) ? nearest : smooth);
            GdipSetPixelOffsetMode(graphics, halfPixel);
            // Yoksa kenarlar dışarıdaki boşlukla karışıp soluklaşır.
            GdipSetImageAttributesWrapMode(edges, mirrorEdges, 0, 0);
            GdipDrawImageRectRectI(graphics, _bitmap, place.Left - visible.Left, place.Top - visible.Top, place.Width, place.Height,
                0, 0, Width, Height, pixelUnit, edges, 0, 0);
        }
        if (edges != 0)
            GdipDisposeImageAttributes(edges);
        if (graphics != 0)
            GdipDeleteGraphics(graphics);
        if (target != 0)
            GdipDisposeImage(target);
    }

    public void Dispose()
    {
        if (_bitmap != 0)
            GdipDisposeImage(_bitmap);
        if (_token != 0)
            GdiplusShutdown(_token);
        _bitmap = _token = 0;
    }

    private bool Load(string path)
    {
        nint token, bitmap;
        int width, height;
        var input = new GdiplusStartupInput { Version = 1 };
        if (GdiplusStartup(&token, &input, 0) != 0)
            return false;
        _token = token;
        if (GdipCreateBitmapFromFile(path, &bitmap) != 0)
            return false;
        _bitmap = bitmap;
        if (GdipGetImageWidth(bitmap, &width) != 0 || GdipGetImageHeight(bitmap, &height) != 0)
            return false;
        (Width, Height) = (width, height);
        return width is > 0 and <= MaxSide && height is > 0 and <= MaxSide;
    }
}
