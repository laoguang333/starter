namespace Launcher.Ui.Converters;

using System;
using System.Globalization;
using System.Windows.Data;

internal sealed class FractionConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double number && number > 0)
        {
            var factor = 1d;
            if (parameter is string text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                factor = parsed;
            }
            else if (parameter is double numericParam)
            {
                factor = numericParam;
            }

            return Math.Round(number * factor, 2);
        }

        return 0d;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
