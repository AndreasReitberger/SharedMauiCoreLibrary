using AndreasReitberger.Shared.Core.Licensing.Enums;
using AndreasReitberger.Shared.Core.Licensing.Envato;
using AndreasReitberger.Shared.Core.Licensing.Events;
using AndreasReitberger.Shared.Core.Licensing.Interfaces;
using AndreasReitberger.Shared.Core.Licensing.WooCommerce;
using CommunityToolkit.Mvvm.ComponentModel;
using RestSharp;
using System.Net;
using System.Text.RegularExpressions;

namespace AndreasReitberger.Shared.Core.Licensing
{
    public partial class LicenseManager : ObservableObject, ILicenseManager
    {
        #region Properties
        [ObservableProperty]
        public partial HttpClient? HttpClient { get; set; }

        [ObservableProperty]
        public partial RestClient? RestClient { get; set; }

        [ObservableProperty]
        public partial Uri? LicenseServer { get; set; }

        [ObservableProperty]
        public partial int? Port { get; set; } = null;

        [ObservableProperty]
        public partial int Timeout { get; set; } = 10000;

#nullable enable
        [ObservableProperty]
        public partial string? AccessToken { get; set; }

        [ObservableProperty]
        public partial ILicenseInfo? CurrentLicense { get; set; }
#nullable disable
        #endregion

        #region Ctor
        public LicenseManager() { }
        public LicenseManager(Uri licenseServer)
        {
            LicenseServer = licenseServer;
        }

        #endregion

        #region Methods

        public void Initialize(Uri licenseServer = null, int? port = null)
        {
            if (licenseServer != null) LicenseServer = licenseServer;
            if (port != null) Port = port;
            HttpClient = new();
            RestClientOptions options = new()
            {
                Timeout = TimeSpan.FromMilliseconds(Timeout),
                BaseUrl = LicenseServer is not null && Port is int serverPort ? new UriBuilder(LicenseServer) { Port = serverPort }.Uri : LicenseServer,
                Expect100Continue = true,
            };
            RestClient = new RestClient(httpClient: HttpClient, options: options);
        }

        public Task<ILicenseQueryResult> ActivateLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string> OnSuccess = null, Func<string> OnError = null)
            => QueryLicenseAsync(license, target, WooSoftwareLicenseAction.Activate, ["s100", "s101"], validOnSuccess: true, OnSuccess, OnError);

        public Task<ILicenseQueryResult> CheckLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string> OnSuccess = null, Func<string> OnError = null)
            => QueryLicenseAsync(license, target, WooSoftwareLicenseAction.StatusCheck, ["s205", "s215"], validOnSuccess: true, OnSuccess, OnError);

        public Task<ILicenseQueryResult> DeactivateLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string> OnSuccess = null, Func<string> OnError = null)
            => QueryLicenseAsync(license, target, WooSoftwareLicenseAction.Deactivate, ["s201"], validOnSuccess: false, OnSuccess, OnError);

        public Task<ILicenseQueryResult> DeleteLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string> OnSuccess = null, Func<string> OnError = null)
            => QueryLicenseAsync(license, target, WooSoftwareLicenseAction.DeleteKey, ["s205"], validOnSuccess: false, OnSuccess, OnError);

        public async Task<IApplicationVersionResult> GetLatestApplicationVersionAsync(ILicenseInfo license, LicenseServerTarget target, Func<string> OnSuccess = null, Func<string> OnError = null)
        {
            if (RestClient == null) Initialize();
            ApplicationVersionResult result = new() { Success = false, TimeStamp = DateTimeOffset.Now };
            if (license == null) return result;
            switch (target)
            {
                case LicenseServerTarget.WooCommerce:
                    WooCodeVersionResponse[] wooResult = await QueryLatestApplicationVersionFromWooCommerceAsync(WooSoftwareLicenseAction.CodeVersion, license).ConfigureAwait(false);
                    if (wooResult?.Length > 0 && wooResult.All(result => result.Status == "success" && result.ErrorCode == "s403" && result.VersionMessage is not null))
                    {
                        WooCodeVersionResponse res = wooResult.First();
                        result = new()
                        {
                            Success = true,
                            Message = res.VersionMessage.UpgradeNotice,
                            TimeStamp = DateTimeOffset.Now,
                            Version = res.VersionMessage.Version
                        };
                    }
                    else
                    {
                        result = new()
                        {
                            Success = false,
                            //Message = string.Join("|", wooResult?.Select(result => result.VersionMessage)),
                            TimeStamp = DateTimeOffset.Now,
                        };
                    }
                    break;
                case LicenseServerTarget.Envato:
                    throw new NotSupportedException($"The {target} doesn't support this function!");
                case LicenseServerTarget.Custom:
                default:
                    throw new NotImplementedException($"The features for {target} aren' implemented yet!");
                    //break;
            }
            if (result.Success) OnSuccess?.Invoke();
            else OnError?.Invoke();
            return result;
        }

        public async Task<IApplicationVersionResult> GetLatestApplicationVersionAsync(string productCode, LicenseServerTarget target, Func<string> OnSuccess = null, Func<string> OnError = null)
        {
            if (RestClient == null) Initialize();
            ApplicationVersionResult result = new() { Success = false, TimeStamp = DateTimeOffset.Now };
            if (string.IsNullOrEmpty(productCode)) return result;
            switch (target)
            {
                case LicenseServerTarget.WooCommerce:
                    WooCodeVersionResponse[] wooResult = await QueryLatestApplicationVersionFromWooCommerceAsync(WooSoftwareLicenseAction.CodeVersion, productCode).ConfigureAwait(false);
                    if (wooResult?.Length > 0 && wooResult.All(result => result.Status == "success" && result.ErrorCode == "s403" && result.VersionMessage is not null))
                    {
                        WooCodeVersionResponse res = wooResult.First();
                        result = new()
                        {
                            Success = true,
                            Message = res.VersionMessage.UpgradeNotice,
                            TimeStamp = DateTimeOffset.Now,
                            Version = res.VersionMessage.Version
                        };
                    }
                    else
                    {
                        result = new()
                        {
                            Success = false,
                            //Message = string.Join("|", wooResult?.Select(result => result.VersionMessage)),
                            TimeStamp = DateTimeOffset.Now,
                            Version = "0.0.0",
                        };
                    }
                    break;
                case LicenseServerTarget.Envato:
                    throw new NotSupportedException($"The {target} doesn't support this function!");
                case LicenseServerTarget.Custom:
                default:
                    throw new NotImplementedException($"The features for {target} aren' implemented yet!");
                    //break;
            }
            if (result.Success) OnSuccess?.Invoke();
            else OnError?.Invoke();
            return result;
        }

        public static bool VerifyLicenseFormat(ILicenseInfo license, string checkPattern)
        {
            if (string.IsNullOrEmpty(license?.License)) return false;
            Regex check = new(checkPattern);
            return check.IsMatch(license?.License);
        }

        #region Private
        async Task<ILicenseQueryResult> QueryLicenseAsync(
            ILicenseInfo license,
            LicenseServerTarget target,
            string action,
            string[] successCodes,
            bool validOnSuccess,
            Func<string> onSuccess,
            Func<string> onError
            )
        {
            if (RestClient == null) Initialize();
            LicenseQueryResult result = new() { TimeStamp = DateTimeOffset.Now };
            if (license == null) return result;
            if (license.Options?.VerifyLicenseFormat == true &&
                !string.IsNullOrEmpty(license.Options.LicenseCheckPattern) &&
                !VerifyLicenseFormat(license, license.Options.LicenseCheckPattern))
            {
                result.Message = "License format is invalid";
                return result;
            }
            switch (target)
            {
                case LicenseServerTarget.WooCommerce:
                    WooActivationResponse[] wooResult = await QueryWooCommerceAsync(action, license).ConfigureAwait(false);
                    result.ServerResponded = wooResult?.Length > 0;
                    if (result.ServerResponded)
                    {
                        result.Success = wooResult.All(response => response.Status == "success" && successCodes.Contains(response.ErrorCode));
                        result.Message = string.Join("|", wooResult.Select(response => response.ErrorMessage));
                    }
                    break;
                case LicenseServerTarget.Envato when action == WooSoftwareLicenseAction.StatusCheck:
                    EnvatoVerifyPurchaseCodeRespone envatoResult = await QueryEnvatoAsync(license).ConfigureAwait(false);
                    result.ServerResponded = envatoResult is not null;
                    if (result.ServerResponded)
                    {
                        string itemId = envatoResult.Item?.Id;
                        result.Success = !string.IsNullOrEmpty(itemId) && itemId == license.ProductCode;
                        if (!result.Success)
                            result.Message = $"The ItemId's don't match! Got: {itemId} Expected: {license.ProductCode}";
                    }
                    break;
                case LicenseServerTarget.Envato:
                    throw new NotSupportedException($"The {target} doesn't support this function!");
                case LicenseServerTarget.Custom:
                default:
                    throw new NotImplementedException($"The features for {target} aren't implemented yet!");
            }
            result.TimeStamp = DateTimeOffset.Now;
            if (!result.ServerResponded)
            {
                // The license may still be valid, so keep its last known state
                result.Valid = license.IsValid;
                result.Message = "The license server didn't respond";
                onError?.Invoke();
                return result;
            }
            result.Valid = result.Success && validOnSuccess;
            if (result.Success)
            {
                onSuccess?.Invoke();
                if (!validOnSuccess) CurrentLicense = null;
            }
            else onError?.Invoke();

            // Update the license
            license.IsValid = result.Valid;
            license.IsActive = result.Valid;

            OnLicenseChanged(new LicenseChangedEventArgs()
            {
                Message = result.Message,
                CheckDate = result.TimeStamp,
                Valid = result.Valid,
                LicenseKey = license.License,
            });
            return result;
        }

        async Task<string> RestApiCallAsync(
        string command,
        Method method = Method.Get,
        Dictionary<string, string> parameters = null,
        Dictionary<string, string> headers = null,
        CancellationTokenSource cts = default
        )
        {
            string result = string.Empty;
            if (cts == default)
            {
                cts = new(10000);
            }

            RestRequest request = new(command, method)
            {
                RequestFormat = DataFormat.Json
            };
            if (headers?.Count > 0)
            {
                foreach (KeyValuePair<string, string> pair in headers)
                {
                    request.AddHeader(pair.Key, pair.Value);
                }
            }
            if (parameters?.Count > 0)
            {
                foreach (KeyValuePair<string, string> pair in parameters)
                {
                    request.AddQueryParameter(pair.Key, pair.Value);
                }
            }
#if DEBUG
            Uri fullUri = RestClient.BuildUri(request);
#endif
            RestResponse respone = await RestClient.ExecuteAsync(request, cts.Token).ConfigureAwait(false);
            if (respone.StatusCode == HttpStatusCode.OK && respone.ResponseStatus == ResponseStatus.Completed)
            {
                result = respone?.Content;
            }
            return result;
        }

        #region WooCommerce
        async Task<WooActivationResponse[]> QueryWooCommerceAsync(string action, ILicenseInfo license)
        {
            try
            {
                string command = string.Empty;

                Dictionary<string, string> parameters = new() {
                    { "woo_sl_action", action },
                    { "product_unique_id", license.ProductCode },
                    { "licence_key", license.License },
                };
                if (action != WooSoftwareLicenseAction.DeleteKey)
                {
                    parameters.Add("domain", license.Domain);
                }
                string jsonResult = await RestApiCallAsync(command, Method.Get, parameters, cts: new(Timeout));
                WooActivationResponse[] result = JsonSerializer.Deserialize(jsonResult, LicenseSourceGenerationContext.Default.WooActivationResponseArray);
                return result;
            }
            catch (Exception exc)
            {
                OnError(new LicenseErrorEventArgs(exc) { });
                return null;
            }
        }
        async Task<WooCodeVersionResponse[]> QueryLatestApplicationVersionFromWooCommerceAsync(string action, ILicenseInfo license)
        {
            try
            {
                string command = string.Empty;
                Dictionary<string, string> parameters = new() {
                    { "woo_sl_action", action },
                    { "product_unique_id", license.ProductCode },
                };
                if (license?.License != null)
                {
                    parameters.Add(
                    "licence_key", license.License);
                    if (action != WooSoftwareLicenseAction.DeleteKey)
                    {
                        parameters.Add("domain", license.Domain);
                    }
                }
                string jsonResult = await RestApiCallAsync(command, Method.Get, parameters, cts: new(Timeout));

                WooCodeVersionResponse[] result = JsonSerializer.Deserialize(jsonResult, LicenseSourceGenerationContext.Default.WooCodeVersionResponseArray);
                return result;
            }
            catch (Exception exc)
            {
                OnError(new LicenseErrorEventArgs(exc) { });
                return null;
            }
        }
        async Task<WooCodeVersionResponse[]> QueryLatestApplicationVersionFromWooCommerceAsync(string action, string productCode)
        {
            try
            {
                string command = string.Empty;
                Dictionary<string, string> parameters = new()
                {
                    { "woo_sl_action", action },
                    { "product_unique_id", productCode }
                };         
                string jsonResult = await RestApiCallAsync(command, Method.Get, parameters, cts: new(Timeout));
                WooCodeVersionResponse[] result = JsonSerializer.Deserialize(jsonResult, LicenseSourceGenerationContext.Default.WooCodeVersionResponseArray);
                return result;
            }
            catch (Exception exc)
            {
                OnError(new LicenseErrorEventArgs(exc) { });
                return null;
            }
        }
        #endregion

        #region Envato
        async Task<EnvatoVerifyPurchaseCodeRespone> QueryEnvatoAsync(ILicenseInfo license)
        {
            try
            {
                string command = string.Empty;
                if (string.IsNullOrEmpty(AccessToken))
                    throw new InvalidDataException($"To query data from `Envato`, an `AccessToken` is mandatory. However this token was null or empty!");
                Dictionary<string, string> headers = new() {
                    { "Authorization", $"Bearer {AccessToken}" },
                };
                Dictionary<string, string> parameters = new() {
                    { "code", license.License },
                };
                string jsonResult = await RestApiCallAsync(command, Method.Get, parameters: parameters, headers: headers, cts: new(Timeout));

                EnvatoVerifyPurchaseCodeRespone result = JsonSerializer.Deserialize(jsonResult, LicenseSourceGenerationContext.Default.EnvatoVerifyPurchaseCodeRespone);
                return result;
            }
            catch (Exception exc)
            {
                OnError(new LicenseErrorEventArgs(exc) { });
                return null;
            }
        }
        #endregion

        #endregion

        #endregion
    }
}
