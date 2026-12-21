using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    public sealed class IntToDateTimeConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            try
            {
                DateTime dt = DateTime.MinValue;
                TimeSpan ts = TimeSpan.FromMilliseconds(System.Convert.ToDouble(value));
                dt = new DateTime(1970, 1, 1, 0, 0, 0, 0).Add(ts);

                return dt;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not DateTime dateTime)
                return null;

            double unixMilliseconds = (DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified) - DateTime.UnixEpoch).TotalMilliseconds;
            Type resultType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (resultType == typeof(int))
                return checked((int)Math.Round(unixMilliseconds, MidpointRounding.AwayFromZero));
            if (resultType == typeof(double))
                return unixMilliseconds;
            if (resultType == typeof(float))
                return (float)unixMilliseconds;

            return System.Convert.ToInt64(Math.Round(unixMilliseconds, MidpointRounding.AwayFromZero));
        }
    }
}
