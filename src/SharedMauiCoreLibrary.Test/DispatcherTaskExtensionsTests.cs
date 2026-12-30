using AndreasReitberger.Shared.Core.Extensions;
using Microsoft.Maui.Dispatching;

namespace SharedMauiCoreLibrary.Test;

public class DispatcherTaskExtensionsTests
{
    class TestDispatcher : IDispatcher
    {
        public int Dispatched { get; private set; }
        public bool IsDispatchRequired => true;
        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
        public bool Dispatch(Action action)
        {
            Dispatched++;
            action();
            return true;
        }
    }

    [Test]
    public async Task DispatchAsync_RunsTheFunctionOnTheDispatcher()
    {
        TestDispatcher dispatcher = new();
        bool executed = false;

        int result = await dispatcher.DispatchAsync(async () => { await Task.Yield(); return 5; }, ThreadPriority.Normal);
        await dispatcher.DispatchAsync(async () => { await Task.Yield(); executed = true; }, ThreadPriority.Normal);

        Assert.That(result, Is.EqualTo(5));
        Assert.That(executed, Is.True);
        Assert.That(dispatcher.Dispatched, Is.EqualTo(2));
    }

    [Test]
    public async Task DispatchAsync_PassesExceptionsToTheCaller()
    {
        TestDispatcher dispatcher = new();
        Exception? caught = null;

        try
        {
            await dispatcher.DispatchAsync(() => Task.FromException(new InvalidOperationException()), ThreadPriority.Normal);
        }
        catch (Exception ex)
        {
            caught = ex;
        }

        Assert.That(caught, Is.TypeOf<InvalidOperationException>());
    }
}
