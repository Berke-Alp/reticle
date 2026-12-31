using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace Reticle.Settings;

/// <summary>Bir enum özelliğini seçenek düğmelerine bağlar: parametre değere eşitse seçili.</summary>
public sealed class EnumMatch : IValueConverter
{
    public static EnumMatch Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Equals(value, parameter);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? parameter : BindingOperations.DoNothing;
}
