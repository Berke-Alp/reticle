using Avalonia.Media.Imaging;

namespace Reticle.Settings.Controls;

/// <summary>Bir kontrolün gösterdiği PNG; yol değişmedikçe yeniden okunmaz.</summary>
internal sealed class ImageFile : IDisposable
{
    private string? _path;

    public Bitmap? Bitmap { get; private set; }

    /// <returns>Dosya açılamıyorsa null.</returns>
    public Bitmap? Load(string? path)
    {
        if (path == _path)
            return Bitmap;
        Dispose();
        _path = path;
        if (path is null)
            return null;
        try
        {
            Bitmap = new Bitmap(path);
        }
        catch (Exception)
        {
            // Skia bozuk dosyada farklı türde hatalar atıyor; hepsi "açılamadı" demek.
        }
        return Bitmap;
    }

    public void Dispose()
    {
        Bitmap?.Dispose();
        Bitmap = null;
        _path = null;
    }
}
