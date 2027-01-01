using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Views;

public partial class ImageView : UserControl
{
    private Screens? _screens;

    public ImageView()
    {
        InitializeComponent();
        BrowseButton.Click += Browse;
        foreach (var box in (TextBox[])[XBox, YBox])
        {
            box.GotFocus += (_, _) => Dispatcher.UIThread.Post(box.SelectAll, DispatcherPriority.Input);
            box.LostFocus += (_, _) => ViewModel?.TidyPosition();
        }
    }

    private ImageViewModel? ViewModel => DataContext as ImageViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _screens = TopLevel.GetTopLevel(this)?.Screens;
        if (_screens is not null)
            _screens.Changed += ReadScreen;
        ReadScreen(null, EventArgs.Empty);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_screens is not null)
            _screens.Changed -= ReadScreen;
    }

    private void ReadScreen(object? sender, EventArgs e)
    {
        if (ViewModel is { } page && _screens?.Primary is { Bounds: { Width: > 0, Height: > 0 } bounds })
            page.Screen = bounds.Size;
    }

    private async void Browse(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } window)
            return;
        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            FileTypeFilter = [new FilePickerFileType("PNG") { Patterns = ["*.png"] }],
        });
        if (files is [var file] && file.TryGetLocalPath() is { } path)
            ViewModel?.UseFile(path);
    }
}
