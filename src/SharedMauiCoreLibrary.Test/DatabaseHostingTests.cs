using AndreasReitberger.Shared.Core.Database.Hosting;
using AndreasReitberger.Shared.Core.Database.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

namespace SharedMauiCoreLibrary.Test;

public class DatabaseHostingTests
{
    [Test]
    public void DatabaseServices_AreRegistered()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder(useDefaults: false)
            .WithSqlDatabase("Server=test")
            .WithLocalSQLiteDatabase("test.db", "passphrase");
        using ServiceProvider provider = builder.Services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<ISqlDatabaseService>(), Is.Not.Null);
        ISqliteDatabaseService sqlite = provider.GetRequiredService<ISqliteDatabaseService>();
        Assert.That(sqlite.DatabasePath, Is.EqualTo("test.db"));
        Assert.That(sqlite.Passphrase, Is.EqualTo("passphrase"));
    }
}
