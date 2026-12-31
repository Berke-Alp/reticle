using System.Text.RegularExpressions;
using Reticle.Core.Localization;
using Xunit;

namespace Reticle.Core.Tests;

public partial class StringsTests
{
    [GeneratedRegex(@"\{\d\}")]
    private static partial Regex Placeholder();

    [Fact]
    public void Three_languages_are_offered() => Assert.Equal(["tr", "en", "ru"], Strings.Languages);

    [Fact]
    public void Every_text_exists_in_every_language_with_the_same_placeholders()
    {
        foreach (var key in Enum.GetValues<Text>())
        {
            var expected = Placeholder().Matches(Strings.Get("en", key)).Select(m => m.Value).Order();
            foreach (var language in Strings.Languages)
            {
                var text = Strings.Get(language, key);
                Assert.False(string.IsNullOrWhiteSpace(text), $"{language}/{key} boş");
                Assert.Equal(expected, Placeholder().Matches(text).Select(m => m.Value).Order());
            }
        }
    }

    [Theory]
    [InlineData("tr", "Ayarlar")]
    [InlineData("en", "Settings")]
    [InlineData("ru", "Настройки")]
    [InlineData("xx", "Settings")]
    public void Get_returns_the_language_or_english(string language, string expected) =>
        Assert.Equal(expected, Strings.Get(language, Text.Settings));

    [Theory]
    [InlineData("tr-TR", "tr")]
    [InlineData("ru-RU", "ru")]
    [InlineData("RU", "ru")]
    [InlineData("de-DE", "en")]
    [InlineData("", "en")]
    public void Detect_maps_the_windows_language(string windows, string expected) =>
        Assert.Equal(expected, Strings.Detect(windows));
}
