using System.Globalization;

namespace AndreasReitberger.Shared.Core.Converters
{
    static class NumericValue
    {
        /// <summary>
        /// Gets the value of any numeric type (such as <c>int</c>, <c>float</c> or <c>decimal</c>) as <c>double</c>.
        /// </summary>
        public static bool TryGetDouble(object? value, out double result)
        {
            // The numeric type codes are contiguous
            bool isNumber = value is not null and not Enum
                && Type.GetTypeCode(value.GetType()) is >= TypeCode.SByte and <= TypeCode.Decimal;
            result = isNumber ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : 0;
            return isNumber;
        }
    }
}
