using Avalonia.Controls;
using Avalonia.Threading;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Views;

public partial class EditorView : UserControl
{
    public EditorView()
    {
        InitializeComponent();
        // Yeni kod yazmak veya yapıştırmak için eskisini silmek gerekmesin. Tıklama imleci sonradan yerleştiriyor.
        HexBox.GotFocus += (_, _) => Dispatcher.UIThread.Post(HexBox.SelectAll, DispatcherPriority.Input);
        HexBox.LostFocus += (_, _) => ViewModel?.TidyHex();
    }

    private EditorViewModel? ViewModel => DataContext as EditorViewModel;
}
