using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Views;

public partial class EditorView : UserControl
{
    public EditorView()
    {
        InitializeComponent();
        HexBox.LostFocus += (_, _) => ViewModel?.TidyHex();
        BrowseButton.Click += Browse;
    }

    private EditorViewModel? ViewModel => DataContext as EditorViewModel;

    private async void Browse(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } window)
            return;
        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            FileTypeFilter = [new FilePickerFileType("PNG") { Patterns = ["*.png"] }],
        });
        if (files is [var file] && file.TryGetLocalPath() is { } path)
            ViewModel?.UseImage(path);
    }
}
