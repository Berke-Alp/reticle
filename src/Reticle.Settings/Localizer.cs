using Avalonia;
using Avalonia.Data;
using Reticle.Core.Localization;

namespace Reticle.Settings;

/// <summary>Arayüzün seçili dili. Değişince ekrandaki bütün metinler yenilenir.</summary>
public static class Localizer
{
    private static event Action? Changed;

    public static string Language
    {
        get;
        set
        {
            if (field == value)
                return;
            field = value;
            Changed?.Invoke();
        }
    } = "en";

    public static string Say(Text key) => Strings.Get(Language, key);

    internal sealed class Source(Text key) : IObservable<string>
    {
        public IDisposable Subscribe(IObserver<string> observer)
        {
            void Push() => observer.OnNext(Say(key));
            Changed += Push;
            Push();
            return new Subscription(() => Changed -= Push);
        }
    }

    private sealed class Subscription(Action end) : IDisposable
    {
        public void Dispose() => end();
    }
}

/// <summary>XAML'de çeviri: <c>Text="{l:Say Editor}"</c>.</summary>
public sealed class SayExtension(Text key)
{
    public BindingBase ProvideValue() => new Localizer.Source(key).ToBinding();
}
