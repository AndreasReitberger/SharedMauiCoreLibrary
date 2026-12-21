using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class BooleanToIconConverter : IValueConverter
    {
        public string True { get; set; } = string.Empty;
        public string False { get; set; } = string.Empty;

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool trueState)
            {
                if (trueState)
                    return True;
                else 
                    return False;
            }
            return False;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string icon)
                throw new FormatException("The converted icon must be a string.");

            bool matchesTrue = string.Equals(icon, True, StringComparison.Ordinal);
            bool matchesFalse = string.Equals(icon, False, StringComparison.Ordinal);
            if (matchesTrue == matchesFalse)
                throw new FormatException("The icon does not uniquely identify a boolean value.");

            return matchesTrue;
        }
    }
}
