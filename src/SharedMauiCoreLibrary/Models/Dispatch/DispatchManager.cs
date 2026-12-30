using AndreasReitberger.Shared.Core.Interfaces;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace AndreasReitberger.Shared.Core.Dispatch
{
    public partial class DispatchManager : ObservableObject, IDispatchManager
    {

        #region Instance
        static IDispatchManager? _instance = null;
#if NET9_0_OR_GREATER
        static readonly Lock Lock = new();
#else
        static readonly object Lock = new();
#endif
        public static IDispatchManager Instance
        {
            get
            {
                lock (Lock)
                {
                    _instance ??= new DispatchManager();
                }
                return _instance;
            }
            set
            {
                if (_instance == value) return;
                lock (Lock)
                {
                    _instance = value;
                }
            }
        }
        #endregion

        #region Properties
        [ObservableProperty]
        public partial IDispatcher? Dispatcher { get; set; }
        #endregion

        #region Ctor
        public DispatchManager()
        {
            Dispatcher ??= DispatcherProvider.Current.GetForCurrentThread();
        }
        public DispatchManager(IDispatcher? dispatcher) : this()
        {
            Dispatcher = dispatcher ?? Dispatcher;
        }
        #endregion

        #region Methods
        // - Without any dispatcher, the action is executed directly.
        // - Each exception raises `Error`. If the caller can still receive it (direct execution or awaited), it is also thrown.

        public void Dispatch(IDispatcher? dispatcher, Action action, bool forceUiThread = false)
        {
            if (NeedsDispatch(ref dispatcher, forceUiThread))
            {
                dispatcher.Dispatch(() =>
                {
                    try
                    {
                        action.Invoke();
                    }
                    catch (Exception exc)
                    {
                        OnDispatchError(exc, true);
                    }
                });
            }
            else
            {
                Run(action);
            }
        }
        public void Dispatch(Action action, bool forceUiThread = false)
            => Dispatch(dispatcher: Dispatcher, action: action, forceUiThread: forceUiThread);

        public void Dispatch(IDispatcher? dispatcher, Func<Task> action, bool forceUiThread = false)
        {
            bool dispatch = NeedsDispatch(ref dispatcher, forceUiThread);
            if (dispatch) dispatcher!.Dispatch(RunAndForget);
            else RunAndForget();

            // Nobody awaits the task, so `Error` is the only way to report an exception
            async void RunAndForget()
            {
                try
                {
                    await action.Invoke();
                }
                catch (Exception exc)
                {
                    OnDispatchError(exc, dispatch);
                }
            }
        }
        public void Dispatch(Func<Task> action, bool forceUiThread = false)
            => Dispatch(dispatcher: Dispatcher, action: action, forceUiThread: forceUiThread);

        public Task DispatchAsync(IDispatcher? dispatcher, Action action, bool forceUiThread = false)
            => DispatchAsync(dispatcher, () =>
            {
                action.Invoke();
                return Task.CompletedTask;
            }, forceUiThread);
        public Task DispatchAsync(Action action, bool forceUiThread = false)
            => DispatchAsync(dispatcher: Dispatcher, action: action, forceUiThread: forceUiThread);

        public async Task DispatchAsync(IDispatcher? dispatcher, Func<Task> action, bool forceUiThread = false)
        {
            bool dispatch = NeedsDispatch(ref dispatcher, forceUiThread);
            try
            {
                if (dispatch) await DispatcherExtensions.DispatchAsync(dispatcher!, action);
                else await action.Invoke();
            }
            catch (Exception exc)
            {
                OnDispatchError(exc, dispatch);
                throw;
            }
        }
        public Task DispatchAsync(Func<Task> action, bool forceUiThread = false)
            => DispatchAsync(dispatcher: Dispatcher, action: action, forceUiThread: forceUiThread);

        bool NeedsDispatch([NotNullWhen(true)] ref IDispatcher? dispatcher, bool forceUiThread)
        {
            dispatcher ??= Dispatcher ?? DispatcherProvider.Current.GetForCurrentThread() ?? Application.Current?.Dispatcher;
            bool dispatch = dispatcher is not null && (dispatcher.IsDispatchRequired || forceUiThread);
#if DEBUG
            // Show when a dispatching was done or not
            Debug.WriteLine($"{nameof(DispatchManager)}: Dispatcher => '{(dispatcher is null ? "not available" : dispatch ? "dispatched" : "not dispatched")}'");
#endif
            return dispatch;
        }

        void Run(Action action)
        {
            try
            {
                action.Invoke();
            }
            catch (Exception exc)
            {
                OnDispatchError(exc, false);
                throw;
            }
        }

        void OnDispatchError(Exception exc, bool dispatched)
            => OnError(new Events.DispatchErrorEventArgs(exc) { DispatchRequired = dispatched });
        #endregion

    }
}
