using System.Globalization;

namespace Reticle.Core;

/// <summary>
/// Tasarımı piksele çevirir; önizleme ve overlay aynı kodu kullanır. Her parça bir uzaklık
/// fonksiyonudur (içeride negatif), kenar yumuşatma ve kontur bu uzaklıktan hesaplanır.
/// Piksel hizalı kenarlar kendiliğinden keskin çıkar.
/// </summary>
public static class CrosshairRenderer
{
    // 1.0.5'te elmas, aynı boyuttaki kareden bu oranda büyük çiziliyordu.
    private const double DiamondScale = 1.35;

    /// <summary>Çizimin dört yanında bırakılan pay: sivri köşelerin konturu ve kenar yumuşatma için.</summary>
    public const int Padding = 2;

    public static CrosshairBitmap Render(CrosshairDesign design)
    {
        var d = FitCenterToLines(design.Clamped());
        var size = BitmapSize(d);
        var pixels = new uint[size * size];

        var parts = new List<Func<double, double, double>>();
        if (d.LineLength > 0)
            parts.Add(Lines(d));
        if (d.CenterSize > 0)
            parts.Add(d.CenterFilled ? Center(d.CenterShape, d.CenterSize / 2.0) : HollowCenter(d));
        if (d.RingRadius > 0)
            parts.Add(Ring(d));
        if (parts.Count == 0)
            return new CrosshairBitmap(size, pixels);

        double alpha = d.Opacity * 255 / 100;
        var (r, g, b) = Rgb(d.Color);
        var (outlineR, outlineG, outlineB) = Rgb(d.OutlineColor);

        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                double px = x + 0.5 - size / 2.0, py = y + 0.5 - size / 2.0;
                var distance = double.MaxValue;
                foreach (var part in parts)
                    distance = Math.Min(distance, part(px, py));

                var fill = Coverage(distance);
                var outline = d.Outline > 0 ? Coverage(distance - d.Outline) : 0;
                if (fill <= 0 && outline <= 0)
                    continue;

                // Kontur dolgunun altında kalır.
                outline *= 1 - fill;
                double Mix(double own, double edge) => alpha / 255 * (own * fill + edge * outline);
                pixels[y * size + x] = Channel(alpha * (fill + outline)) << 24
                    | Channel(Mix(r, outlineR)) << 16 | Channel(Mix(g, outlineG)) << 8 | Channel(Mix(b, outlineB));
            }
        return new CrosshairBitmap(size, pixels);
    }

    /// <summary>
    /// Merkez ile çizgi kalınlığının biri tek biri çiftse merkez yarım piksele düşer ve bulanıklaşır.
    /// 1.0.5 gibi merkezi 1 px büyüterek hizalar.
    /// </summary>
    private static CrosshairDesign FitCenterToLines(CrosshairDesign d) =>
        d.LineLength > 0 && d.CenterSize > 0 ? d with { CenterSize = MatchParity(d.CenterSize, d.LineThickness) } : d;

    internal static int MatchParity(int size, int reference) => size + (size + reference) % 2;

    private static double Coverage(double distance) => Math.Clamp(0.5 - distance, 0, 1);

    private static (double R, double G, double B) Rgb(string hex)
    {
        var rgb = uint.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);
    }

    private static uint Channel(double value) => (uint)Math.Round(value);

    private static int BitmapSize(CrosshairDesign d)
    {
        var extent = 0.0;
        if (d.LineLength > 0)
        {
            var end = LineStart(d) + d.LineLength;
            extent = d.Rotation % 90 == 0 ? end : double.Hypot(end, d.LineThickness / 2.0);
        }
        if (d.CenterSize > 0)
            extent = Math.Max(extent, d.CenterSize / 2.0 * (d.CenterShape == CenterShape.Diamond ? DiamondScale : 1));
        if (d.RingRadius > 0)
            extent = Math.Max(extent, d.RingRadius + d.RingThickness / 2.0);

        // Boyutun tek/çift olması çizgi kalınlığını izler; yoksa çizgi ortaya oturmaz.
        var parity = (d.LineLength > 0 ? d.LineThickness : d.CenterSize) % 2;
        return 2 * ((int)Math.Ceiling(extent) + d.Outline + Padding) + parity;
    }

    /// <summary>1.0.5 boşluğu merkezden değil, çizgi kalınlığındaki orta kareden başlatır.</summary>
    private static double LineStart(CrosshairDesign d) => d.LineThickness / 2.0 + d.Gap;

    private static Func<double, double, double> Lines(CrosshairDesign d)
    {
        var start = LineStart(d);
        double middle = start + d.LineLength / 2.0, halfLength = d.LineLength / 2.0, halfWidth = d.LineThickness / 2.0;
        // Kollar üst, sağ, alt, sol. (dx, dy) kolun dışa bakan yönü.
        var arms = Enumerable.Range(d.TStyle ? 1 : 0, d.TStyle ? 3 : 4)
            .Select(k => Direction(k * 90 + d.Rotation)).ToArray();

        return (x, y) =>
        {
            var best = double.MaxValue;
            foreach (var (dx, dy) in arms)
            {
                var along = Math.Abs(x * dx + y * dy - middle) - halfLength;
                var across = Math.Abs(x * dy - y * dx) - halfWidth;
                best = Math.Min(best, Math.Max(along, across)); // köşeler konturda da keskin kalır
            }
            return best;
        };
    }

    /// <summary>0° yukarı, saat yönünde. Dik açılar yuvarlama hatası olmadan döner.</summary>
    private static (double X, double Y) Direction(int degrees) => (degrees % 360) switch
    {
        0 => (0, -1),
        90 => (1, 0),
        180 => (0, 1),
        270 => (-1, 0),
        var a => (Math.Sin(a * Math.PI / 180), -Math.Cos(a * Math.PI / 180)),
    };

    private static Func<double, double, double> Ring(CrosshairDesign d)
    {
        double radius = d.RingRadius, half = d.RingThickness / 2.0;
        if (d.RingSegments == 1)
            return (x, y) => Math.Abs(double.Hypot(x, y) - radius) - half;

        var step = 2 * Math.PI / d.RingSegments;
        double halfGap = d.RingGapDegrees * Math.PI / 360, turn = d.Rotation * Math.PI / 180;
        return (x, y) =>
        {
            var r = double.Hypot(x, y);
            // En yakın boşluğun ortasına göre açı.
            var angle = Math.Abs(Math.IEEERemainder(Math.Atan2(x, -y) - turn, step));
            var toGapEdge = r * Math.Sin(Math.Clamp(halfGap - angle, -Math.PI / 2, Math.PI / 2));
            return Math.Max(Math.Abs(r - radius) - half, toGapEdge);
        };
    }

    /// <summary>Şeklin kenarından içeri doğru, istenen kalınlıkta bir çerçeve.</summary>
    private static Func<double, double, double> HollowCenter(CrosshairDesign d)
    {
        var shape = Center(d.CenterShape, d.CenterSize / 2.0);
        // Elmasın uzaklığı |x|+|y| ile ölçülüyor; kenara dik uzaklığın √2 katıdır.
        var thickness = d.CenterThickness * (d.CenterShape == CenterShape.Diamond ? Math.Sqrt(2) : 1);
        return (x, y) =>
        {
            var distance = shape(x, y);
            return Math.Max(distance, -distance - thickness);
        };
    }

    private static Func<double, double, double> Center(CenterShape shape, double r) => shape switch
    {
        CenterShape.Circle => (x, y) => double.Hypot(x, y) - r,
        CenterShape.Diamond => (x, y) => Math.Abs(x) + Math.Abs(y) - r * DiamondScale,
        CenterShape.Star => Polygon(Star(r)),
        CenterShape.Heart => Polygon(Heart(r)),
        CenterShape.Triangle => Polygon([(0, -r), (0.957 * r, 0.739 * r), (-0.957 * r, 0.739 * r)]),
        CenterShape.Hexagon => Polygon(Hexagon(r)),
        CenterShape.Roof => Polygon([(0, -0.75 * r), (r, 0.7 * r), (0.55 * r, 0.7 * r), (0, -0.1 * r), (-0.55 * r, 0.7 * r), (-r, 0.7 * r)]),
        _ => (x, y) => Math.Max(Math.Abs(x), Math.Abs(y)) - r,
    };

    private static (double X, double Y)[] Star(double r) =>
        [.. Enumerable.Range(0, 10).Select(i =>
        {
            var length = i % 2 == 0 ? r : r * 0.42;
            return (length * Math.Sin(i * Math.PI / 5), -length * Math.Cos(i * Math.PI / 5));
        })];

    /// <summary>Köşeleri sağda ve solda.</summary>
    private static (double X, double Y)[] Hexagon(double r) =>
        [.. Enumerable.Range(0, 6).Select(i => (r * Math.Cos(i * Math.PI / 3), r * Math.Sin(i * Math.PI / 3)))];

    /// <summary>Sağ yarı iki Bézier eğrisidir, sol yarı aynasıdır.</summary>
    private static (double X, double Y)[] Heart(double r)
    {
        const int steps = 12;
        var right = new List<(double X, double Y)>();
        Add((0, -0.42), (0.2, -1.05), (1, -1), (1, -0.35));
        Add((1, -0.35), (1, 0.15), (0.5, 0.55), (0, 0.95));
        right.Add((0, 0.95 * r));
        var left = right.Skip(1).SkipLast(1).Reverse().Select(p => (-p.X, p.Y));
        return [.. right, .. left];

        void Add((double X, double Y) a, (double X, double Y) b, (double X, double Y) c, (double X, double Y) e)
        {
            for (var i = 0; i < steps; i++)
            {
                double t = (double)i / steps, u = 1 - t;
                double wa = u * u * u, wb = 3 * u * u * t, wc = 3 * u * t * t, we = t * t * t;
                right.Add((r * (wa * a.X + wb * b.X + wc * c.X + we * e.X), r * (wa * a.Y + wb * b.Y + wc * c.Y + we * e.Y)));
            }
        }
    }

    private static Func<double, double, double> Polygon((double X, double Y)[] points) => (x, y) =>
    {
        double nearest = double.MaxValue;
        var inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            var (ax, ay) = points[i];
            var (bx, by) = points[j];
            double ex = bx - ax, ey = by - ay, wx = x - ax, wy = y - ay;
            var t = Math.Clamp((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1);
            nearest = Math.Min(nearest, double.Hypot(wx - ex * t, wy - ey * t));
            if (ay > y != by > y && x < ex * (y - ay) / ey + ax)
                inside = !inside;
        }
        return inside ? -nearest : nearest;
    };
}
