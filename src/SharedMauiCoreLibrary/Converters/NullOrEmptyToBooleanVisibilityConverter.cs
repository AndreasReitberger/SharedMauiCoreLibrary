using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class NullOrEmptyToBooleanVisibilityConverter : IValueConverter
    {

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value switch
            {
                null => false,
                string text => !string.IsNullOrEmpty(text),
                Array array => array.Length > 0,
                System.Collections.ICollection collection => collection.Count > 0,
                _ => true
            };
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException("A boolean visibility value cannot identify the original value or its type.");
        }
    }
}
