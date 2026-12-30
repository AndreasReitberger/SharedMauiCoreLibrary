namespace AndreasReitberger.Shared.Core.Extensions
{
    // Source: https://github.com/microsoft/Windows-task-snippets/blob/master/tasks/UI-thread-task-await-from-background-thread.md
    // Modifed: Yes
    // - Updated to work on .NET MAUI
    // The `priority` has no effect, because the dispatchers of .NET MAUI don't support it
    public static class DispatcherTaskExtensions
    {
        public static Task<T> RunTaskAsync<T>(this Dispatcher dispatcher,
            Func<Task<T>> func, ThreadPriority priority = ThreadPriority.Normal)
            => DispatcherExtensions.DispatchAsync(dispatcher, func);

        public static Task RunTaskAsync(this Dispatcher dispatcher,
            Func<Task> func, ThreadPriority priority = ThreadPriority.Normal)
            => DispatcherExtensions.DispatchAsync(dispatcher, func);

        public static Task<T> DispatchAsync<T>(this IDispatcher dispatcher,
            Func<Task<T>> func, ThreadPriority priority = ThreadPriority.Normal)
            => DispatcherExtensions.DispatchAsync(dispatcher, func);

        public static Task DispatchAsync(this IDispatcher dispatcher,
            Func<Task> func, ThreadPriority priority = ThreadPriority.Normal)
            => DispatcherExtensions.DispatchAsync(dispatcher, func);
    }
}
