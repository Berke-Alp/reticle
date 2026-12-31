using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Reticle.Core;

namespace Reticle.Settings.Controls;

/// <summary>
/// Nişangâhı overlay'in çizdiği piksellerle, tam sayı kat büyüterek gösterir. Kare bir alan ister.
/// </summary>
public sealed class CrosshairPreview : Control
{
    public static readonly StyledProperty<CrosshairDesign?> DesignProperty =
        AvaloniaProperty.Register<CrosshairPreview, CrosshairDesign?>(nameof(Design));

    public static readonly DirectProperty<CrosshairPreview, string> SizeTextProperty =
        AvaloniaProperty.RegisterDirect<CrosshairPreview, string>(nameof(SizeText), p => p.SizeText);

    private Bitmap? _bitmap;
    private Bitmap? _image;
    private string? _imagePath;

    static CrosshairPreview() => AffectsRender<CrosshairPreview>(DesignProperty);

    public CrosshairDesign? Design
    {
        get => GetValue(DesignProperty);
        set => SetValue(DesignProperty, value);
    }

    /// <summary>Ekrandaki gerçek boyut, "44 × 44 px" gibi.</summary>
    public string SizeText { get; private set => SetAndRaise(SizeTextProperty, ref field, value); } = "";

    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Min(availableSize.Width, availableSize.Height);
        return double.IsInfinity(side) ? default : new Size(side, side);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DesignProperty)
            Update();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_bitmap is null && _image is null)
            Update();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _bitmap?.Dispose();
        _image?.Dispose();
        _bitmap = _image = null;
        _imagePath = null;
    }

    private void Update()
    {
        if (Design is not { } design)
            return;
        if (LoadImage(design.ImagePath) is { } image)
        {
            SizeText = $"{image.PixelSize.Width} × {image.PixelSize.Height} px";
            return;
        }
        var drawn = CrosshairRenderer.Render(design);
        _bitmap?.Dispose();
        var handle = GCHandle.Alloc(drawn.Pixels, GCHandleType.Pinned);
        try
        {
            _bitmap = new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Premul, handle.AddrOfPinnedObject(),
                new PixelSize(drawn.Size, drawn.Size), new Vector(96, 96), drawn.Size * 4);
        }
        finally
        {
            handle.Free();
        }
        var visible = drawn.Size - 2 * CrosshairRenderer.Padding;
        SizeText = $"{visible} × {visible} px";
    }

    /// <summary>Overlay gibi: görsel açılamıyorsa çizim gösterilir.</summary>
    private Bitmap? LoadImage(string? path)
    {
        if (path == _imagePath)
            return _image;
        _image?.Dispose();
        _image = null;
        _imagePath = path;
        if (path is null)
            return null;
        try
        {
            _image = new Bitmap(path);
        }
        catch (Exception)
        {
            // Skia bozuk dosyada farklı türde hatalar atıyor; hepsi "açılamadı" demek.
        }
        return _image;
    }

    public override void Render(DrawingContext context)
    {
        if ((_image ?? _bitmap) is not { } source || Design is not { } design)
            return;
        var scaling = this.GetPresentationSource()?.RenderScaling ?? 1;
        double width = source.PixelSize.Width, height = source.PixelSize.Height;
        var room = Math.Floor(Math.Min(Bounds.Width, Bounds.Height) * scaling);

        // Küçük nişangâhlar da kenara yapışmasın diye en az 36 piksellik bir alan gösterilir.
        var zoom = room / Math.Max(Math.Max(width, height) + 4, 36);
        var wholePixels = zoom >= 1;
        if (wholePixels)
            zoom = Math.Floor(zoom);

        Size size = new(width * zoom / scaling, height * zoom / scaling);
        Point corner = new(
            Math.Floor((room - width * zoom) / 2) / scaling,
            Math.Floor((room - height * zoom) / 2) / scaling);
        using (context.PushRenderOptions(new RenderOptions
        {
            BitmapInterpolationMode = wholePixels ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality,
        }))
        using (context.PushOpacity(_image is null ? 1 : design.Opacity / 100.0))
            context.DrawImage(source, new Rect(source.Size), new Rect(corner, size));
    }
}
