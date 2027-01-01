namespace Reticle.Settings.Tests;

internal sealed class FakeUpdater : IUpdater
{
    public TaskCompletionSource<string?> Server { get; private set; } = new();
    public Action<int>? Progress;
    public int Checks, Restarts;

    public bool IsInstalled { get; set; } = true;
    public string? ReadyVersion { get; set; }

    public Task<string?> DownloadAsync(Action<int> progress)
    {
        Checks++;
        Progress = progress;
        Server = new();
        return Server.Task;
    }

    public void ApplyAndRestart() => Restarts++;
}
