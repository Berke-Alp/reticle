using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Reticle.Core;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Controls;

/// <summary>
/// Bütün monitörün küçültülmüş hali; görsel fareyle sürüklenir, seçiliyken ok tuşlarıyla kaydırılır.
/// </summary>
public sealed class ImageStage : Control
{
    public static readonly StyledProperty<CustomImage?> ImageProperty =
        AvaloniaProperty.Register<ImageStage, CustomImage?>(nameof(Image));

    public static readonly StyledProperty<PixelSize> ScreenProperty =
        AvaloniaProperty.Register<ImageStage, PixelSize>(nameof(Screen), new PixelSize(1920, 1080));

    public static readonly StyledProperty<double> ImageOpacityProperty =
        AvaloniaProperty.Register<ImageStage, double>(nameof(ImageOpacity), 1);

    public static readonly DirectProperty<ImageStage, string> SizeTextProperty =
        AvaloniaProperty.RegisterDirect<ImageStage, string>(nameof(SizeText), s => s.SizeText);

    private static readonly Cursor s_move = new(StandardCursorType.SizeAll);
    private static readonly IImmutableBrush s_accent = new ImmutableSolidColorBrush(Color.Parse("#4DFF88"));
    private static readonly IPen s_selected = new ImmutablePen(s_accent, 2);
    private static readonly IPen s_idle = new ImmutablePen(s_accent, 1, new ImmutableDashStyle([4, 3], 0));

    private readonly ImageFile _file = new();
    private (Point Pointer, int X, int Y)? _drag;

    static ImageStage()
    {
        FocusableProperty.OverrideDefaultValue<ImageStage>(true);
        ClipToBoundsProperty.OverrideDefaultValue<ImageStage>(true);
        AffectsMeasure<ImageStage>(ScreenProperty);
        AffectsRender<ImageStage>(ImageProperty, ScreenProperty, ImageOpacityProperty, IsFocusedProperty);
    }

    public CustomImage? Image
    {
        get => GetValue(ImageProperty);
        set => SetValue(ImageProperty, value);
    }

    /// <summary>Monitörün piksel boyutu.</summary>
    public PixelSize Screen
    {
        get => GetValue(ScreenProperty);
        set => SetValue(ScreenProperty, value);
    }

    /// <summary>Görsel ekranda değilken soluk gösterilir.</summary>
    public double ImageOpacity
    {
        get => GetValue(ImageOpacityProperty);
        set => SetValue(ImageOpacityProperty, value);
    }

    /// <summary>Dosyanın kendi boyutu, "32 × 32 px" gibi; görsel yoksa boş.</summary>
    public string SizeText { get; private set => SetAndRaise(SizeTextProperty, ref field, value); } = "";

    private ImageViewModel? ViewModel => DataContext as ImageViewModel;

    /// <summary>Bir ekran pikselinin buradaki boyu.</summary>
    private double Scale => Bounds.Width / Screen.Width;

    private Rect ImageArea
    {
        get
        {
            if (Image is not { } image)
                return default;
            var pixels = _file.Bitmap?.PixelSize ?? new PixelSize(1, 1);
            var size = new Size(pixels.Width, pixels.Height) * (Scale * image.Size / 100);
            var center = new Point(
                Bounds.Width / 2 + Math.Clamp(image.X, -Screen.Width / 2, Screen.Width / 2) * Scale,
                Bounds.Height / 2 + Math.Clamp(image.Y, -Screen.Height / 2, Screen.Height / 2) * Scale);
            return new Rect(center - new Point(size.Width / 2, size.Height / 2), size);
        }
    }

    /// <summary>Küçücük görsel de tutulabilsin diye çerçevenin bir alt sınırı var.</summary>
    private Rect Frame
    {
        get
        {
            const double room = 12, smallest = 34;
            var area = ImageArea;
            return area.Inflate(new Thickness(
                Math.Max(room, smallest - area.Width) / 2, Math.Max(room, smallest - area.Height) / 2));
        }
    }

    protected override Size MeasureOverride(Size available)
    {
        var ratio = (double)Screen.Width / Screen.Height;
        var width = Math.Min(available.Width, available.Height * ratio);
        return double.IsInfinity(width) ? default : new Size(width, width / ratio);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ImageProperty)
            SizeText = _file.Load(Image?.Path) is { PixelSize: var size } ? $"{size.Width} × {size.Height} px" : "";
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);
        if (Image is null || ViewModel is not { } page || !point.Properties.IsLeftButtonPressed || !Frame.Contains(point.Position))
            return;
        _drag = (point.Position, page.X, page.Y);
        e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var position = e.GetPosition(this);
        if (_drag is { } drag)
        {
            var moved = (position - drag.Pointer) / Scale;
            ViewModel?.MoveTo(drag.X + (int)Math.Round(moved.X), drag.Y + (int)Math.Round(moved.Y));
        }
        else
        {
            Cursor = Image is not null && Frame.Contains(position) ? s_move : null;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _drag = null;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _drag = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Image is null || e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift))
            return;
        var step = e.KeyModifiers == KeyModifiers.Shift ? 10 : 1;
        (int X, int Y) move = e.Key switch
        {
            Key.Left => (-step, 0),
            Key.Right => (step, 0),
            Key.Up => (0, -step),
            Key.Down => (0, step),
            _ => default,
        };
        if (move == default)
            return;
        ViewModel?.Nudge(move.X, move.Y);
        e.Handled = true;
    }

    public override void Render(DrawingContext context)
    {
        // Boş yerlere de tıklanabilsin.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Image is not { } image)
            return;
        if (_file.Bitmap is { } bitmap)
        {
            using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            using (context.PushOpacity(ImageOpacity * image.Opacity / 100))
                context.DrawImage(bitmap, new Rect(bitmap.Size), ImageArea);
        }
        context.DrawRectangle(null, IsFocused ? s_selected : s_idle, Frame, 6, 6);
    }
}
