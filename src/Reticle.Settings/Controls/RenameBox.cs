using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Controls;

/// <summary>Görününce odağı alır; Enter veya odak kaybı adı kaydeder, Esc vazgeçer.</summary>
public sealed class RenameBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // Kutu yerleşmeden odak alamaz, bu yüzden bir sonraki tura bırakılır.
        if (change.Property == IsVisibleProperty && IsVisible)
            Dispatcher.UIThread.Post(() =>
            {
                Focus();
                SelectAll();
            }, DispatcherPriority.Input);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape && DataContext is PresetCard card)
        {
            if (e.Key == Key.Enter)
                card.EndRename();
            else
                card.CancelRename();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        (DataContext as PresetCard)?.EndRename();
    }
}
