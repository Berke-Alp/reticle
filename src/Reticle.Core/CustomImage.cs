namespace Reticle.Core;

/// <summary>Çizim yerine gösterilen PNG.</summary>
/// <param name="Path">Ayar klasöründeki kopyası.</param>
/// <param name="Name">Kullanıcının seçtiği dosyanın adı.</param>
/// <param name="X">Ortasının ekran ortasından uzaklığı, piksel; sağ artı.</param>
/// <param name="Y">Aşağı artı.</param>
/// <param name="Size">Yüzde; 100 görselin kendi boyutu.</param>
public sealed record CustomImage(string Path, string Name = "", int X = 0, int Y = 0, int Size = 100, int Opacity = 100)
{
    public const int MinSize = 10, MaxSize = 400, MinOpacity = 10;

    /// <summary>Asıl sınır ekranın kenarıdır; bu yalnızca elle bozulmuş dosyalara karşı.</summary>
    public const int MaxOffset = 8192;

    /// <returns>Yolu yoksa null.</returns>
    public CustomImage? Clamped() => string.IsNullOrWhiteSpace(Path) ? null : this with
    {
        Name = Name ?? "",
        X = Math.Clamp(X, -MaxOffset, MaxOffset),
        Y = Math.Clamp(Y, -MaxOffset, MaxOffset),
        Size = Math.Clamp(Size, MinSize, MaxSize),
        Opacity = Math.Clamp(Opacity, MinOpacity, 100),
    };

    /// <summary>Ekrandaki yeri, ekranın sol üst köşesine göre. Ortası ekranın dışına çıkmaz.</summary>
    public Placement Place(int fileWidth, int fileHeight, int screenWidth, int screenHeight)
    {
        var (left, width) = Along(fileWidth, screenWidth, X);
        var (top, height) = Along(fileHeight, screenHeight, Y);
        return new Placement(left, top, width, height);

        (int Start, int Length) Along(int file, int screen, int offset)
        {
            var length = Math.Max((int)Math.Round(file * Size / 100.0, MidpointRounding.AwayFromZero), 1);
            var start = (int)Math.Floor((screen - length) / 2.0) + Math.Clamp(offset, -screen / 2, screen / 2);
            return (Math.Clamp(start, 1 - length, screen - 1), length);
        }
    }
}

/// <summary>Piksel cinsinden bir dikdörtgen.</summary>
public readonly record struct Placement(int Left, int Top, int Width, int Height)
{
    /// <summary>Ekranın içinde kalan parçası.</summary>
    public Placement Within(int screenWidth, int screenHeight)
    {
        int left = Math.Max(Left, 0), top = Math.Max(Top, 0);
        return new Placement(left, top, Math.Min(Left + Width, screenWidth) - left, Math.Min(Top + Height, screenHeight) - top);
    }
}
