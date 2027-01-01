using System.Globalization;

namespace Reticle.Core;

/// <summary>Eski C++ sürümlerinin (1.0.5 ve 1.1.0) crosshair.ini, presets.txt ve crosshair.png dosyalarını okur. Dosyalara dokunmaz.</summary>
public static class LegacyImporter
{
    // presets.txt sütunları da bu sıradadır.
    private static readonly string[] Keys =
    [
        "Length", "Thickness", "Gap", "Outline", "Center dot", "Red", "Green", "Blue",
        "Opacity %", "TStyle", "UsePng", "Shape", "Custom", "ColorIdx",
        "RingSize", "RingWidth", "RingStyle", // 1.1.0 ile geldi
    ];
    private static readonly int[] Defaults = [8, 2, 4, 1, 0, 0, 255, 0, 100, 0, 0, 0, 0, 1, 0, 2, 0];
    private static readonly int[] Min = [0, 1, 0, 0, 0, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 1, 0];
    private static readonly int[] Max = [40, 10, 20, 3, 24, 255, 255, 255, 100, 1, 1, 7, 1, 6, 40, 6, 2];

    /// <summary>Eski sıradaki şekiller ve aynı değerde bizimkinden kaç kat büyük çizildikleri.</summary>
    private static readonly (CenterShape Shape, double Scale)[] Shapes =
    [
        (CenterShape.Square, 1), (CenterShape.Circle, 1), (CenterShape.Diamond, 1), (CenterShape.Triangle, 1.15),
        (CenterShape.Roof, 1.4), (CenterShape.Star, 1.25), (CenterShape.Heart, 1.3), (CenterShape.Hexagon, 1.15),
    ];

    /// <summary>Düz, kesikli, bölünmüş.</summary>
    private static readonly (int Segments, int GapDegrees)[] RingStyles = [(1, 30), (16, 9), (4, 34)];

    private static readonly string[] Languages = ["en", "tr", "ru"];

    /// <summary>1.1.0'ın ilk açılışta oluşturduğu preset'ler.</summary>
    public static IReadOnlyList<Preset> StarterPresets { get; } = ParsePresets(png: null, lines:
    [
        "Classic Green\t8\t2\t4\t1\t0\t0\t255\t0\t100\t0\t0\t0\t0\t1",
        "Tiny Dot\t0\t1\t0\t1\t4\t255\t255\t255\t100\t0\t0\t1\t0\t0",
        "Turquoise T\t10\t2\t3\t1\t2\t64\t224\t208\t100\t1\t0\t2\t0\t4",
        "Ring and Dot\t0\t2\t4\t1\t3\t255\t255\t255\t100\t0\t0\t1\t1\t1\t14\t2\t0",
        "Star\t0\t2\t4\t1\t9\t255\t230\t60\t100\t0\t0\t5\t1\t1\t0\t2\t0",
        "Heart\t0\t2\t4\t1\t10\t255\t105\t180\t100\t0\t0\t6\t1\t1\t0\t2\t0",
    ]);

    public static bool HasFiles(string folder) =>
        File.Exists(Path.Combine(folder, "crosshair.ini")) || File.Exists(Path.Combine(folder, "presets.txt"));

    /// <returns>Klasörde eski dosya yoksa null.</returns>
    public static AppConfig? TryImport(string folder)
    {
        string ini = Path.Combine(folder, "crosshair.ini"), list = Path.Combine(folder, "presets.txt"),
            file = Path.Combine(folder, "crosshair.png");
        if (!File.Exists(ini) && !File.Exists(list))
            return null;
        var png = File.Exists(file) ? file : null;

        var settings = File.Exists(ini) ? ReadIni(ini) : [];
        var values = Keys.Select((key, i) => Parse(settings.GetValueOrDefault("c/" + key), i)).ToArray();
        var current = ToDesign(values);
        var image = ToImage(values, png);
        var presets = File.Exists(list) ? ParsePresets(File.ReadLines(list), png) : StarterPresets;

        if (!int.TryParse(settings.GetValueOrDefault("ui/Active"), CultureInfo.InvariantCulture, out var active)
            || active < 0 || active >= presets.Count)
            active = presets.ToList().FindIndex(p => image is null ? p.Image is null && p.Design == current : p.Image == image);

        return new AppConfig
        {
            Current = current,
            Image = image,
            UseImage = image is not null,
            Presets = presets,
            ActivePreset = active,
            Language = int.TryParse(settings.GetValueOrDefault("ui/Lang"), CultureInfo.InvariantCulture, out var language)
                ? Languages.ElementAtOrDefault(language) : null,
            Hotkey = ReadHotkey(settings),
        };
    }

    private static Hotkey ReadHotkey(Dictionary<string, string> settings) =>
        uint.TryParse(settings.GetValueOrDefault("ui/HkMods"), CultureInfo.InvariantCulture, out var modifiers)
        && uint.TryParse(settings.GetValueOrDefault("ui/HkVk"), CultureInfo.InvariantCulture, out var key)
        && modifiers is > 0 and <= 15 && key is > 0 and < 255
            ? new Hotkey(modifiers, key)
            : Hotkey.Default;

    private static Preset[] ParsePresets(IEnumerable<string> lines, string? png) =>
        [.. lines.Select(line => line.Split('\t'))
            .Where(cells => cells.Length > 1 && !string.IsNullOrWhiteSpace(cells[0]))
            .Select(cells => (Name: cells[0].Trim(), Values: Keys.Select((_, i) => Parse(cells.ElementAtOrDefault(i + 1), i)).ToArray()))
            .Select(p => ToImage(p.Values, png) is { } image
                ? new Preset(p.Name, CrosshairDesign.Default, image)
                : new Preset(p.Name, ToDesign(p.Values)))];

    private static int Parse(string? text, int index) =>
        Math.Clamp(int.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : Defaults[index], Min[index], Max[index]);

    private static CustomImage? ToImage(int[] v, string? png) =>
        v[10] == 1 && png is not null ? new CustomImage(png, Path.GetFileName(png), Opacity: v[8]) : null;

    private static CrosshairDesign ToDesign(int[] v) => new()
    {
        LineLength = v[0],
        LineThickness = v[1],
        Gap = v[2],
        Outline = v[3],
        // Eskisi noktayı, çizgi kapalı olsa bile kalınlığa göre hizalıyordu. Görünüm değişmesin.
        CenterSize = v[4] == 0 ? 0 : CrosshairRenderer.MatchParity((int)Math.Round(v[4] * Shapes[v[11]].Scale), v[1]),
        Opacity = v[8],
        TStyle = v[9] == 1,
        CenterShape = Shapes[v[11]].Shape,
        RingRadius = v[14],
        RingThickness = v[15],
        RingSegments = RingStyles[v[16]].Segments,
        RingGapDegrees = RingStyles[v[16]].GapDegrees,
        Color = v[12] == 1 ? $"#{v[5]:X2}{v[6]:X2}{v[7]:X2}" : Palette.Legacy[v[13]],
    };

    /// <returns>"bölüm/anahtar" → değer.</returns>
    private static Dictionary<string, string> ReadIni(string file)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var section = "";
        foreach (var line in File.ReadLines(file).Select(l => l.Trim()))
        {
            if (line.StartsWith('[') && line.EndsWith(']'))
                section = line[1..^1];
            else if (line.IndexOf('=') is > 0 and var split)
                values.TryAdd($"{section}/{line[..split].Trim()}", line[(split + 1)..].Trim());
        }
        return values;
    }
}
