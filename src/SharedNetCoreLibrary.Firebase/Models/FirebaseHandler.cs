using AndreasReitberger.Shared.Firebase.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using Firebase.Database;
using Firebase.Database.Query;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;

namespace AndreasReitberger.Shared.Firebase
{
    public partial class FirebaseHandler : IFirebaseHandler
    {
        #region Variables
        readonly string apiKey = string.Empty;
        readonly string authDomain = string.Empty;
        readonly string baseUri = string.Empty;

        protected FirebaseClient? client;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial ConcurrentDictionary<Type, IDisposable> Subscriptions { get; set; } = [];
        #endregion

        #region Constructor

        public FirebaseHandler(string uri) : base()
        {
            baseUri = uri;
        }
        public FirebaseHandler(string domain, string uri) : this(uri)
        {
            authDomain = domain;
        }
        public FirebaseHandler(string domain, string uri, string api) : this(domain, uri)
        {
            apiKey = api;
            UseDefaultConfig();
        }
        #endregion

        #region Methods

        #region Subscription
        public void Subscribe<T>(Action<Tuple<string, T>> action, string username, string password, string child = "settings")
        {
            try
            {
                // Don't sync user data for anonymous logins
                if (CurrentUser?.User is null || CurrentUser.User.IsAnonymous == true) return;
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)) return;
                // Auth must be a function, otherwise the expired token cannot be refreshed.
                Unsubscribe<T>();
                client = ConnectWithLogin(() => LoginSubscribeAndGetTokenAsync(username, password));
                IDisposable observable = client
                    .Child("users")
                    .Child(CurrentUser.User.Uid)
                    .Child(child)
                    .AsObservable<T>()
                    .Subscribe(data =>
                    {
                        try
                        {
                            action?.Invoke(new Tuple<string, T>(data.Key, data.Object));
                        }
                        catch (Exception ex)
                        {
                            OnErrorEvent(new(ex));
                            Unsubscribe<T>();
                        }
                    });
                Subscriptions.TryAdd(typeof(T), observable);
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }

        public void Unsubscribe<T>()
        {
            try
            {
                if (Subscriptions.TryRemove(typeof(T), out IDisposable? observable))
                {
                    observable.Dispose();
                }
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }

        void UnsubscribeAll()
        {
            foreach (Type type in Subscriptions.Keys)
            {
                if (Subscriptions.TryRemove(type, out IDisposable? observable))
                    observable.Dispose();
            }
        }

        public void SubscribeUserSettings(string username, string password, Func<Tuple<string, Tuple<object, Type>>, Task>? onDataChanged = null)
        {
            try
            {
                Subscribe<object>(async (p) =>
                {
                    try
                    {
                        if (p.Item2 is not JObject json || json.ToObject<Tuple<object, Type>>() is not Tuple<object, Type> data) return;
                        CloudSettings ??= [];
                        if (CloudSettings.TryGetValue(p.Item1, out Tuple<object, Type>? value) && value.Equals(data)) return;
                        CloudSettings[p.Item1] = data;
                        // Pass back the changed data package to the caller
                        if (onDataChanged is not null) await onDataChanged.Invoke(new(p.Item1, data));
                        OnUserDataChangedEvent(new()
                        {
                            User = CurrentUser,
                            SettingsKey = p.Item1,
                            ChangedSetting = data,
                        });
                    }
                    catch (Exception exc)
                    {
                        // Nobody awaits this callback, so an exception would end the process
                        OnErrorEvent(new(exc));
                    }
                }, username: username, password: password);
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }
        #endregion

        #endregion
    }
}
