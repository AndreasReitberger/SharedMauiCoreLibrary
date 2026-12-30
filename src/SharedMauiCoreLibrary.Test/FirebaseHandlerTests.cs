using AndreasReitberger.Shared.Core.Utilities;
using AndreasReitberger.Shared.Firebase;
using Firebase.Auth;
using Firebase.Auth.Providers;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;

namespace SharedMauiCoreLibrary.Test;

public class FirebaseHandlerTests
{
    readonly ConcurrentDictionary<string, string> stored = [];
    readonly List<string> errors = [];
    HttpListener listener = null!;
    FirebaseHandler handler = null!;
    bool failRequests;
    string? lastAuth;

    [SetUp]
    public void Setup()
    {
        int port;
        using (TcpListener probe = new(IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }
        stored.Clear();
        errors.Clear();
        failRequests = false;
        listener = new();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        _ = RespondAsync(listener);

        handler = new("example.firebaseapp.com", $"http://127.0.0.1:{port}/", "key");
        handler.ErrorEvent += (_, e) => errors.Add((e as ErrorEventArgs)?.GetException().ToString() ?? "error");
        handler.CurrentUser = CreateUser("user1", "token1");
    }

    [TearDown]
    public void TearDown() => listener.Close();

    // Stores the raw JSON of each path, like the REST API of the database
    async Task RespondAsync(HttpListener server)
    {
        try
        {
            while (true)
            {
                HttpListenerContext context = await server.GetContextAsync();
                string path = context.Request.Url!.AbsolutePath;
                lastAuth = context.Request.QueryString["auth"];
                string response = "null";
                if (failRequests)
                    context.Response.StatusCode = 500;
                else if (context.Request.HttpMethod == "PUT")
                {
                    using StreamReader reader = new(context.Request.InputStream);
                    response = await reader.ReadToEndAsync();
                    stored[path] = response;
                }
                else if (stored.TryGetValue(path, out string? value))
                    response = value;
                context.Response.Close(Encoding.UTF8.GetBytes(response), false);
            }
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { }
    }

    static UserCredential CreateUser(string uid, string token)
    {
        FirebaseAuthConfig config = new() { ApiKey = "key", AuthDomain = "example.firebaseapp.com", Providers = [new EmailProvider()] };
        // The constructor is internal
        User user = (User)Activator.CreateInstance(typeof(User), BindingFlags.Instance | BindingFlags.NonPublic, null,
            [config, new UserInfo() { Uid = uid, Email = "user@example.com" }, new FirebaseCredential() { IdToken = token, Created = DateTime.Now, ExpiresIn = 3600 }], null)!;
        return new(user, null, OperationType.SignIn);
    }

    [Test]
    public async Task AddOrUpdateAppSettings_WritesOnlyTheChangedSetting()
    {
        await handler.AddOrUpdateAppSettingsAsync("Theme", new("dark", typeof(string)));

        Assert.That(errors, Is.Empty);
        Assert.That(stored.Keys, Is.EqualTo(new[] { "/users/user1/settings/Theme/.json" }));
        Assert.That(handler.CloudSettings["Theme"].Item1, Is.EqualTo("dark"));
    }

    [Test]
    public async Task AppSettings_CanBeReadAgain()
    {
        await handler.AddOrUpdateAppSettingsDictionaryAsync(new() { ["Theme"] = new("dark", typeof(string)), ["Tax"] = new(19.5, typeof(double)) });

        var settings = await handler.GetAppSettingsConcurrentDictionaryAsync();

        Assert.That(errors, Is.Empty);
        Assert.That(settings, Has.Count.EqualTo(2));
        Assert.That(settings["Tax"], Is.EqualTo(new Tuple<object, Type>(19.5, typeof(double))));
    }

    [TestCase(null)]
    [TestCase("secret")]
    public async Task UserData_CanBeReadAgain(string? secret)
    {
        string? key = secret is null ? null : EncryptionManager.GenerateBase64Key();

        await handler.AddOrUpdateUserDataAsync(new List<string>() { "a", "b" }, "items", key: key);
        List<string>? items = await handler.GetUserDataAsync<List<string>>("items", key: key);

        Assert.That(errors, Is.Empty);
        Assert.That(items, Is.EqualTo(new[] { "a", "b" }));
        string json = stored["/users/user1/items/.json"];
        // An encrypted value must be a JSON string, otherwise the database rejects it
        Assert.That(json, key is null ? Is.EqualTo("[\"a\",\"b\"]") : Does.Match("^\"[^\"]+\"$"));
    }

    [Test]
    public async Task AppendData_KeepsTheStoredItems()
    {
        string key = EncryptionManager.GenerateBase64Key();
        await handler.AddOrUpdateUserDataAsync(new List<string>() { "a" }, "items", key: key);

        await handler.AddOrUpdateUserDataAsync(new List<string>() { "b" }, "items", appendData: true, key: key);

        Assert.That(await handler.GetUserDataAsync<List<string>>("items", key: key), Is.EquivalentTo(new[] { "a", "b" }));
    }

    [Test]
    public async Task AppendData_WritesNothingIfTheStoredItemsCannotBeRead()
    {
        stored["/users/user1/items/.json"] = "{\"not\":\"a list\"}";

        await handler.AddOrUpdateUserDataAsync(new List<string>() { "b" }, "items", appendData: true);

        Assert.That(errors, Has.Count.EqualTo(1));
        Assert.That(stored["/users/user1/items/.json"], Is.EqualTo("{\"not\":\"a list\"}"));
    }

    [Test]
    public async Task AppendDefaultData_ReadsFromTheSamePath()
    {
        stored["/shared/.json"] = "[\"a\"]";

        await handler.AddOrUpdateDefaultDataAsync(new List<string>() { "b" }, "shared", appendData: true);

        Assert.That(stored["/shared/.json"], Is.EqualTo("[\"b\",\"a\"]"));
    }

    [Test]
    public async Task FailedRequests_RaiseTheErrorEvent()
    {
        failRequests = true;

        Assert.That(await handler.GetUserDataAsync<List<string>>("items"), Is.Null);
        await handler.AddOrUpdateAppSettingsAsync("Theme", new("dark", typeof(string)));

        Assert.That(errors, Has.Count.EqualTo(2));
        Assert.That(handler.CloudSettings, Is.Empty);
    }

    [Test]
    public async Task Requests_UseTheTokenOfTheCurrentUser()
    {
        await handler.GetUserDataAsync<string>("items");
        Assert.That(lastAuth, Is.EqualTo("token1"));

        handler.CurrentUser = CreateUser("user1", "token2");
        await handler.GetUserDataAsync<string>("items");
        Assert.That(lastAuth, Is.EqualTo("token2"));
    }

    class Subscription : IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    [Test]
    public void Subscriptions_SurviveATokenRefreshButNotAnotherUser()
    {
        Subscription subscription = new();
        handler.Subscriptions.TryAdd(typeof(object), subscription);

        handler.CurrentUser = CreateUser("user1", "token2");
        Assert.That(subscription.Disposed, Is.False);

        handler.CurrentUser = CreateUser("user2", "token3");
        Assert.That(subscription.Disposed, Is.True);
        Assert.That(handler.Subscriptions, Is.Empty);
    }

    [Test]
    public void Constructors_UseTheArguments()
    {
        FirebaseAuthConfig config = new() { ApiKey = "own", AuthDomain = "own.example.com", Providers = [new EmailProvider()] };

        Assert.That(() => new FirebaseHandler("http://127.0.0.1/"), Throws.Nothing);
        Assert.That(handler.Config!.ApiKey, Is.EqualTo("key"));
        Assert.That(handler.Config.AuthDomain, Is.EqualTo("example.firebaseapp.com"));
        Assert.That(new FirebaseHandler("domain", "http://127.0.0.1/", "key", "secret", config).Config, Is.SameAs(config));
    }
}
