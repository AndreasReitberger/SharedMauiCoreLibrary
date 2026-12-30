using AndreasReitberger.Shared.Core.Database.Service;
using SQLite;

namespace SharedMauiCoreLibrary.Test;

public class SqliteDatabaseServiceTests
{
    const string Password = "old password";
    string folder = string.Empty;
    string databasePath = string.Empty;

    [SetUp]
    public void Setup()
    {
        folder = Directory.CreateTempSubdirectory().FullName;
        databasePath = Path.Combine(folder, "test.db");
    }

    [TearDown]
    public void TearDown() => Directory.Delete(folder, true);

    async Task<SqliteDatabaseService> CreateDatabaseAsync(string? passphrase, int items = 1)
    {
        SqliteDatabaseService service = new(databasePath) { Passphrase = passphrase };
        await service.ConnectAsync();
        await service.CreateTableAsync<ToDoItem>();
        for (int i = 0; i < items; i++)
            await service.InsertWithChildrenAsync(new ToDoItem() { Name = "Test" });
        return service;
    }

    static async Task<int> CountAsync(string path, string? passphrase)
    {
        using SqliteDatabaseService service = new(path) { Passphrase = passphrase };
        await service.ConnectAsync();
        return (await service.GetAllWithChildrenAsync<ToDoItem>())!.Count;
    }

    static async Task<Exception?> CatchAsync(Func<Task> action)
    {
        try { await action(); return null; }
        catch (Exception ex) { return ex; }
    }

    [TestCase("new password", true)]
    [TestCase("it's \"new\"; --", true)]
    [TestCase("new password", false)]
    [TestCase("it's \"new\"; --", false)]
    public async Task Rekey_ChangesThePassphrase(string newPassword, bool async)
    {
        using (SqliteDatabaseService service = await CreateDatabaseAsync(Password))
        {
            if (async) await service.RekeyDatabaseAsync(newPassword);
            else service.RekeyDatabase(newPassword);

            Assert.That(service.Passphrase, Is.EqualTo(newPassword));
            await service.ConnectAsync();
            Assert.That(await service.GetAllWithChildrenAsync<ToDoItem>(), Has.Count.EqualTo(1));
        }

        Assert.That(await CountAsync(databasePath, newPassword), Is.EqualTo(1));
        Assert.That(await CatchAsync(() => CountAsync(databasePath, Password)), Is.TypeOf<SQLiteException>());
    }

    [Test]
    public async Task Rekey_RejectsUnencryptedDatabasesAndEmptyPasswords()
    {
        using SqliteDatabaseService service = await CreateDatabaseAsync(null);
        Assert.That(await CatchAsync(() => service.RekeyDatabaseAsync("new")), Is.TypeOf<InvalidOperationException>());
        Assert.That(await CatchAsync(() => service.RekeyDatabaseAsync("")), Is.TypeOf<ArgumentException>());
    }

    [TestCase(null)]
    [TestCase(Password)]
    [TestCase("it's")]
    public async Task Backup_WritesAReadableCopyAndReplacesTheOldOne(string? passphrase)
    {
        string backup = Path.Combine(folder, "backup's.db");
        using SqliteDatabaseService service = await CreateDatabaseAsync(passphrase);

        await service.BackupDatabaseAsync(folder, "backup's.db");
        Assert.That(await CountAsync(backup, passphrase), Is.EqualTo(1));

        await service.InsertWithChildrenAsync(new ToDoItem());
        await service.BackupDatabaseAsync(folder, "backup's.db");
        Assert.That(await CountAsync(backup, passphrase), Is.EqualTo(2));
        Assert.That(Directory.GetFiles(folder, "*.tmp"), Is.Empty);

        if (passphrase is not null)
            Assert.That(await CatchAsync(() => CountAsync(backup, null)), Is.TypeOf<SQLiteException>());
    }

    [Test]
    public async Task Backup_AfterRekeyHasTheNewPassphrase()
    {
        using SqliteDatabaseService service = await CreateDatabaseAsync(Password);
        await service.RekeyDatabaseAsync("new");
        await service.BackupDatabaseAsync(folder, "backup.db");
        Assert.That(await CountAsync(Path.Combine(folder, "backup.db"), "new"), Is.EqualTo(1));
    }

    [Test]
    public async Task Backup_StillSupportsAFilePathWithTheSchemaName()
    {
        string backup = Path.Combine(folder, "backup.db");
        using SqliteDatabaseService service = await CreateDatabaseAsync(Password);
        await service.BackupDatabaseAsync(backup, "main");
        Assert.That(await CountAsync(backup, Password), Is.EqualTo(1));
    }

    [Test]
    public async Task Backup_NeverReplacesTheConnectedDatabase()
    {
        using SqliteDatabaseService service = await CreateDatabaseAsync(Password);
        Assert.That(await CatchAsync(() => service.BackupDatabaseAsync(folder, "test.db")), Is.TypeOf<ArgumentException>());
        Assert.That(await service.GetAllWithChildrenAsync<ToDoItem>(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task TryDropTable_ReturnsTrueForADroppedTable()
    {
        using SqliteDatabaseService service = await CreateDatabaseAsync(null);
        Assert.That(await service.TryDropTableAsync<ToDoItem>(), Is.True);
        Assert.That(await CatchAsync(() => service.GetAllWithChildrenAsync<ToDoItem>()), Is.TypeOf<SQLiteException>());
    }

    [Test]
    public async Task Dispose_ClosesTheConnection()
    {
        SqliteDatabaseService service = await CreateDatabaseAsync(null);
        SQLiteConnectionWithLock connection = service.Database!.GetConnection();
        service.Dispose();
        Assert.That(service.Database, Is.Null);
        Assert.That(connection.Handle, Is.Null);
    }
}
