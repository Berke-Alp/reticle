using Reticle.Core;

namespace Reticle.Settings.ViewModels;

/// <summary>Nişangâhın tek bir sayısal ayarı: adı, aralığı ve gösterimi.</summary>
public sealed class SettingSlider(
    EditorViewModel editor, Func<string> label, int minimum, Func<CrosshairDesign, int> maximum,
    Func<CrosshairDesign, int> read, Func<CrosshairDesign, int, CrosshairDesign> write,
    Func<int, string> show, bool worksWithImage = false) : ViewModelBase
{
    public SettingSlider(EditorViewModel editor, Func<string> label, int minimum, int maximum,
        Func<CrosshairDesign, int> read, Func<CrosshairDesign, int, CrosshairDesign> write,
        Func<int, string> show, bool worksWithImage = false)
        : this(editor, label, minimum, _ => maximum, read, write, show, worksWithImage) { }

    public string Label => label();
    public double Minimum => minimum;
    public double Maximum => maximum(editor.Design);
    public string Display => show(read(editor.Design));

    /// <summary>Kendi PNG'si kullanılırken çizim ayarlarının etkisi yoktur.</summary>
    public bool IsEnabled => worksWithImage || !editor.HasImage;

    public double Value
    {
        get => read(editor.Design);
        set
        {
            var rounded = (int)Math.Round(value);
            if (rounded != read(editor.Design))
                editor.Change(write(editor.Design, rounded));
        }
    }

    internal void Refresh() => Raise(null);
}
