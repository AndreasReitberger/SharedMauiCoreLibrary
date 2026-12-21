using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class LongToMonthConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            try
            {
                int month = System.Convert.ToInt32(value);
                if (month > 0 && month <= 12)
                {

                }
                else
                    month = 1;
                string name = DateTimeFormatInfo.GetInstance(culture).GetMonthName(month);
                return name;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string name)
                throw new FormatException("The month name must be a string.");

            DateTimeFormatInfo dateTimeFormat = DateTimeFormatInfo.GetInstance(culture);
            for (int month = 1; month <= 12; month++)
            {
                if (culture.CompareInfo.Compare(name, dateTimeFormat.GetMonthName(month), CompareOptions.IgnoreCase) == 0)
                {
                    Type resultType = Nullable.GetUnderlyingType(targetType) ?? targetType;
                    return resultType == typeof(long) ? (long)month : month;
                }
            }

            throw new FormatException($"'{name}' is not a month name in culture '{culture.Name}'.");
        }
    }
}
