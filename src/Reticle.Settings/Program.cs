using Avalonia;
using Reticle.Core;

namespace Reticle.Settings;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackUpdater.Initialize(args);
        if (args.Contains(AppInfo.UpdateArgument))
            VelopackUpdater.RunSilently();
        else if (SingleInstance.TryClaim())
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Yazılımsal çizim: ölçümde GPU çizimine göre RAM'i yarıya indirdi.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software] });
}
