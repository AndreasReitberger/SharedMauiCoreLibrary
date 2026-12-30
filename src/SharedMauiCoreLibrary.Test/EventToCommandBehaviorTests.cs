using AndreasReitberger.Shared.Core.Behaviors;
using Microsoft.Maui.Controls;
using System.Globalization;

namespace SharedMauiCoreLibrary.Test;

public class EventToCommandBehaviorTests
{
    class TestView : ContentView
    {
        public event EventHandler? Plain;
        public event EventHandler<TextChangedEventArgs>? Typed;

        public void RaisePlain() => Plain?.Invoke(this, EventArgs.Empty);
        public void RaiseTyped(string text) => Typed?.Invoke(this, new(string.Empty, text));
    }

    class NewTextConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value as TextChangedEventArgs)?.NewTextValue;
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    readonly List<object?> executed = [];

    [SetUp]
    public void Setup() => executed.Clear();

    [Test]
    public void Event_ExecutesTheCommandWithTheEventArgs()
    {
        TestView view = new();
        view.Behaviors.Add(new EventToCommandBehavior() { EventName = nameof(TestView.Plain), Command = new Command<object?>(executed.Add) });

        view.RaisePlain();

        Assert.That(executed, Is.EqualTo(new object?[] { EventArgs.Empty }));
    }

    [Test]
    public void Event_UsesTheConverter()
    {
        TestView view = new();
        view.Behaviors.Add(new EventToCommandBehavior()
        {
            EventName = nameof(TestView.Typed),
            Command = new Command<object?>(executed.Add),
            Converter = new NewTextConverter(),
        });

        view.RaiseTyped("text");

        Assert.That(executed, Is.EqualTo(new object?[] { "text" }));
    }

    [Test]
    public void Event_PrefersTheCommandParameter()
    {
        TestView view = new();
        view.Behaviors.Add(new EventToCommandBehavior()
        {
            EventName = nameof(TestView.Plain),
            Command = new Command<object?>(executed.Add),
            CommandParameter = 5,
        });

        view.RaisePlain();

        Assert.That(executed, Is.EqualTo(new object?[] { 5 }));
    }

    [Test]
    public void Command_CanBeBoundToTheViewModelOfTheView()
    {
        TestView view = new();
        EventToCommandBehavior behavior = new() { EventName = nameof(TestView.Plain) };
        behavior.SetBinding(EventToCommandBehavior.CommandProperty, new Binding("."));
        view.Behaviors.Add(behavior);
        view.BindingContext = new Command<object?>(executed.Add);

        view.RaisePlain();

        Assert.That(executed, Has.Count.EqualTo(1));
    }

    [Test]
    public void Event_DoesNothingAfterTheEventChangedOrTheBehaviorWasRemoved()
    {
        TestView view = new();
        EventToCommandBehavior behavior = new() { EventName = nameof(TestView.Plain), Command = new Command<object?>(executed.Add) };
        view.Behaviors.Add(behavior);

        behavior.EventName = nameof(TestView.Typed);
        view.RaisePlain();
        Assert.That(executed, Is.Empty);

        view.RaiseTyped("text");
        view.Behaviors.Remove(behavior);
        view.RaiseTyped("text");
        Assert.That(executed, Has.Count.EqualTo(1));
    }
}
