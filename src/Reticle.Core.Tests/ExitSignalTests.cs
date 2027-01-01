using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public sealed class ExitSignalTests
{
    // Gerçek ad kullanılırsa test, açık duran ayar penceresini kapatır.
    private readonly string _name = @"Local\ReticleTest." + Guid.NewGuid();

    [Fact]
    public void Nobody_listening_is_fine() => ExitSignal.Send(_name);

    [Fact]
    public void The_listener_hears_it_once()
    {
        using var heard = new SemaphoreSlim(0);
        using (ExitSignal.Listen(() => heard.Release(), _name))
        {
            ExitSignal.Send(_name);
            Assert.True(heard.Wait(TimeSpan.FromSeconds(5)));
            Assert.False(heard.Wait(TimeSpan.FromMilliseconds(100)));
        }
        ExitSignal.Send(_name);
        Assert.False(heard.Wait(TimeSpan.FromMilliseconds(100)));
    }
}
