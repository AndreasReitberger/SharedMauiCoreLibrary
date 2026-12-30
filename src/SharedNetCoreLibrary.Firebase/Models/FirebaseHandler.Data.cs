using AndreasReitberger.Shared.Core.Utilities;
using CommunityToolkit.Mvvm.ComponentModel;
using Firebase.Database.Query;
using Newtonsoft.Json;
using System.Collections;
using System.Collections.Concurrent;

namespace AndreasReitberger.Shared.Firebase
{
    public partial class FirebaseHandler : ObservableObject
    {
        #region Settings Sync
        public async Task<T?> GetDataAsync<T>(string child)
        {
            try
            {
                // Don't read data if logged out
                if (CurrentUser is null) return default;
                return await ReadAsync<T>(GetClient().Child(child));
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
            return default;
        }
        #endregion

        #region DataOperations
        public async Task<bool> AddOrUpdateAppSettingsDictionaryAsync(Dictionary<string, Tuple<object, Type>> settings, string child = "settings")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return false;
                await GetUserQuery(child).PutAsync(settings);
                return true;
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
            return false;
        }
        public Task AddOrUpdateAppSettingsAsync(Tuple<string, Tuple<object, Type>> settings, string child = "settings")
            => AddOrUpdateAppSettingsAsync(settingsKey: settings.Item1, settings: settings.Item2, child: child);
        public async Task AddOrUpdateAppSettingsAsync(string settingsKey, Tuple<object, Type> settings, string child = "settings")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser.User?.IsAnonymous == true) return;
                // Write only this setting, so that the others can't get lost
                await GetUserQuery(child).Child(settingsKey).PutAsync(settings);
                CloudSettings ??= [];
                CloudSettings[settingsKey] = settings;
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }
        public async Task AddOrUpdateAppSettingsConcurrentDictionaryAsync(ConcurrentDictionary<string, Tuple<object, Type>> settings, string child = "settings")
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser?.User?.IsAnonymous == true) return;
                await GetUserQuery(child).PutAsync(settings);
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }
        public async Task AddOrUpdateUserDataAsync<T>(T data, string? child = null, bool appendData = false, string? key = null)
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser.User?.IsAnonymous == true) return;
                ChildQuery query = GetUserQuery(child);
                // If the current data can't be read, this throws and nothing is overwritten
                if (appendData)
                    Append(data, await ReadAsync<T>(query, key));
                if (EnableEncryption && key is not null)
                {
                    string encrypted = EncryptionManager.EncryptStringToBase64String(JsonConvert.SerializeObject(data), key);
                    // A plain string is sent as it is, so it must be converted to JSON
                    await query.PutAsync(JsonConvert.SerializeObject(encrypted));
                }
                else
                    await query.PutAsync<T>(data);
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }
        public async Task AddOrUpdateDefaultDataAsync<T>(T data, string child, bool appendData = false)
        {
            try
            {
                // Don't sync user data if logged out
                if (CurrentUser is null) return;
                ChildQuery query = GetClient().Child(child);
                if (appendData)
                    Append(data, await ReadAsync<T>(query));
                await query.PutAsync<T>(data);
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
        }
        public async Task<Dictionary<string, Tuple<object, Type>>> GetAppSettingsDictionaryAsync(string child = "settings")
            => await GetUserDataAsync<Dictionary<string, Tuple<object, Type>>>(child) ?? [];
        public async Task<ConcurrentDictionary<string, Tuple<object, Type>>> GetAppSettingsConcurrentDictionaryAsync(string child = "settings")
            => await GetUserDataAsync<ConcurrentDictionary<string, Tuple<object, Type>>>(child) ?? [];
        public async Task<T?> GetUserDataAsync<T>(string? child = null, string userPath = "users", string? key = null)
        {
            try
            {
                // Don't sync user data if logged out or for anonymous logins
                if (CurrentUser is null || CurrentUser.User?.IsAnonymous == true) return default;
                return await ReadAsync<T>(GetUserQuery(child, userPath), key);
            }
            catch (Exception exc)
            {
                OnErrorEvent(new(exc));
            }
            return default;
        }
        public Task<T?> GetDefaultDataAsync<T>(string child) => GetDataAsync<T>(child);
        #endregion

        #region Private
        ChildQuery GetUserQuery(string? child = null, string userPath = "users")
        {
            ChildQuery query = GetClient().Child(userPath).Child(CurrentUser?.User.Uid);
            return child is null ? query : query.Child(child);
        }

        async Task<T?> ReadAsync<T>(ChildQuery query, string? key = null)
        {
            string? json = await query.OnceAsJsonAsync();
            if (EnableEncryption && key is not null)
                json = EncryptionManager.DecryptStringFromBase64String(FromJson<string>(json), key);
            return FromJson<T>(json);
        }

        static void Append<T>(T data, T? currentData)
        {
            if (data is not IList target || currentData is not IList current) return;
            foreach (object? element in current)
            {
                if (!target.Contains(element))
                    target.Add(element);
            }
        }

        // `FirebaseDatabase.net` writes the data with `Newtonsoft.Json`, so it must be read the same way
        internal static T? FromJson<T>(string? json) => string.IsNullOrEmpty(json) ? default : JsonConvert.DeserializeObject<T>(json!);
        #endregion

    }
}
