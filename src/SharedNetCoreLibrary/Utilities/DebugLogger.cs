using System.Diagnostics;

namespace AndreasReitberger.Shared.Core.Utilities
{
    public static class DebugLogger
    {
        /// <summary>
        /// A simple log method to write information to the debug console with a timestamp.
        /// </summary>
        /// <param name="message">The message which should be logged</param>
        /// <param name="releaseAction">If not DEBUG, instead of writing to the console, the passed action will be invoked.</param>
        public static void Log(string message, Action? releaseAction = null)
        {
#if DEBUG
            Debug.WriteLine($"{DateTime.Now}: {message}");
#else        
            releaseAction?.Invoke();
#endif
        }

        /// <summary>
        /// Gets the innermost exception, or the exception itself if there is no inner one.
        /// </summary>
        public static Exception? GetLastInnerException(Exception? exception)
        {
            while (exception?.InnerException is Exception innerException)
            {
                exception = innerException;
            }
            return exception;
        }
    }
}
