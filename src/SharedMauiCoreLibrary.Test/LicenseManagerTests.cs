using AndreasReitberger.Shared.Core.Licensing;
using AndreasReitberger.Shared.Core.Licensing.Enums;
using AndreasReitberger.Shared.Core.Licensing.Interfaces;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SharedMauiCoreLibrary.Test;

public class LicenseManagerTests
{
    const string Activated = """[{"status":"success","status_code":"s100","message":"Activated"}]""";
    const string Rejected = """[{"status":"error","status_code":"e002","message":"Invalid key"}]""";

    HttpListener listener = null!;
    int port;
    string response = string.Empty;
    int requests;

    [SetUp]
    public void Setup()
    {
        using (TcpListener probe = new(IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }
        requests = 0;
        listener = new();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        _ = RespondAsync(listener);
    }

    [TearDown]
    public void TearDown() => listener.Close();

    async Task RespondAsync(HttpListener server)
    {
        try
        {
            while (true)
            {
                HttpListenerContext context = await server.GetContextAsync();
                requests++;
                context.Response.ContentType = "application/json";
                context.Response.Close(Encoding.UTF8.GetBytes(response), false);
            }
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { }
    }

    LicenseManager CreateManager() => new LicenseManager.LicenseManagerConnectionBuilder()
        .WithLicenseServer("127.0.0.1", port)
        .Build();

    static LicenseInfo CreateLicense(string key = "AR-12345678-12345678-12345678") => new()
    {
        License = key,
        ProductCode = "product",
        Domain = "device",
        Options = new LicenseOptions() { VerifyLicenseFormat = true, LicenseCheckPattern = "^AR-((\\w{8})-){2}(\\w{8})$" },
    };

    [Test]
    public async Task Activate_AcceptsAKeyWithTheRightFormat()
    {
        response = Activated;
        LicenseInfo license = CreateLicense();

        ILicenseQueryResult result = await CreateManager().ActivateLicenseAsync(license, LicenseServerTarget.WooCommerce);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Valid, Is.True);
        Assert.That(license.IsValid, Is.True);
        Assert.That(requests, Is.EqualTo(1));
    }

    [Test]
    public async Task Activate_RejectsAKeyWithTheWrongFormatWithoutARequest()
    {
        ILicenseQueryResult result = await CreateManager().ActivateLicenseAsync(CreateLicense("wrong"), LicenseServerTarget.WooCommerce);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("License format is invalid"));
        Assert.That(requests, Is.Zero);
    }

    [Test]
    public async Task Check_InvalidatesALicenseTheServerRejects()
    {
        response = Rejected;
        LicenseInfo license = CreateLicense();
        license.IsValid = true;

        ILicenseQueryResult result = await CreateManager().CheckLicenseAsync(license, LicenseServerTarget.WooCommerce);

        Assert.That(result.ServerResponded, Is.True);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("Invalid key"));
        Assert.That(license.IsValid, Is.False);
    }

    [TestCase("[]")]
    [TestCase("")]
    [TestCase("<html></html>")]
    public async Task Check_DoesNotAcceptAnUnusableResponse(string content)
    {
        response = content;
        LicenseInfo license = CreateLicense();

        ILicenseQueryResult result = await CreateManager().CheckLicenseAsync(license, LicenseServerTarget.WooCommerce);

        Assert.That(result.ServerResponded, Is.False);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Valid, Is.False);
        Assert.That(license.IsValid, Is.False);
    }

    [Test]
    public async Task Check_KeepsTheLicenseIfTheServerIsNotReachable()
    {
        listener.Close();
        LicenseInfo license = CreateLicense();
        license.IsValid = true;
        LicenseManager manager = CreateManager();
        bool changed = false;
        manager.LicenseChanged += (_, _) => changed = true;

        ILicenseQueryResult result = await manager.CheckLicenseAsync(license, LicenseServerTarget.WooCommerce);

        Assert.That(result.ServerResponded, Is.False);
        Assert.That(result.Success, Is.False);
        Assert.That(result.Valid, Is.True);
        Assert.That(license.IsValid, Is.True);
        Assert.That(changed, Is.False);
    }

    [Test]
    public async Task Deactivate_InvalidatesTheLicense()
    {
        response = """[{"status":"success","status_code":"s201","message":"Deactivated"}]""";
        LicenseInfo license = CreateLicense();
        license.IsValid = true;
        LicenseManager manager = CreateManager();
        manager.CurrentLicense = license;

        ILicenseQueryResult result = await manager.DeactivateLicenseAsync(license, LicenseServerTarget.WooCommerce);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Valid, Is.False);
        Assert.That(license.IsValid, Is.False);
        Assert.That(manager.CurrentLicense, Is.Null);
    }

    [Test]
    public async Task GetLatestApplicationVersion_HandlesAnEmptyResponse()
    {
        response = "[]";

        IApplicationVersionResult result = await CreateManager().GetLatestApplicationVersionAsync("product", LicenseServerTarget.WooCommerce);

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void Initialize_UsesThePortAndKeepsThePath()
    {
        LicenseManager manager = new LicenseManager.LicenseManagerConnectionBuilder()
            .WithLicenseServer("example.com/api", 8443, https: true)
            .Build();

        Assert.That(manager.RestClient!.Options.BaseUrl, Is.EqualTo(new Uri("https://example.com:8443/api")));
    }
}
