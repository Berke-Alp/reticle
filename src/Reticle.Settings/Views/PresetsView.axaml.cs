using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Reticle.Core;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Views;

public partial class PresetsView : UserControl
{
    private const double CardMinWidth = 190, Spacing = 14;

    public static readonly DirectProperty<PresetsView, int> ColumnsProperty =
        AvaloniaProperty.RegisterDirect<PresetsView, int>(nameof(Columns), v => v.Columns);

    private static readonly FilePickerFileType s_fileType = new(AppInfo.Name) { Patterns = [$"*.{PresetFile.Extension}"] };

    public PresetsView() => InitializeComponent();

    /// <summary>Genişliğe sığan kart sayısı.</summary>
    public int Columns { get; private set => SetAndRaise(ColumnsProperty, ref field, value); } = 4;

    private PresetsViewModel? ViewModel => DataContext as PresetsViewModel;

    private async void Import(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } window || ViewModel is not { } presets)
            return;
        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = [s_fileType] });
        if (files is not [var file] || file.TryGetLocalPath() is not { } path)
            return;
        var before = presets.Cards.Count;
        presets.Import(path);
        // Yeniler sona eklenir; kullanıcı onları görsün.
        if (presets.Cards.Count > before)
            Dispatcher.UIThread.Post(Scroller.ScrollToEnd, DispatcherPriority.Background);
    }

    private async void ExportAll(object? sender, RoutedEventArgs e)
    {
        if (await PickTarget(AppInfo.Name) is { } path)
            ViewModel?.ExportAll(path);
    }

    private async void Share(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is PresetCard card && await PickTarget(PresetsViewModel.FileNameFor(card.Name)) is { } path)
            ViewModel?.Export(card, path);
    }

    private async Task<string?> PickTarget(string name)
    {
        if (TopLevel.GetTopLevel(this) is not { } window)
            return null;
        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = name,
            DefaultExtension = PresetFile.Extension,
            FileTypeChoices = [s_fileType],
        });
        return file?.TryGetLocalPath();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Columns = Math.Max(1, (int)((e.NewSize.Width + Spacing) / (CardMinWidth + Spacing)));
    }
}
