

#if NET6_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Diagnostics;

namespace AndreasReitberger.Shared.Core.Utilities
{
    public partial class JsonConvertHelper
    {
        #region Converts
        /// <summary>
        /// Reads an object from a json string.
        /// Without a <paramref name="context"/>, only the types of this library and simple types are supported. The <c>JsonSerializerContext</c>
        /// has to contain <typeparamref name="T"/>, otherwise the default value is returned and <paramref name="OnError"/> is called.
        /// </summary>
        public static T? ToObject<T>(string? jsonString, T? defaultValue = default, Action<Exception>? OnError = null, JsonSerializerContext? context = null)
        {
            try
            {
                if (jsonString is null)
                    return defaultValue;
                context ??= CoreSourceGenerationContext.Default;
                // Check if it is saved as plain string. If so, just return the string
                if (typeof(T) == typeof(string) && !(jsonString.StartsWith('"') && jsonString.EndsWith('"')))
                    return (T)Convert.ChangeType(jsonString, typeof(T));
                else
                    return (T?)JsonSerializer.Deserialize(jsonString, typeof(T), context) ?? defaultValue;
            }
            catch (Exception exc)
            {
                ReportError(exc, typeof(T), OnError);
                return defaultValue;
            }
        }

#if NET6_0_OR_GREATER
        [RequiresUnreferencedCode("This function is not AOT safe. Use the `JsonSerializerContext` instead")]
        [RequiresDynamicCode("This function is not AOT safe. Use the `JsonSerializerContext` instead")]
#endif
        public static T? ToObject<T>(string? jsonString, JsonSerializerOptions? options, T? defaultValue = default, Action<Exception>? OnError = null)
        {
            try
            {
                if (jsonString is null)
                    return defaultValue;
                options ??= CoreSourceGenerationContext.Default.Options;
                // Check if it is saved as plain string. If so, just return the string
                if (typeof(T) == typeof(string) && !(jsonString.StartsWith('"') && jsonString.EndsWith('"')))
                    return (T)Convert.ChangeType(jsonString, typeof(T));
                else
                    return JsonSerializer.Deserialize<T>(jsonString, options) ?? defaultValue;
            }
            catch (Exception exc)
            {
                OnError?.Invoke(exc);
                return defaultValue;
            }
        }

        /// <summary>
        /// Writes an object to a json string.
        /// Without a <paramref name="context"/>, only the types of this library and simple types are supported. The <c>JsonSerializerContext</c>
        /// has to contain <typeparamref name="T"/>, otherwise the default value is returned and <paramref name="OnError"/> is called.
        /// </summary>
        public static string? ToSettingsString<T>(T? settingsObject, string? defaultValue = default, Action<Exception>? OnError = null, JsonSerializerContext? context = null)
        {
            try
            {
                if (settingsObject is null) return defaultValue;
                context ??= CoreSourceGenerationContext.Default;
                return JsonSerializer.Serialize(settingsObject, typeof(T), context) ?? defaultValue;
            }
            catch (Exception exc)
            {
                ReportError(exc, typeof(T), OnError);
                return defaultValue;
            }
        }

#if NET6_0_OR_GREATER
        [RequiresUnreferencedCode("This function is not AOT safe. Use the `JsonSerializerContext` instead")]
        [RequiresDynamicCode("This function is not AOT safe. Use the `JsonSerializerContext` instead")]
#endif
        public static string? ToSettingsString<T>(T? settingsObject, JsonSerializerOptions? options, string? defaultValue = default, Action<Exception>? OnError = null)
        {
            try
            {
                if (settingsObject is null) return defaultValue;
                options ??= CoreSourceGenerationContext.Default.Options;
                return JsonSerializer.Serialize(settingsObject, options) ?? defaultValue;
            }
            catch (Exception exc)
            {
                OnError?.Invoke(exc);
                return defaultValue;
            }
        }

        static void ReportError(Exception exc, Type type, Action<Exception>? onError)
        {
            if (onError is not null) onError.Invoke(exc);
            // Otherwise nobody would notice that the default value is returned
            else Trace.TraceError($"{nameof(JsonConvertHelper)}: '{type}' couldn't be converted, the default value is used. " +
                $"{exc.Message} If the type is unknown, pass a `{nameof(JsonSerializerContext)}` which contains it.");
        }
        #endregion
    }
}