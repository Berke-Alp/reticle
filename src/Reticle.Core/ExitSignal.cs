namespace Reticle.Core;

/// <summary>Tepsideki Çıkış'ın açık ayar penceresini de kapatması için iki process arasındaki işaret.</summary>
public static class ExitSignal
{
    private const string Name = @"Local\Reticle.Exit";

    public static void Send(string name = Name)
    {
        // Pencere açık değilse işaret de yoktur.
        if (!EventWaitHandle.TryOpenExisting(name, out var signal))
            return;
        using (signal)
            signal.Set();
    }

    /// <param name="exit">Arka plan thread'inde çağrılır.</param>
    /// <returns>Dispose edilene kadar dinler.</returns>
    public static IDisposable Listen(Action exit, string name = Name)
    {
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, name);
        return new Listener(signal, ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => exit(), null, Timeout.Infinite, executeOnlyOnce: true));
    }

    private sealed class Listener(EventWaitHandle signal, RegisteredWaitHandle wait) : IDisposable
    {
        public void Dispose()
        {
            wait.Unregister(null);
            signal.Dispose();
        }
    }
}
