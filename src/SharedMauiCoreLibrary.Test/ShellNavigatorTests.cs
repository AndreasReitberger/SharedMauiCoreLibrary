using AndreasReitberger.Shared.Core.NavigationManager;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;

namespace SharedMauiCoreLibrary.Test;

[NonParallelizable]
public class ShellNavigatorTests
{
    class TestDispatcher : IDispatcher
    {
        public bool IsDispatching { get; private set; }
        public bool IsDispatchRequired => !IsDispatching;
        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
        public bool Dispatch(Action action)
        {
            IsDispatching = true;
            action();
            IsDispatching = false;
            return true;
        }
    }

    class TestProvider(IDispatcher dispatcher) : IDispatcherProvider
    {
        public IDispatcher? GetForCurrentThread() => dispatcher;
    }

    class TestShell : Shell
    {
        public TestShell()
        {
            Items.Add(new ShellContent() { Route = "first", Content = new ContentPage() });
            Items.Add(new ShellContent() { Route = "second", Content = new ContentPage() });
        }
    }

    TestDispatcher dispatcher = new();
    TestApplication app = null!;

    [SetUp]
    public void Setup()
    {
        dispatcher = new();
        DispatcherProvider.SetCurrent(new TestProvider(dispatcher));
        app = new TestApplication();
        Application.Current = app;
    }

    [TearDown]
    public void TearDown()
    {
        Application.Current = null;
        DispatcherProvider.SetCurrent(null);
    }

    void SetShell(Shell shell)
    {
        if (app.Windows.Count > 0)
        {
            app.Windows[0].Page = shell;
            return;
        }
        app.OpenedShell = shell;
        ((IApplication)app).CreateWindow(null);
    }

    class TestApplication : Application
    {
        public Shell? OpenedShell { get; set; }
        protected override Window CreateWindow(IActivationState? activationState) => new(OpenedShell!);
    }

    [Test]
    public async Task Navigated_FollowsTheReplacedShell()
    {
        TestShell first = new();
        TestShell second = new();
        SetShell(first);
        ShellNavigator navigator = new(dispatcher);
        List<string?> targets = [];
        navigator.NavigationDone += (_, e) => targets.Add(e.NavigatedTo?.OriginalString);

        await first.GoToAsync("//second", false);
        Assert.That(targets, Is.EqualTo(new[] { "//second" }));

        SetShell(second);
        navigator.SubscribeNavigated();
        targets.Clear();
        await first.GoToAsync("//first", false);
        Assert.That(targets, Is.Empty, "The replaced shell is still subscribed");
        await second.GoToAsync("//second", false);
        Assert.That(targets, Has.Count.EqualTo(1));

        navigator.UnsubscribeNavigated();
        await second.GoToAsync("//first", false);
        Assert.That(targets, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task GoTo_ChangesTheFlyoutOnTheDispatcher()
    {
        TestShell shell = new() { FlyoutIsPresented = true };
        SetShell(shell);
        ShellNavigator navigator = new(dispatcher);
        bool? dispatched = null;
        shell.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Shell.FlyoutIsPresented)) dispatched ??= dispatcher.IsDispatching;
        };

        Exception? error = null;
        navigator.NavigationError += (_, e) => error = e.Exception;

        bool succeeded = await navigator.GoToRootAsync("second", flyoutIsPresented: false, animate: false);

        Assert.That(error, Is.Null);
        Assert.That(succeeded, Is.True);
        Assert.That(shell.FlyoutIsPresented, Is.False);
        Assert.That(dispatched, Is.True);
    }
}
