using System.Runtime.InteropServices;

namespace Reticle.Settings;

/// <summary>Ayar penceresi bir kez açılır; ikinci açılış mevcut pencereyi öne getirtir.</summary>
internal static partial class SingleInstance
{
    private static EventWaitHandle? s_signal;

    /// <returns>Pencere zaten açıksa false.</returns>
    public static bool TryClaim()
    {
        s_signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Reticle.Settings", out var first);
        if (first)
            return true;
        // Öne geçme hakkı şu an bizde; Windows, devretmezsek diğer pencerenin odak almasına izin vermez.
        const int anyProcess = -1;
        AllowSetForegroundWindow(anyProcess);
        s_signal.Set();
        return false;
    }

    public static void OnSecondLaunch(Action action) =>
        ThreadPool.RegisterWaitForSingleObject(s_signal!, (_, _) => action(), null, Timeout.Infinite, executeOnlyOnce: false);

    [LibraryImport("user32")]
    private static partial int AllowSetForegroundWindow(int processId);
}
