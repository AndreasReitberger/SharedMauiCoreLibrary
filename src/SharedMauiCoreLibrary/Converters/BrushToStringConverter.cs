using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class BrushToStringConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is SolidColorBrush color)
            {
                return color.Color.ToArgbHex();
            }
            return string.Empty;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string hex && !string.IsNullOrWhiteSpace(hex)
                ? new SolidColorBrush(Color.FromArgb(hex))
                : null;
        }
    }
}
