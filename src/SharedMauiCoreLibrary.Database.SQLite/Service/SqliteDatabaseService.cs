using AndreasReitberger.Shared.Core.Database.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using SQLite;
using SQLiteNetExtensionsAsync.Extensions;

namespace AndreasReitberger.Shared.Core.Database.Service
{
    public partial class SqliteDatabaseService(string databasePath) : ObservableObject, ISqliteDatabaseService
    {
        #region Const
        public const SQLiteOpenFlags Flags =
            // open the database in read/write mode
            SQLiteOpenFlags.ReadWrite |
            // create the database if it doesn't exist
            SQLiteOpenFlags.Create |
            // enable multi-threaded database access
            SQLiteOpenFlags.SharedCache;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial string DatabasePath { get; set; } = databasePath;

        [ObservableProperty]
        public partial string? Passphrase { get; set; }

        [ObservableProperty]
        public partial SQLiteAsyncConnection? Database { get; set; }

        #endregion

        #region Ctor

        public SqliteDatabaseService(string databasePath, string passphrase) : this(databasePath) 
        {
            Passphrase = passphrase;
        }
        #endregion

        #region Methods

        public async Task ConnectAsync()
        {
            await DisconnectAsync().ConfigureAwait(false);
            SQLiteConnectionString connection = 
                string.IsNullOrEmpty(Passphrase) ? 
                new (DatabasePath, openFlags: Flags, storeDateTimeAsTicks: true) : 
                new(DatabasePath, openFlags: Flags, storeDateTimeAsTicks: true, key: Passphrase);
            Database = new(connection);
        }

        public async Task DisconnectAsync()
        {
            if (Database is not null)
            {
                await Database.CloseAsync().ConfigureAwait(false);
                Database = null;
            }
        }

        public async Task<CreateTableResult?> CreateTableAsync<T>(CreateFlags flags = CreateFlags.None) where T : new()
        {
            if (Database is not null)
            {
                return await Database.CreateTableAsync<T>(flags).ConfigureAwait(false);
            }
            return null;
        }

        public async Task<CreateTablesResult?> CreateTablesAsync(List<Type> types,CreateFlags flags = CreateFlags.None)
        {
            if (Database is not null)
            {
                return await Database.CreateTablesAsync(flags, [.. types]).ConfigureAwait(false);
            }
            return null;
        }

        public async Task<List<T>?> GetAllWithChildrenAsync<T>(bool recursive = true) where T : new()
        {
            if (Database is not null)
            {
                return await Database.GetAllWithChildrenAsync<T>(recursive: recursive).ConfigureAwait(false);
            }
            return null;
        }

        public async Task<T?> GetWithChildrenAsync<T>(object primaryKey, bool recursive = true) where T : new()
        {
            if (Database is not null)
            {
                return await Database.FindWithChildrenAsync<T>(primaryKey, recursive: recursive).ConfigureAwait(false);
            }
            return default;
        }

        public async Task InsertWithChildrenAsync<T>(T insert, bool replace = false, bool recursive = true) where T : new()
        {
            if (Database is not null)
            {
                if (replace)
                    await Database.InsertOrReplaceWithChildrenAsync(insert, recursive: recursive).ConfigureAwait(false);
                else
                    await Database.InsertWithChildrenAsync(insert, recursive: recursive).ConfigureAwait(false);
            }
        }

        public async Task InsertAllWithChildrenAsync<T>(IList<T> insert, bool replace = false, bool recursive = true) where T : new()
        {
            if (Database is not null)
            {
                if (replace)
                    await Database.InsertOrReplaceAllWithChildrenAsync(insert, recursive: recursive).ConfigureAwait(false);
                else
                    await Database.InsertAllWithChildrenAsync(insert, recursive: recursive).ConfigureAwait(false);
            }
        }

        public Task UpdateWithChildrenAsync<T>(T insert, bool recursive = true) where T : new()
            => InsertWithChildrenAsync(insert, replace: true, recursive);

        public Task UpdateAllWithChildrenAsync<T>(IList<T> insert, bool recursive = true) where T : new()
            => InsertAllWithChildrenAsync(insert, replace: true, recursive);

        public async Task<int> DeleteWithChildrenAsync<T>(object primaryKey) where T : new()
        {
            if (Database is not null)
            {
                return await Database.DeleteAsync<T>(primaryKey).ConfigureAwait(false);
            }
            return default;
        }

        public List<TableMapping>? GetTableMappings() => Database?.TableMappings.ToList();
        
        public async Task<List<int>> DropAllTableAsync()
        {
            List<int> ids = [];
            if (Database is not null)
            {
                foreach (TableMapping mapping in Database.TableMappings)
                {
                    ids.Add(await Database.DropTableAsync(mapping).ConfigureAwait(false));
                }
            }
            return ids;
        }

        public async Task<List<int>> TryDropAllTableAsync()
        {
            List<int> ids = [];
            if (Database is not null)
            { 
                foreach (TableMapping mapping in Database.TableMappings)
                {
                    try
                    {
                        ids.Add(await Database.DropTableAsync(mapping).ConfigureAwait(false));
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                }
            }
            return ids;
        }

        public async Task<bool> TryDropTableAsync<T>()
        {
            try
            {
                if (Database is null) return false;
                if (Database.TableMappings.FirstOrDefault(m => m.MappedType == typeof(T)) is TableMapping mapping)
                {
                    return await TryDropTableAsync(mapping).ConfigureAwait(false);
                }
            }
            catch (Exception) { }
            return false;
        }

        public async Task<bool> TryDropTableAsync(TableMapping mapping)
        {
            try
            {
                if (Database is null) return false;
                // Returns 0 for a dropped table, a failure throws
                await Database.DropTableAsync(mapping).ConfigureAwait(false);
                return true;
            }
            catch (Exception) { }
            return false;
        }

        public async Task<List<int>> ClearAllTableAsync()
        {
            List<int> ids = [];
            if (Database is not null)
            {
                foreach (TableMapping mapping in Database.TableMappings)
                {
                    ids.Add(await Database.DeleteAllAsync(mapping).ConfigureAwait(false));
                }
            }
            return ids;
        }

        public async Task<int> ClearTableAsync(TableMapping mapping)
        {
            if (Database is not null)
                return await Database.DeleteAllAsync(mapping).ConfigureAwait(false);
            return -1;
        }
        
        public async Task<List<int>> TryClearAllTableAsync()
        {
            List<int> ids = [];
            if (Database is not null)
            {
                foreach (TableMapping mapping in Database.TableMappings)
                {
                    try
                    {
                        ids.Add(await Database.DeleteAllAsync(mapping).ConfigureAwait(false));
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                }
            }
            return ids;
        }

        /// <summary>
        /// Writes a copy of the connected database. The copy of an encrypted database has the same passphrase.
        /// An existing backup is replaced once the new one is complete.
        /// </summary>
        /// <param name="targetFolder">The existing folder for the backup</param>
        /// <param name="databaseName">
        /// The file name of the backup. With <c>main</c> (the schema name, which was needed before), <paramref name="targetFolder"/>
        /// is the path of the backup file.
        /// </param>
        public async Task BackupDatabaseAsync(string targetFolder, string databaseName)
        {
            if (Database is null) return;
            string target = databaseName == "main" ? targetFolder : Path.Combine(targetFolder, databaseName);
            if (Path.GetFullPath(target) == Path.GetFullPath(DatabasePath))
                throw new ArgumentException("The backup can't replace the connected database.", nameof(databaseName));
            string temp = $"{target}.{Guid.NewGuid():N}.tmp";
            try
            {
                // The backup API of SQLite crashes for encrypted databases, because the target has no key
                await Database.ExecuteAsync("VACUUM INTO ?", temp).ConfigureAwait(false);
                File.Move(temp, target, overwrite: true);
            }
            finally
            {
                File.Delete(temp);
            }
        }
        #endregion

        #region Rekey
        /// <summary>
        /// Changes the passphrase of the connected, encrypted database and updates <see cref="Passphrase"/>.
        /// </summary>
        public void RekeyDatabase(string newPassword)
        {
            if (Database is null) return;
            string query = GetRekeyQuery(newPassword);
            SQLiteConnectionWithLock connection = Database.GetConnection();
            using (connection.Lock())
            {
                connection.ExecuteScalar<string>(query);
            }
            Passphrase = newPassword;
        }

        /// <inheritdoc cref="RekeyDatabase(string)"/>
        public async Task RekeyDatabaseAsync(string newPassword)
        {
            if (Database is null) return;
            await Database.ExecuteScalarAsync<string>(GetRekeyQuery(newPassword)).ConfigureAwait(false);
            Passphrase = newPassword;
        }

        // A PRAGMA doesn't support parameters. It returns a row, so it has to be run with `ExecuteScalar`.
        string GetRekeyQuery(string newPassword)
        {
            ArgumentException.ThrowIfNullOrEmpty(newPassword);
            if (string.IsNullOrEmpty(Passphrase))
                throw new InvalidOperationException("Only an encrypted database can be rekeyed.");
            return $"PRAGMA rekey = '{newPassword.Replace("'", "''")}'";
        }
        #endregion

        #region Dispose
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisconnectAsync().GetAwaiter().GetResult();
            }
        }
        #endregion
    }
}
