using AndreasReitberger.Shared.Core.Licensing.Interfaces;
using AndreasReitberger.Shared.Core.Update;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AndreasReitberger.Shared.Core.Licensing.Utilities
{
    public partial class AppUpdateManager : UpdateManager, IAppUpdateManager
    {
        #region Properties

        [ObservableProperty]
        public partial IDispatcher? Dispatcher { get; set; }

        [ObservableProperty]
        public partial ILicenseManager? LicenseManager { get; set; }

        #endregion

        #region Ctor
        public AppUpdateManager(ILicenseManager manager) : base()
        {
            Dispatcher ??= Application.Current?.Dispatcher;
            LicenseManager = manager;
        }
        public AppUpdateManager(IDispatcher dispatcher, ILicenseManager manager) : base()
        {
            Dispatcher = dispatcher;
            LicenseManager = manager;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Checks the license server for a newer version. Raises <c>UpdateAvailable</c>, <c>NoUpdateAvailable</c> or,
        /// if the version couldn't be determined, <c>Error</c>.
        /// </summary>
        /// <returns>True if a newer version is available</returns>
        public override async Task<bool> CheckForUpdateAsync(string productCode, string? domain = null)
        {
            if (LicenseManager is null || !IsPlatformSupported)
            {
                OnClientIncompatibleWithNewVersion();
                return false;
            }
            if (IsCheckingForUpdates) return false;
            IsCheckingForUpdates = true;
            try
            {
                IApplicationVersionResult? result = await LicenseManager
                    .GetLatestApplicationVersionAsync(productCode: productCode, target: Enums.LicenseServerTarget.WooCommerce, null, null)
                    .ConfigureAwait(false);
                if (result?.Success is not true || !Version.TryParse(result.Version, out Version? latestVersion))
                {
                    OnError();
                    return false;
                }
                if (Normalize(latestVersion) > Normalize(CurrentVersion))
                {
                    OnUpdateAvailable(new() { LatestVersion = latestVersion });
                    return true;
                }
                OnNoUpdateAvailable();
                return false;
            }
            catch (Exception)
            {
                OnError();
                return false;
            }
            finally
            {
                IsCheckingForUpdates = false;
            }
        }

        // The stores update the app on the other platforms
        protected virtual bool IsPlatformSupported => DeviceInfo.Platform == DevicePlatform.WinUI || DeviceInfo.Platform == DevicePlatform.MacCatalyst;

        protected virtual Version CurrentVersion => AppInfo.Version;

        // Missing parts are -1, so `1.2` would be lower than `1.2.0`
        static Version Normalize(Version version) => new(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
        #endregion
    }
}
