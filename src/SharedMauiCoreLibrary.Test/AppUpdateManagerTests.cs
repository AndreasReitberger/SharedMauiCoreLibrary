using AndreasReitberger.Shared.Core.Licensing;
using AndreasReitberger.Shared.Core.Licensing.Enums;
using AndreasReitberger.Shared.Core.Licensing.Interfaces;
using AndreasReitberger.Shared.Core.Licensing.Utilities;

namespace SharedMauiCoreLibrary.Test;

public class AppUpdateManagerTests
{
    class VersionServer : ILicenseManager
    {
        public Func<Task<IApplicationVersionResult?>> GetVersion { get; set; } = () => Task.FromResult<IApplicationVersionResult?>(null);
        public int Timeout { get; set; }
        public Uri? LicenseServer { get; set; }
        public ILicenseInfo? CurrentLicense { get; set; }
#pragma warning disable CS0067
        public event EventHandler? Error;
        public event EventHandler? LicenseChanged;
#pragma warning restore CS0067

        public Task<IApplicationVersionResult?> GetLatestApplicationVersionAsync(string productCode, LicenseServerTarget target, Func<string>? OnSuccess = null, Func<string>? OnError = null) => GetVersion();
        public Task<IApplicationVersionResult?> GetLatestApplicationVersionAsync(ILicenseInfo license, LicenseServerTarget target, Func<string>? OnSuccess = null, Func<string>? OnError = null) => GetVersion();
        public Task<ILicenseQueryResult?> CheckLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string>? OnSuccess = null, Func<string>? OnError = null) => throw new NotSupportedException();
        public Task<ILicenseQueryResult?> ActivateLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string>? OnSuccess = null, Func<string>? OnError = null) => throw new NotSupportedException();
        public Task<ILicenseQueryResult?> DeactivateLicenseAsync(ILicenseInfo license, LicenseServerTarget target, Func<string>? OnSuccess = null, Func<string>? OnError = null) => throw new NotSupportedException();
    }

    class TestUpdateManager(ILicenseManager manager, bool supported = true) : AppUpdateManager(null!, manager)
    {
        protected override bool IsPlatformSupported => supported;
        protected override Version CurrentVersion => new(1, 2);
    }

    readonly List<string> events = [];
    readonly VersionServer server = new();

    TestUpdateManager CreateManager(bool supported = true)
    {
        events.Clear();
        TestUpdateManager manager = new(server, supported);
        manager.UpdateAvailable += (_, e) => events.Add($"update {e.LatestVersion}");
        manager.NoUpdateAvailable += (_, _) => events.Add("none");
        manager.Error += (_, _) => events.Add("error");
        manager.ClientIncompatibleWithNewVersion += (_, _) => events.Add("incompatible");
        return manager;
    }

    static Task<IApplicationVersionResult?> Result(string version, bool success = true)
        => Task.FromResult<IApplicationVersionResult?>(new ApplicationVersionResult() { Success = success, Version = version });

    [TestCase("1.3.0", true, true, "update 1.3.0")]
    [TestCase("1.2.0", true, false, "none")]
    [TestCase("1.1", true, false, "none")]
    [TestCase("beta", true, false, "error")]
    [TestCase("0.0.0", false, false, "error")]
    public async Task Check_RaisesTheMatchingEvent(string version, bool success, bool expected, string expectedEvent)
    {
        server.GetVersion = () => Result(version, success);
        TestUpdateManager manager = CreateManager();

        bool available = await manager.CheckForUpdateAsync("product");

        Assert.That(available, Is.EqualTo(expected));
        Assert.That(events, Is.EqualTo(new[] { expectedEvent }));
        Assert.That(manager.IsCheckingForUpdates, Is.False);
    }

    [Test]
    public async Task Check_CanBeRepeatedAfterAnException()
    {
        TestUpdateManager manager = CreateManager();
        server.GetVersion = () => throw new InvalidOperationException();
        await manager.CheckForUpdateAsync("product");
        server.GetVersion = () => Result("1.3.0");

        Assert.That(await manager.CheckForUpdateAsync("product"), Is.True);
        Assert.That(events, Is.EqualTo(new[] { "error", "update 1.3.0" }));
    }

    [Test]
    public async Task Check_DoesNotBlockOnOtherPlatforms()
    {
        TestUpdateManager manager = CreateManager(supported: false);

        await manager.CheckForUpdateAsync("product");
        await manager.CheckForUpdateAsync("product");

        Assert.That(manager.IsCheckingForUpdates, Is.False);
        Assert.That(events, Is.EqualTo(new[] { "incompatible", "incompatible" }));
    }
}
