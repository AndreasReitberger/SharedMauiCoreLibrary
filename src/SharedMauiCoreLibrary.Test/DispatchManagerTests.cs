using AndreasReitberger.Shared.Core.Dispatch;
using AndreasReitberger.Shared.Core.Events;
using Microsoft.Maui.Dispatching;

namespace SharedMauiCoreLibrary.Test;

public class DispatchManagerTests
{
    class TestDispatcher : IDispatcher
    {
        public int Dispatched { get; private set; }
        public bool IsDispatchRequired { get; set; } = true;
        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
        public bool Dispatch(Action action)
        {
            Dispatched++;
            action();
            return true;
        }
    }

    readonly List<DispatchErrorEventArgs> errors = [];

    DispatchManager CreateManager(IDispatcher? dispatcher)
    {
        errors.Clear();
        DispatchManager manager = new(dispatcher);
        manager.Error += (_, e) => errors.Add((DispatchErrorEventArgs)e);
        return manager;
    }

    static async Task<Exception?> CatchAsync(Func<Task> action)
    {
        try { await action(); return null; }
        catch (Exception ex) { return ex; }
    }

    [Test]
    public async Task WithoutDispatcher_ActionsAreExecuted()
    {
        DispatchManager manager = CreateManager(null);
        int executed = 0;

        manager.Dispatch(() => { executed++; });
        manager.Dispatch(() => { executed++; return Task.CompletedTask; });
        await manager.DispatchAsync(() => { executed++; });
        await manager.DispatchAsync(async () => { await Task.Yield(); executed++; });

        Assert.That(executed, Is.EqualTo(4));
    }

    [TestCase(true, false, 1)]
    [TestCase(false, true, 1)]
    [TestCase(false, false, 0)]
    public async Task UsesTheDispatcherOnlyIfNeeded(bool required, bool force, int dispatched)
    {
        TestDispatcher dispatcher = new() { IsDispatchRequired = required };
        DispatchManager manager = CreateManager(null);
        bool executed = false;

        await manager.DispatchAsync(dispatcher, async () => { await Task.Yield(); executed = true; }, force);

        Assert.That(executed, Is.True);
        Assert.That(dispatcher.Dispatched, Is.EqualTo(dispatched));
    }

    [Test]
    public void UsesTheOwnDispatcherIfNoneIsPassed()
    {
        TestDispatcher dispatcher = new();
        CreateManager(dispatcher).Dispatch(null, () => { });
        Assert.That(dispatcher.Dispatched, Is.EqualTo(1));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DispatchAsync_RaisesErrorAndThrows(bool required)
    {
        DispatchManager manager = CreateManager(new TestDispatcher() { IsDispatchRequired = required });

        Exception? fromAction = await CatchAsync(() => manager.DispatchAsync((Action)(() => throw new InvalidOperationException())));
        Exception? fromTask = await CatchAsync(() => manager.DispatchAsync(async () => { await Task.Yield(); throw new InvalidOperationException(); }));

        Assert.That(fromAction, Is.TypeOf<InvalidOperationException>());
        Assert.That(fromTask, Is.TypeOf<InvalidOperationException>());
        Assert.That(errors.Select(e => e.DispatchRequired), Is.EqualTo(new[] { required, required }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Dispatch_RaisesErrorForAFailedTask(bool required)
    {
        DispatchManager manager = CreateManager(new TestDispatcher() { IsDispatchRequired = required });
        TaskCompletionSource error = new();
        manager.Error += (_, _) => error.SetResult();

        manager.Dispatch(async () => { await Task.Yield(); throw new InvalidOperationException(); });

        await error.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(errors, Has.Count.EqualTo(1));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Dispatch_ThrowsOnlyIfExecutedDirectly(bool required)
    {
        DispatchManager manager = CreateManager(new TestDispatcher() { IsDispatchRequired = required });

        Exception? exception = await CatchAsync(() => { manager.Dispatch((Action)(() => throw new InvalidOperationException())); return Task.CompletedTask; });

        Assert.That(exception, required ? Is.Null : Is.TypeOf<InvalidOperationException>());
        Assert.That(errors, Has.Count.EqualTo(1));
    }
}
