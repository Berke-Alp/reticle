using Reticle.Core;

namespace Reticle.Settings.ViewModels;

/// <summary>Nişangâhın tek bir sayısal ayarı: adı, aralığı ve gösterimi.</summary>
public sealed class SettingSlider(
    EditorViewModel editor, Func<string> label, int minimum, Func<CrosshairDesign, int> maximum,
    Func<CrosshairDesign, int> read, Func<CrosshairDesign, int, CrosshairDesign> write,
    Func<int, string> show, bool worksWithImage = false, Func<CrosshairDesign, bool>? isUsed = null) : ViewModelBase
{
    public SettingSlider(EditorViewModel editor, Func<string> label, int minimum, int maximum,
        Func<CrosshairDesign, int> read, Func<CrosshairDesign, int, CrosshairDesign> write,
        Func<int, string> show, bool worksWithImage = false, Func<CrosshairDesign, bool>? isUsed = null)
        : this(editor, label, minimum, _ => maximum, read, write, show, worksWithImage, isUsed) { }

    public string Label => label();
    public double Minimum => minimum;
    public double Maximum => maximum(editor.Design);
    public string Display => show(read(editor.Design));

    /// <summary>Şu anki tasarımda etkisi yoksa kapalıdır; kendi PNG'si kullanılırken çizim ayarlarının hiçbiri etkilemez.</summary>
    public bool IsEnabled => (worksWithImage || !editor.HasImage) && isUsed?.Invoke(editor.Design) != false;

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
