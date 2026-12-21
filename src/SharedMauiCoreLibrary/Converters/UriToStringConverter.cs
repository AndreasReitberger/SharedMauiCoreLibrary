using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class UriToStringConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not Uri uri) return string.Empty;
            if (uri is not null)
            {
                return uri.OriginalString;
            }
            else return string.Empty;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string uriText &&
                Uri.TryCreate(uriText, UriKind.RelativeOrAbsolute, out Uri? uri)
                    ? uri
                    : null;
        }
    }
}
