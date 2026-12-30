namespace AndreasReitberger.Shared.Core.Utilities
{
    public class AppResourceKeyManager
    {
        public static void OverrideKeyValue<T>(ResourceDictionary resources, string key, T newValue)
        {
            foreach (ResourceDictionary mergedDict in resources.MergedDictionaries)
            {
                OverrideKeyValue(mergedDict, key, newValue);
            }
            // `TryGetValue` also searches the merged dictionaries. A copy of their value here would hide later changes of them.
            if (!resources.TryGetValue(key, out object currentValue) ||
                (!resources.ContainsKey(key) && resources.MergedDictionaries.Any(dict => dict.TryGetValue(key, out _))))
            {
                return;
            }
            // Check if type matches
            if (currentValue is not T)
            {
                throw new ArrayTypeMismatchException($"The value for the key '{key}' doesn't match the type of the current value.");
            }
            resources[key] = newValue;
        }
    }
}
