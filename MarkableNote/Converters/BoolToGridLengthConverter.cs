using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MarkableNote.Converters;

public sealed class BoolToGridLengthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not true)
            return new GridLength(0);

        return parameter?.ToString() == "Splitter"
            ? new GridLength(5)
            : new GridLength(1, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        System.Windows.Data.Binding.DoNothing;
}
