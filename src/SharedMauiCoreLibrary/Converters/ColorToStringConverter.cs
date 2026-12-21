using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class ColorToStringConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is Color color)
            {
                return color.ToArgbHex();
            }
            return string.Empty;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string hex && !string.IsNullOrWhiteSpace(hex)
                ? Color.FromArgb(hex)
                : null;
        }
    }
}
