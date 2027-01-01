using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Views;

public partial class ImageView : UserControl
{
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
