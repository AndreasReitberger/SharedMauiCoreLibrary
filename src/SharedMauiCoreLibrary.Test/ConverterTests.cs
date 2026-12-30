using AndreasReitberger.Shared.Core.Converters;
using System.Globalization;

namespace SharedMauiCoreLibrary.Test;

public class ConverterTests
{
    static readonly CultureInfo InvariantCulture = CultureInfo.InvariantCulture;

    [Test]
    public void BooleanVisibilityConverters_RoundTrip()
    {
        BooleanVisibilityConverter visibleConverter = new();
        BooleanReverseVisibilityConverter reverseConverter = new();

        Assert.That(visibleConverter.ConvertBack(true, typeof(bool), null, InvariantCulture), Is.True);
        Assert.That(visibleConverter.ConvertBack(false, typeof(bool), null, InvariantCulture), Is.False);
        Assert.That(reverseConverter.ConvertBack(false, typeof(bool), null, InvariantCulture), Is.True);
        Assert.That(reverseConverter.ConvertBack(true, typeof(bool), null, InvariantCulture), Is.False);
    }

    [Test]
    public void BooleanToIconConverter_MapsConfiguredIconsBackToBooleans()
    {
        BooleanToIconConverter converter = new() { True = "enabled", False = "disabled" };

        Assert.That(converter.ConvertBack("enabled", typeof(bool), null, InvariantCulture), Is.True);
        Assert.That(converter.ConvertBack("disabled", typeof(bool), null, InvariantCulture), Is.False);
        Assert.That(() => converter.ConvertBack("unknown", typeof(bool), null, InvariantCulture), Throws.TypeOf<FormatException>());
    }

    [Test]
    public void ColorAndBrushStringConverters_RoundTripHexColors()
    {
        Color expected = Color.FromArgb("#80402010");
        ColorToStringConverter colorConverter = new();
        StringToColorConverter stringConverter = new();
        BrushToStringConverter brushConverter = new();

        string colorHex = (string)colorConverter.Convert(expected, typeof(string), null, InvariantCulture)!;
        Color colorResult = (Color)colorConverter.ConvertBack(colorHex, typeof(Color), null, InvariantCulture)!;
        Color stringResult = (Color)stringConverter.Convert(colorHex, typeof(Color), null, InvariantCulture)!;
        string reverseHex = (string)stringConverter.ConvertBack(expected, typeof(string), null, InvariantCulture)!;
        SolidColorBrush brushResult = (SolidColorBrush)brushConverter.ConvertBack(colorHex, typeof(Brush), null, InvariantCulture)!;

        Assert.That(colorResult, Is.EqualTo(expected));
        Assert.That(stringResult, Is.EqualTo(expected));
        Assert.That(Color.FromArgb(reverseHex), Is.EqualTo(expected));
        Assert.That(brushResult.Color, Is.EqualTo(expected));
    }

    [Test]
    public void DateConverters_RoundTripTheirUnixUnits()
    {
        DateTime unspecifiedDate = new(2020, 5, 6, 7, 8, 9, 123, DateTimeKind.Unspecified);
        IntToDateTimeConverter millisecondsConverter = new();
        long milliseconds = (long)millisecondsConverter.ConvertBack(unspecifiedDate, typeof(long), null, InvariantCulture)!;
        DateTime millisecondsResult = (DateTime)millisecondsConverter.Convert(milliseconds, typeof(DateTime), null, InvariantCulture)!;

        const double seconds = 1735689600.125;
        UnixDateToDateTimeConverter secondsConverter = new();
        DateTime secondsResult = (DateTime)secondsConverter.Convert(seconds, typeof(DateTime), null, InvariantCulture)!;
        double secondsRoundTrip = (double)secondsConverter.ConvertBack(secondsResult, typeof(double), null, InvariantCulture)!;

        Assert.That(millisecondsResult.Ticks, Is.EqualTo(unspecifiedDate.Ticks));
        Assert.That(secondsRoundTrip, Is.EqualTo(seconds).Within(0.001));
    }

    [Test]
    public void ByteConverters_ConvertBackToWholeBytes()
    {
        LongToGigaByteConverter gigaByteConverter = new();
        LongToMegaByteConverter megaByteConverter = new();

        Assert.That(gigaByteConverter.ConvertBack(2d, typeof(long), null, InvariantCulture), Is.EqualTo(2L * 1024 * 1024 * 1024));
        Assert.That(megaByteConverter.ConvertBack(3d, typeof(long), null, InvariantCulture), Is.EqualTo(3L * 1024 * 1024));
    }

    [Test]
    public void MonthConverter_UsesTheRequestedCultureInBothDirections()
    {
        CultureInfo culture = CultureInfo.GetCultureInfo("en-US");
        LongToMonthConverter converter = new();

        Assert.That(converter.Convert(3, typeof(string), null, culture), Is.EqualTo("March"));
        Assert.That(converter.ConvertBack("march", typeof(long), null, culture), Is.EqualTo(3L));
    }

    [Test]
    public void UriConverter_ConvertsRelativeAndAbsoluteStringsBackToUris()
    {
        UriToStringConverter converter = new();
        const string relativeUri = "../images/logo.png";

        Uri uri = (Uri)converter.ConvertBack(relativeUri, typeof(Uri), null, InvariantCulture)!;

        Assert.That(uri.IsAbsoluteUri, Is.False);
        Assert.That(uri.OriginalString, Is.EqualTo(relativeUri));
    }

    [Test]
    public void NullOrEmptyVisibilityConverter_HidesNullAndEmptyValues()
    {
        NullOrEmptyToBooleanVisibilityConverter converter = new();

        Assert.That(converter.Convert(null, typeof(bool), null, InvariantCulture), Is.False);
        Assert.That(converter.Convert(string.Empty, typeof(bool), null, InvariantCulture), Is.False);
        Assert.That(converter.Convert(Array.Empty<int>(), typeof(bool), null, InvariantCulture), Is.False);
        Assert.That(converter.Convert(new List<int>(), typeof(bool), null, InvariantCulture), Is.False);
        Assert.That(converter.Convert(new[] { 1 }, typeof(bool), null, InvariantCulture), Is.True);
    }

    [Test]
    public void LossyConverters_RejectReverseConversionExplicitly()
    {
        ColorToBlackWhiteConverter converter = new();

        Assert.That(
            () => converter.ConvertBack(Colors.Black, typeof(Color), null, InvariantCulture),
            Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public void SecondsToEtaConverters_ConvertBackToSeconds()
    {
        DateTime eta = DateTime.Now.AddHours(2);
        DoubleSecondsToETAConverter secondsConverter = new();
        UnixDoubleHoursToETAConverter unixSecondsConverter = new();

        double seconds = (double)secondsConverter.ConvertBack(eta, typeof(double), null, InvariantCulture)!;
        double unixSeconds = (double)unixSecondsConverter.ConvertBack(eta, typeof(double), null, InvariantCulture)!;

        Assert.That(seconds, Is.EqualTo(7200).Within(1));
        Assert.That(unixSeconds, Is.EqualTo(7200).Within(1));
    }
}
