using Reticle.Core;

namespace Reticle.Settings.Tests;

internal sealed class FakeOverlay : IOverlay
{
    public bool? Visible;
    public uint TakenKey;
    public int Starts;
    public Action? OnStart;
    public List<AppConfig> Received { get; } = [];

    public SendResult Send(AppConfig config)
    {
        if (Visible is null)
            return SendResult.NotRunning;
        Received.Add(config);
        return config.Hotkey.Key == TakenKey ? SendResult.HotkeyTaken : SendResult.Applied;
    }

    public bool? IsVisible() => Visible;

    public bool? ToggleVisibility() => Visible = !Visible;

    public void Start()
    {
        Starts++;
        OnStart?.Invoke();
    }
}
