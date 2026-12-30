using AndreasReitberger.Shared.Core.Utilities;
using System.Diagnostics;

namespace SharedMauiCoreLibrary.Test;

[NonParallelizable]
public class JsonConvertHelperTests
{
    record Unknown(int Value);

    class TestListener : TraceListener
    {
        public string Text { get; private set; } = string.Empty;
        public override void Write(string? message) => Text += message;
        public override void WriteLine(string? message) => Text += message;
    }

    [Test]
    public void MissingTypeInformation_IsTraced()
    {
        using TestListener listener = new();
        Trace.Listeners.Add(listener);
        try
        {
            Unknown fallback = new(1);
            Assert.That(JsonConvertHelper.ToObject("""{"Value":2}""", fallback), Is.SameAs(fallback));
            Assert.That(listener.Text, Does.Contain(nameof(Unknown)).And.Contain("JsonSerializerContext"));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    [Test]
    public void MissingTypeInformation_IsPassedToOnError()
    {
        Exception? error = null;
        Assert.That(JsonConvertHelper.ToSettingsString(new Unknown(1), "default", exc => error = exc), Is.EqualTo("default"));
        Assert.That(error, Is.Not.Null);
    }
}
