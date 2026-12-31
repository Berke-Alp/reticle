using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public class AppInfoTests
{
    [Fact]
    public void Name_is_Reticle() => Assert.Equal("Reticle", AppInfo.Name);
}
