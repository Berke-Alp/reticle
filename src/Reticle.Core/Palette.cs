using System.Diagnostics.CodeAnalysis;

namespace Reticle.Core;

public static class Palette
{
    public static IReadOnlyList<string> Colors { get; } =
    [
        "#FFFFFF", "#C9D1CC", "#7E8A84", "#111513", "#FF0000", "#FF5A4D",
        "#FF8C00", "#FFB938", "#FFFF00", "#C8FF2E", "#00FF00", "#4DFF88",
        "#00C46A", "#40E0D0", "#00E5FF", "#38A6FF", "#3366FF", "#7A5CFF",
        "#B45CFF", "#FF4DF0", "#FF69B4", "#FFA8CF", "#C98A5A", "#F2D9A8",
    ];

    /// <summary>1.0.5'in ColorIdx sırası.</summary>
    public static IReadOnlyList<string> Legacy { get; } =
        ["#FFFFFF", "#00FF00", "#FFFF00", "#FF0000", "#40E0D0", "#FF8C00", "#FF69B4"];

    /// <summary>"a6ff4d" veya "#A6FF4D" kabul eder, "#A6FF4D" biçiminde döndürür.</summary>
    public static bool TryParseHex(string? text, [NotNullWhen(true)] out string? hex)
    {
        hex = null;
        var digits = text.AsSpan().Trim();
        if (digits.StartsWith("#"))
            digits = digits[1..];
        if (digits.Length != 6 || digits.ContainsAnyExcept("0123456789abcdefABCDEF"))
            return false;
        hex = "#" + digits.ToString().ToUpperInvariant();
        return true;
    }
}
