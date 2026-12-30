using AndreasReitberger.Shared.Core.Licensing;
using AndreasReitberger.Shared.Core.Licensing.Enums;
using AndreasReitberger.Shared.Core.Licensing.Interfaces;
using AndreasReitberger.Shared.Core.Utilities;
using SharedMauiCoreLibrary.Test.Utilities;
using System.Reflection;

namespace SharedMauiCoreLibrary.Test;

public class Tests
{
    readonly string licenseUri = "ar3dp.de";
    LicenseManager? manager;
    LicenseInfo? info;
    SecretAppSetting? appSecrets;

    [SetUp]
    public void Setup()
    {
        var assembly = IntrospectionExtensions.GetTypeInfo(typeof(Tests)).Assembly;
        UserSecretsManager secrets = new UserSecretsManager.UserSecretsManagerBuilder()
            .WithAppNamespace("SharedMauiCoreLibrary.Test")
            .WithCustomAssambly(assembly)
            .Build();
        appSecrets = secrets.ReadSection<SecretAppSetting>("CoreTests");

        manager = new LicenseManager.LicenseManagerConnectionBuilder()
            .WithLicenseServer(serverAddress: licenseUri, port: null, https: true)
            .Build();
        if (appSecrets == null)
            Assert.Ignore("The `secrets.json` file is missing.");
        info = new LicenseInfo.LicenseInfoBuilder()
            .WithProductIdentifier(appSecrets!.ProductCode)
            .WithLicense(appSecrets.License)
            .WithDomain(appSecrets.Domain)
            .WithOptions(new LicenseOptions()
            {
                ProductName = "3D Print Cost Calculator",
                ProductIdentifier = appSecrets.ProductCode,
                LicenseCheckPattern = "^AR-((\\w{8})-){2}(\\w{8})$",
            })
            .Build();
    }

    [Test]
    [Explicit("Requires a valid WooCommerce license and network access.")]
    public async Task TestLicenseServer()
    {
        try
        {
            if (manager is null)
                throw new ArgumentNullException(nameof(manager));
            ILicenseQueryResult result = await manager.CheckLicenseAsync(license: info, LicenseServerTarget.WooCommerce);
            Assert.That(result?.Success, Is.True);

            result = await manager.DeactivateLicenseAsync(license: info, LicenseServerTarget.WooCommerce);
            Assert.That(result?.Success, Is.True);

            result = await manager.CheckLicenseAsync(license: info, LicenseServerTarget.WooCommerce);
            Assert.That(result?.Success, Is.False);

            result = await manager.ActivateLicenseAsync(license: info, LicenseServerTarget.WooCommerce);
            Assert.That(result?.Success, Is.True);
        }
        catch (Exception ex)
        {
            Assert.Fail(ex.Message);
        }
    }

    [Test]
    [Explicit("Requires a valid Envato access token and network access.")]
    public async Task TestEnvatoLicenseCheck()
    {
        try
        {
            if (appSecrets is null)
                throw new ArgumentNullException(nameof(appSecrets));
            manager = new LicenseManager.LicenseManagerConnectionBuilder()
            .WithLicenseServer(serverAddress: "api.envato.com/v3/market/author/sale", port: null, https: true)
            .WithAccessToken(appSecrets.AccessToken)
            .Build();
            info = new LicenseInfo.LicenseInfoBuilder()
                .WithProductIdentifier(appSecrets.ItemId)
                .WithLicense(appSecrets.PurchaseCode)
                .WithOptions(new LicenseOptions()
                {
                    ProductName = "3D Print Cost Calculator",
                    ProductIdentifier = appSecrets.ItemId,
                    LicenseCheckPattern = "^(\\w{8})-((\\w{4})-){3}(\\w{12})$",
                })
                .Build();

            ILicenseQueryResult result = await manager.CheckLicenseAsync(license: info, LicenseServerTarget.Envato);
            Assert.That(result?.Success, Is.True);
        }
        catch (Exception ex)
        {
            Assert.Fail(ex.Message);
        }
    }
}
