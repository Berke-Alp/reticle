using Avalonia;
using Avalonia.Controls;

namespace Reticle.Settings.Views;

public partial class PresetsView : UserControl
{
    private const double CardMinWidth = 190, Spacing = 14;

    public static readonly DirectProperty<PresetsView, int> ColumnsProperty =
        AvaloniaProperty.RegisterDirect<PresetsView, int>(nameof(Columns), v => v.Columns);

    public PresetsView() => InitializeComponent();

    /// <summary>Genişliğe sığan kart sayısı.</summary>
    public int Columns { get; private set => SetAndRaise(ColumnsProperty, ref field, value); } = 4;

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Columns = Math.Max(1, (int)((e.NewSize.Width + Spacing) / (CardMinWidth + Spacing)));
    }
}
