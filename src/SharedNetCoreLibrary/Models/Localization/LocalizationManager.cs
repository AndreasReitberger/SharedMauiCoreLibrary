using AndreasReitberger.Shared.Core.Interfaces;
using AndreasReitberger.Shared.Core.Events;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AndreasReitberger.Shared.Core.Localization
{
    public partial class LocalizationManager : ObservableObject, ILocalizationManager
    {
        #region Instance
        static LocalizationManager? _instance = null;
        static readonly object Lock = new();
        public static LocalizationManager? Instance
        {
            get
            {
                lock (Lock)
                {
                    _instance ??= new();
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

        #region Variables
        const string _defaultCultureCode = "en-US";
        //const string _baseFlagImageUri = @"";
        #endregion

        #region Properties
        [ObservableProperty]
        public partial string BaseFlagImageUri { get; set; } = string.Empty;

        [ObservableProperty]
        public partial List<LocalizationInfo> Languages { get; set; } = [];

        [ObservableProperty]
        public partial LocalizationInfo? CurrentLanguage { get; set; } = new();

        [ObservableProperty]
        public partial CultureInfo? CurrentCulture { get; set; }
        #endregion

        #region Constructor
        public LocalizationManager() { }
        #endregion

        #region Events

        public event EventHandler? LanguageChanged;
        protected virtual void OnLanguageChanged(LanguageChangedEventArgs e)
        {
            LanguageChanged?.Invoke(this, e);
        }
        #endregion

        #region Methods
        public void InitialLanguage(string cultureCode = "")
        {
            if (string.IsNullOrEmpty(cultureCode))
            {
                cultureCode = CultureInfo.CurrentCulture.Name;
            }
            LocalizationInfo? info = GetLocalizationInfoBasedOnCode(cultureCode) ?? GetRelatedLanguage(cultureCode) ?? Languages?.FirstOrDefault();
            // Without any languages, the default culture is used
            if (info is null || info.Code != Languages?.FirstOrDefault()?.Code)
            {
                Change(info);
            }
            else
            {
                CurrentLanguage = info;
                CurrentCulture = new CultureInfo(info.Code);
            }
        }

        // For instance `de-DE` for `de-AT`. The parents respect the script, so `zh-HK` leads to `zh-TW` before `zh-CN`.
        LocalizationInfo? GetRelatedLanguage(string cultureCode)
        {
            foreach (string parent in GetCultureCodes(cultureCode))
            {
                if (Languages?.FirstOrDefault(x => GetCultureCodes(x.Code).Contains(parent)) is LocalizationInfo info)
                    return info;
            }
            return null;
        }

        // The culture and its parents, for instance `de-AT` and `de`
        static List<string> GetCultureCodes(string cultureCode)
        {
            List<string> codes = [];
            try
            {
                for (CultureInfo culture = new(cultureCode); !string.IsNullOrEmpty(culture.Name); culture = culture.Parent)
                {
                    codes.Add(culture.Name);
                }
            }
            catch (CultureNotFoundException) { }
            return codes;
        }

        public void SetLanguages(List<LocalizationInfo> languages) => Languages = languages ?? [];

        public LocalizationInfo? GetLocalizationInfoBasedOnCode(string cultureCode) => Languages?.FirstOrDefault(x => x.Code == cultureCode) ?? null;

        public Uri GetImageUri(string cultureCode)
        {
            Uri image = string.IsNullOrEmpty(BaseFlagImageUri) ?
                 new($"{cultureCode.Replace("-", "_").ToLowerInvariant()}.png", UriKind.RelativeOrAbsolute) :
                 new($"{BaseFlagImageUri}/{cultureCode.Replace("-", "_").ToLowerInvariant()}.png", UriKind.RelativeOrAbsolute);
            return image;
        }

        public static Uri GetImageUri(string baseFlagUri, string cultureCode)
        {
            Uri image = string.IsNullOrEmpty(baseFlagUri) ?
                 new($"{cultureCode.Replace("-", "_").ToLowerInvariant()}.png", UriKind.RelativeOrAbsolute) :
                 new($"{baseFlagUri}/{cultureCode.Replace("-", "_").ToLowerInvariant()}.png", UriKind.RelativeOrAbsolute);
            return image;
        }

        public void Change(LocalizationInfo? info)
        {
            CurrentLanguage = info ?? new(_defaultCultureCode);
            CurrentCulture = new CultureInfo(CurrentLanguage.Code);
            OnLanguageChanged(new()
            {
                LangaugeInfo = CurrentLanguage,
                LangaugeCode = CurrentLanguage.Code,
                Culture = CurrentCulture,
            });
        }

        public void Change(LocalizationInfo info, Action<LocalizationInfo> action)
        {
            action?.Invoke(info);
            OnLanguageChanged(new()
            {
                LangaugeInfo = info,
                LangaugeCode = info.Code,
                Culture = CurrentCulture,
            });
        }

        /// <summary>
        /// Runs the function and raises <c>LanguageChanged</c>, if it returns <c>true</c>.
        /// </summary>
        public bool Change(LocalizationInfo info, Func<LocalizationInfo, bool> function)
        {
            if (function?.Invoke(info) is not true) return false;
            OnLanguageChanged(new()
            {
                LangaugeInfo = info,
                LangaugeCode = info.Code,
                Culture = CurrentCulture,
            });
            return true;
        }
        #endregion

    }
}
