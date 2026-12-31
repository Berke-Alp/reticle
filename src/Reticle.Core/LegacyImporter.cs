using System.Globalization;

namespace Reticle.Core;

/// <summary>Reticle 1.0.5'in crosshair.ini, presets.txt ve crosshair.png dosyalarını okur. Dosyalara dokunmaz.</summary>
public static class LegacyImporter
{
    // presets.txt sütunları da bu sıradadır.
    private static readonly string[] Keys =
    [
        "Length", "Thickness", "Gap", "Outline", "Center dot", "Red", "Green", "Blue",
        "Opacity %", "TStyle", "UsePng", "Shape", "Custom", "ColorIdx",
    ];
    private static readonly int[] Defaults = [8, 2, 4, 1, 0, 0, 255, 0, 100, 0, 0, 0, 0, 1];
    private static readonly int[] Min = [0, 1, 0, 0, 0, 0, 0, 0, 10, 0, 0, 0, 0, 0];
    private static readonly int[] Max = [40, 10, 20, 3, 10, 255, 255, 255, 100, 1, 1, 2, 1, 6];

    /// <summary>1.0.5'in ilk açılışta oluşturduğu üç preset.</summary>
    public static IReadOnlyList<Preset> StarterPresets { get; } = ParsePresets(
    [
        "Classic Green\t8\t2\t4\t1\t0\t0\t255\t0\t100\t0\t0\t0\t0\t1",
        "Tiny Dot\t0\t1\t0\t1\t4\t255\t255\t255\t100\t0\t0\t1\t0\t0",
        "Turquoise T\t10\t2\t3\t1\t2\t64\t224\t208\t100\t1\t0\t2\t0\t4",
    ]);

    /// <returns>Klasörde eski dosya yoksa null.</returns>
    public static AppConfig? TryImport(string folder)
    {
        string ini = Path.Combine(folder, "crosshair.ini"), list = Path.Combine(folder, "presets.txt"),
            png = Path.Combine(folder, "crosshair.png");
        if (!File.Exists(ini) && !File.Exists(list))
            return null;

        var settings = File.Exists(ini) ? ReadIni(ini) : [];
        var values = Keys.Select((key, i) => Parse(settings.GetValueOrDefault("c/" + key), i)).ToArray();
        var current = ToDesign(values);
        var presets = File.Exists(list) ? ParsePresets(File.ReadLines(list)) : StarterPresets;

        if (!int.TryParse(settings.GetValueOrDefault("ui/Active"), CultureInfo.InvariantCulture, out var active)
            || active < 0 || active >= presets.Count)
            active = presets.ToList().FindIndex(p => p.Design == current);

        var usePng = values[10] == 1 && File.Exists(png);
        return new AppConfig
        {
            Current = usePng ? current with { ImagePath = png } : current,
            Presets = presets,
            ActivePreset = active,
        };
    }

    private static Preset[] ParsePresets(IEnumerable<string> lines) =>
        [.. lines.Select(line => line.Split('\t'))
            .Where(cells => cells.Length > 1 && !string.IsNullOrWhiteSpace(cells[0]))
            .Select(cells => new Preset(cells[0].Trim(), ToDesign(
                [.. Keys.Select((_, i) => Parse(cells.ElementAtOrDefault(i + 1), i))])))];

    private static int Parse(string? text, int index) =>
        Math.Clamp(int.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : Defaults[index], Min[index], Max[index]);

    private static CrosshairDesign ToDesign(int[] v) => new()
    {
        LineLength = v[0],
        LineThickness = v[1],
        Gap = v[2],
        Outline = v[3],
        // 1.0.5 noktayı, çizgi kapalı olsa bile kalınlığa göre hizalıyordu. Görünüm değişmesin.
        CenterSize = v[4] == 0 ? 0 : CrosshairRenderer.MatchParity(v[4], v[1]),
        Opacity = v[8],
        TStyle = v[9] == 1,
        CenterShape = (CenterShape)v[11],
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
