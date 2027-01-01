using System.Runtime.InteropServices;

namespace Reticle.Settings;

/// <summary>Ayar penceresi bir kez açılır; ikinci açılış mevcut pencereyi öne getirtir.</summary>
internal static partial class SingleInstance
{
    private const string Name = @"Local\Reticle.Settings";

    private static EventWaitHandle? s_signal;

    /// <summary>Açık bir ayar penceresi var mı?</summary>
    public static bool IsOpen
    {
        get
        {
            var open = EventWaitHandle.TryOpenExisting(Name, out var signal);
            signal?.Dispose();
            return open;
        }
    }

    /// <returns>Pencere zaten açıksa false.</returns>
    public static bool TryClaim()
    {
        s_signal = new EventWaitHandle(false, EventResetMode.AutoReset, Name, out var first);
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
