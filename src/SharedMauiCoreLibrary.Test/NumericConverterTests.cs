using AndreasReitberger.Shared.Core.Converters;
using AndreasReitberger.Shared.Core.Extensions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
using Microsoft.Maui.Graphics;
using System.Globalization;

namespace SharedMauiCoreLibrary.Test;

public class NumericConverterTests
{
    static readonly object[] Fives = [5d, 5f, 5m, 5, 5L, (short)5, (byte)5, 5u];
    static readonly object?[] NoNumbers = [null, "5", true, DayOfWeek.Friday, 'c'];

    static object? Convert(IValueConverter converter, object? value, Type? type = null)
        => converter.Convert(value, type ?? typeof(object), null, CultureInfo.InvariantCulture);

    [TestCaseSource(nameof(Fives))]
    public void NumericConverters_AcceptEachNumericType(object value)
    {
        Assert.That(Convert(new GreaterThanConverter() { Threshold = 4 }, value), Is.EqualTo(true));
        Assert.That(Convert(new GreaterThanConverter() { Threshold = 6 }, value), Is.EqualTo(false));
        Assert.That(Convert(new NumericCalculationConverter() { Adjustment = 1.5 }, value), Is.EqualTo(6.5));
        Assert.That(new NumericCalculationConverter() { Adjustment = 1.5 }.ConvertBack(value, typeof(double), null, CultureInfo.InvariantCulture), Is.EqualTo(3.5));
        Assert.That(Convert(new DoubleValueToColorConverter(), value, typeof(Color)), Is.EqualTo(Colors.Green));
        Assert.That(Convert(new DoubleValueToIconConverter() { OnPositive = "up" }, value, typeof(string)), Is.EqualTo("up"));
    }

    [TestCaseSource(nameof(NoNumbers))]
    public void NumericConverters_IgnoreOtherTypes(object? value)
    {
        Assert.That(Convert(new GreaterThanConverter(), value), Is.EqualTo(false));
        Assert.That(Convert(new NumericCalculationConverter() { Adjustment = 1 }, value), Is.EqualTo(value));
        Assert.That(Convert(new DoubleValueToColorConverter(), value, typeof(Color)), Is.Null);
    }

    [Test]
    public void DoubleValueToColorConverter_UsesItsBindings()
    {
        DoubleValueToColorConverter converter = new() { OnZero = Colors.Black };
        converter.SetBinding(DoubleValueToColorConverter.OnNegativeProperty, new Binding(".", source: Colors.Blue));
        Assert.That(Convert(converter, -1, typeof(Color)), Is.EqualTo(Colors.Blue));
        Assert.That(Convert(converter, 0, typeof(Color)), Is.EqualTo(Colors.Black));
        Assert.That(converter.GetValue(DoubleValueToColorConverter.OnZeroProperty), Is.EqualTo(Colors.Black));
    }

    [Test]
    public void ListToStringConverter_AcceptsEachStringCollection()
    {
        ListToStringConverter converter = new() { Separator = ", " };
        Assert.That(Convert(converter, new[] { "a", "b" }), Is.EqualTo("a, b"));
        Assert.That(Convert(converter, new HashSet<string>() { "a", "b" }), Is.EqualTo("a, b"));
        Assert.That(Convert(converter, "text"), Is.EqualTo(""));
    }

    class RootProvider(object root) : IServiceProvider, IRootObjectProvider
    {
        public object RootObject => root;
        public object? GetService(Type serviceType) => serviceType == typeof(IRootObjectProvider) ? this : null;
    }

    [Test]
    public async Task ImageResource_FindsTheImageOfTheApp()
    {
        ImageSource image = new ImageResourceExtension() { Source = "Resources.test.txt" }.ProvideValue(new RootProvider(this));
        using Stream? stream = await ((StreamImageSource)image).Stream(CancellationToken.None);
        Assert.That(stream, Is.Not.Null);
    }
}
