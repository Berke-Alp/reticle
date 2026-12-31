using Reticle.Core;
using Xunit;

namespace Reticle.Core.Tests;

public class HotkeyTextTests
{
    [Theory]
    [InlineData(3u, 0x58u, "Ctrl + Alt + X")]
    [InlineData(14u, 0x35u, "Ctrl + Shift + Win + 5")]
    [InlineData(0u, 0x77u, "F8")]
    public void Formats_modifiers_in_a_fixed_order(uint modifiers, uint key, string expected) =>
        Assert.Equal(expected, HotkeyText.Format(new Hotkey(modifiers, key)));

    [Fact]
    public void Arrow_keys_are_not_confused_with_the_numpad() =>
        Assert.NotEqual(HotkeyText.Format(new Hotkey(2, 0x26)), HotkeyText.Format(new Hotkey(2, 0x68)));
}
