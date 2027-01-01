namespace Reticle.Settings.ViewModels;

/// <summary>Nişangâhın tek bir sayısal ayarı: adı, aralığı ve gösterimi.</summary>
/// <param name="isUsed">Yanlışsa ayarın şu an etkisi yoktur, sürgü kapalı görünür.</param>
public sealed class SettingSlider(Func<string> label, int minimum, Func<int> maximum,
    Func<int> read, Action<int> write, Func<int, string> show, Func<bool>? isUsed = null) : ViewModelBase
{
    public string Label => label();
    public double Minimum => minimum;
    public double Maximum => maximum();
    public string Display => show(read());
    public bool IsEnabled => isUsed?.Invoke() != false;

    public double Value
    {
        get => read();
        set
        {
            var rounded = (int)Math.Round(value);
            if (rounded != read())
                write(rounded);
        }
    }

    internal void Refresh() => Raise(null);
}
