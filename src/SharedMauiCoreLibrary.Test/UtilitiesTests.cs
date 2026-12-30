using AndreasReitberger.Shared.Core.Enums;
using AndreasReitberger.Shared.Core.Utilities;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using System.Diagnostics;

namespace SharedMauiCoreLibrary.Test;

public class UtilitiesTests
{
    class TestDispatcher : IDispatcher
    {
        public bool IsDispatchRequired => false;
        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
        public bool Dispatch(Action action)
        {
            action();
            return true;
        }
    }

    [Test]
    public async Task StopWatchHelper_StopsTheStopwatch()
    {
        Stopwatch watch = Stopwatch.StartNew();
        StopWatchHelper.Stop(new TestDispatcher(), ref watch, "Test");
        Assert.That(watch.IsRunning, Is.False);

        watch.Start();
        await StopWatchHelper.StopAsync(new TestDispatcher(), watch, "Test");
        Assert.That(watch.IsRunning, Is.False);
    }

    [Test]
    public void GetLastInnerException_ReturnsTheInnermostOne()
    {
        Exception inner = new("inner");
        Assert.That(DebugLogger.GetLastInnerException(new Exception("1", new Exception("2", inner))), Is.SameAs(inner));
        Assert.That(DebugLogger.GetLastInnerException(inner), Is.SameAs(inner));
        Assert.That(DebugLogger.GetLastInnerException(null), Is.Null);
    }

    [Test]
    public void GetDuplicatedFileName_ReturnsAFreeName()
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Assert.That(FileHelper.GetDuplicatedFileName(folder, "my_report.pdf"), Is.EqualTo("my_report.pdf"));
            File.WriteAllText(Path.Combine(folder, "my_report.pdf"), "");
            Assert.That(FileHelper.GetDuplicatedFileName(folder, "my_report.pdf"), Is.EqualTo("my_report_1.pdf"));
            File.WriteAllText(Path.Combine(folder, "my_report_1.pdf"), "");
            Assert.That(FileHelper.GetDuplicatedFileName(folder, "my_report.pdf"), Is.EqualTo("my_report_2.pdf"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void UnitFactor_OfCentiliters() => Assert.That(PhysicalUnitFactorConverter.GetUnitFactor(PhysicalUnit.cl), Is.EqualTo(10));

    [TestCase(0f, 1f, 0.5f, 255, 0, 0)]
    [TestCase(60f, 1f, 0.5f, 255, 255, 0)]
    [TestCase(120f, 1f, 0.5f, 0, 255, 0)]
    [TestCase(180f, 1f, 0.5f, 0, 255, 255)]
    [TestCase(240f, 1f, 0.5f, 0, 0, 255)]
    [TestCase(300f, 1f, 0.5f, 255, 0, 255)]
    [TestCase(0f, 0f, 1f, 255, 255, 255)]
    public void FromHsl_ReturnsTheColor(float hue, float saturation, float lighting, int red, int green, int blue)
        => Assert.That(ColorHelper.FromHsl(51, hue, saturation, lighting), Is.EqualTo(Color.FromRgba(red, green, blue, 51)));

    [Test]
    public void OverrideKeyValue_ChangesEachDictionaryWithTheKey()
    {
        ResourceDictionary child = new() { ["key"] = 1 };
        ResourceDictionary parent = new() { ["key"] = 1, ["other"] = "text" };
        parent.MergedDictionaries.Add(child);
        ResourceDictionary root = [];
        root.MergedDictionaries.Add(parent);

        AppResourceKeyManager.OverrideKeyValue(root, "key", 2);

        Assert.That(child["key"], Is.EqualTo(2));
        Assert.That(parent["key"], Is.EqualTo(2));
        Assert.That(root.ContainsKey("key"), Is.False);
        Assert.That(() => AppResourceKeyManager.OverrideKeyValue(root, "other", 2), Throws.TypeOf<ArrayTypeMismatchException>());
    }

    [Test]
    public void OverrideKeyValue_WorksWithoutMergedDictionaries()
    {
        ResourceDictionary resources = new() { ["key"] = 1 };
        AppResourceKeyManager.OverrideKeyValue(resources, "key", 2);
        AppResourceKeyManager.OverrideKeyValue(resources, "missing", 2);
        Assert.That(resources["key"], Is.EqualTo(2));
        Assert.That(resources.ContainsKey("missing"), Is.False);
    }
}
