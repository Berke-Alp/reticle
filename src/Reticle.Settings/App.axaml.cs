using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Reticle.Core;
using Reticle.Core.Localization;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var store = new ConfigStore(AppInfo.DataFolder);
            var config = store.LoadOrDefault(LegacyInstall.FindFolder());
            var autoStart = new AutoStart(Path.Combine(AppContext.BaseDirectory, AppInfo.OverlayExe));
            var window = new MainWindow(new MainViewModel(store, config, new OverlayClient(), autoStart, new VelopackUpdater(), SystemLanguage.Detect()));
            desktop.MainWindow = window;
            SingleInstance.OnSecondLaunch(() => Dispatcher.UIThread.Post(window.BringToFront));
            var exit = ExitSignal.Listen(() => Dispatcher.UIThread.Post(window.Close));
            window.Closed += (_, _) => exit.Dispose();
        }
        base.OnFrameworkInitializationCompleted();
    }
}
