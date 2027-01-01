using System.Runtime.InteropServices;
using Reticle.Core;
using static Reticle.Overlay.Native;

namespace Reticle.Overlay;

/// <summary>Seçili monitörde duran, tıklamayı geçiren, hep üstteki nişangâh. Yalnızca nişangâh kadar yer kaplar.</summary>
internal sealed unsafe class CrosshairWindow
{
    private const string ClassName = "ReticleCrosshair";
    // Layered, transparent (tıklama geçer), topmost, tool window (Alt+Tab'da yok), no activate.
    private const uint ExStyle = 0x080800A8, Popup = 0x80000000;

    private readonly nint _window;
    private DrawnImage? _drawn;

    static CrosshairWindow()
    {
        fixed (char* name = ClassName)
        {
            var windowClass = new WNDCLASSW { WndProc = &WndProc, Instance = GetModuleHandleW(null), ClassName = name };
            RegisterClassW(&windowClass);
        }
    }

    public CrosshairWindow()
    {
        _window = CreateWindowExW(ExStyle, ClassName, AppInfo.Name, Popup, 0, 0, 1, 1, 0, 0, GetModuleHandleW(null), 0);
        if (_window == 0)
            throw new InvalidOperationException($"Nişangâh penceresi açılamadı ({Marshal.GetLastSystemError()}).");
    }

    private delegate void Painter(uint* pixels);

    /// <summary>Penceredeki görsel, dosyasının boyutu ve çizildiği ekran.</summary>
    private readonly record struct DrawnImage(CustomImage Image, int FileWidth, int FileHeight, ScreenInfo Screen);

    public void SetVisible(bool visible)
    {
        const int hide = 0, showWithoutActivating = 4;
        ShowWindow(_window, visible ? showWithoutActivating : hide);
    }

    /// <summary>Kendini sonradan üste alan oyun pencereleri nişangâhı örtmesin diye tekrarlanır.</summary>
    public void BringToTop()
    {
        const nint topmost = -1;
        const uint noSizeNoMoveNoActivate = 0x13;
        SetWindowPos(_window, topmost, 0, 0, 0, 0, noSizeNoMoveNoActivate);
    }

    /// <summary>Sonraki çizimde görsel kaydırılmaz, baştan çizilir.</summary>
    public void Forget() => _drawn = null;

    public void Draw(AppConfig config, ScreenInfo screen)
    {
        if (config.ShownImage is { } image && (TryMove(image, screen) || TryDrawImage(image, screen)))
            return;
        _drawn = null;
        var design = CrosshairRenderer.Render(config.Current);
        var size = design.Size;
        var place = new Placement((screen.Width - size) / 2, (screen.Height - size) / 2, size, size);
        Present(screen, place, 255, pixels => design.Pixels.CopyTo(new Span<uint>(pixels, size * size)));
    }

    /// <summary>Yalnızca yeri değiştiyse dosyayı yeniden okumadan pencereyi kaydırır; fareyle sürüklerken böyle olur.</summary>
    private bool TryMove(CustomImage image, ScreenInfo screen)
    {
        if (_drawn is not { } drawn || screen != drawn.Screen || image != drawn.Image with { X = image.X, Y = image.Y })
            return false;
        var (place, visible) = Place(image, drawn.FileWidth, drawn.FileHeight, screen);
        var (before, visibleBefore) = Place(drawn.Image, drawn.FileWidth, drawn.FileHeight, screen);
        if (place != visible || before != visibleBefore)
            return false; // Kenardan taşan parça pencerede yok, yeniden çizilmeli.
        const uint noSizeNoOrderNoActivate = 0x15;
        SetWindowPos(_window, 0, screen.Left + place.Left, screen.Top + place.Top, 0, 0, noSizeNoOrderNoActivate);
        _drawn = drawn with { Image = image };
        return true;
    }

    /// <returns>Dosya açılamadıysa false; o zaman çizim gösterilir.</returns>
    private bool TryDrawImage(CustomImage image, ScreenInfo screen)
    {
        using var file = PngFile.TryOpen(image.Path);
        if (file is null)
            return false;
        var (place, visible) = Place(image, file.Width, file.Height, screen);
        Present(screen, visible, (byte)(image.Opacity * 255 / 100), pixels => file.Draw(pixels, place, visible));
        _drawn = new DrawnImage(image, file.Width, file.Height, screen);
        return true;
    }

    /// <summary>Ekrandan taşan parça çizilmez: hem yandaki monitöre geçmesin hem de RAM harcamasın.</summary>
    private static (Placement Place, Placement Visible) Place(CustomImage image, int width, int height, ScreenInfo screen)
    {
        var place = image.Place(width, height, screen.Width, screen.Height);
        return (place, place.Within(screen.Width, screen.Height));
    }

    /// <param name="place">Pencerenin monitördeki yeri.</param>
    /// <param name="paint">Sıfırlanmış, <paramref name="place"/> boyutunda premultiplied pikselleri doldurur.</param>
    private void Present(ScreenInfo monitor, Placement place, byte alpha, Painter paint)
    {
        const uint useAlpha = 2;
        var info = new BITMAPINFO { Size = 40, Width = place.Width, Height = -place.Height, Planes = 1, BitCount = 32 };
        uint* bits;
        var screen = GetDC(0);
        var source = CreateCompatibleDC(screen);
        var bitmap = CreateDIBSection(screen, &info, 0, &bits, 0, 0);
        if (bitmap != 0)
        {
            paint(bits);
            var previous = SelectObject(source, bitmap);
            var position = new POINT { X = monitor.Left + place.Left, Y = monitor.Top + place.Top };
            var size = new POINT { X = place.Width, Y = place.Height };
            var origin = default(POINT);
            var blend = new BLENDFUNCTION { SourceAlpha = alpha, Format = 1 };
            UpdateLayeredWindow(_window, screen, &position, &size, source, &origin, 0, &blend, useAlpha);
            SelectObject(source, previous);
            DeleteObject(bitmap);
        }
        DeleteDC(source);
        ReleaseDC(0, screen);
    }

    [UnmanagedCallersOnly]
    private static nint WndProc(nint window, uint message, nint wParam, nint lParam) => DefWindowProcW(window, message, wParam, lParam);
}
