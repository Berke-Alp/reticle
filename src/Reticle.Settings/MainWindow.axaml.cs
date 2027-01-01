using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Reticle.Core;
using Reticle.Core.Localization;
using Reticle.Settings.Controls;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings;

public partial class MainWindow : Window
{
    private const double NarrowBelow = 1000;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Title = AppName.Text = AppInfo.Name;

        // ElementRole yalnızca bölgeyi Windows'a tanıtır (yerleşim menüsü için); işi yine Click yapar.
        MinimizeButton.Click += (_, _) => WindowState = WindowState.Minimized;
        MaximizeButton.Click += (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        CloseButton.Click += (_, _) => Close();

        AddHandler(PointerPressedEvent, LeaveInput, RoutingStrategies.Tunnel);

        var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        poll.Tick += (_, _) => viewModel.RefreshVisibility();
        Opened += (_, _) =>
        {
            viewModel.Connect();
            ReadScreens(null, EventArgs.Empty);
            base.Screens.Changed += ReadScreens;
            poll.Start();
        };
        Closed += (_, _) =>
        {
            poll.Stop();
            base.Screens.Changed -= ReadScreens;
            viewModel.Flush();
        };
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Language))
                UpdateMaximizeButton();
        };
        UpdateMaximizeButton();

        void ReadScreens(object? sender, EventArgs e) => viewModel.ConnectedScreens = Core.Screens.List();
    }

    /// <summary>İkinci kez açılınca bu pencere öne gelir.</summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClientSizeProperty)
            Classes.Set("narrow", ClientSize.Width < NarrowBelow);
        else if (change.Property == WindowStateProperty && MaximizeButton is not null)
            UpdateMaximizeButton();
    }

    /// <summary>Boş bir yere tıklamak da yazmayı veya kısayol beklemeyi bitirir; Avalonia odağı kendiliğinden bırakmıyor.</summary>
    private void LeaveInput(object? sender, PointerPressedEventArgs e)
    {
        if (FocusManager?.GetFocusedElement() is Control box and (TextBox or HotkeyBox) && e.Source is Visual target && !box.IsVisualAncestorOf(target))
            FocusManager.Focus(null);
    }

    private void UpdateMaximizeButton()
    {
        var maximized = WindowState == WindowState.Maximized;
        MaximizeIcon.Data = (Geometry)this.FindResource(maximized ? "IconRestore" : "IconMaximize")!;
        AutomationProperties.SetName(MaximizeButton, Localizer.Say(maximized ? Text.Restore : Text.Maximize));
    }
}
