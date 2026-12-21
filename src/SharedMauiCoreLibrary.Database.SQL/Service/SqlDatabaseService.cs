using AndreasReitberger.Shared.Core.Database.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AndreasReitberger.Shared.Core.Database.Service
{
    public partial class SqlDatabaseService() : ObservableObject, ISqlDatabaseService
    {
        #region Properties

        [ObservableProperty]
        public partial string? ConnectionString { get; set; }

        [ObservableProperty]
        public partial SqlCredential? Credentials { get; set; }

        #endregion

        #region Ctor

        public SqlDatabaseService(string connectionString) : this()
        {
            ConnectionString = connectionString;
        }
        #endregion

        #region Methods

        public void ExecuteCommand(string queryString)
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = new(queryString, connection);
            connection.Open();
            command.ExecuteNonQuery();
        }

        public long ExecuteScalarCommand(string queryString)
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = new(queryString, connection);
            connection.Open();
            object? result = command.ExecuteScalar();
            return result is null or DBNull ? -1 : Convert.ToInt64(result);
        }

        public async Task ExecuteCommandAsync(string queryString)
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = new(queryString, connection);
            await connection.OpenAsync().ConfigureAwait(false);
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        public async Task<long> ExecuteScalarCommandAsync(string queryString)
        {
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = new(queryString, connection);
            await connection.OpenAsync().ConfigureAwait(false);
            object? result = await command.ExecuteScalarAsync().ConfigureAwait(false);
            return result is null or DBNull ? -1 : Convert.ToInt64(result);
        }

        public DataTable QueryCommand(string queryString)
        {
            DataTable result = new();
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = new(queryString, connection);
            connection.Open();
            using SqlDataAdapter dataAdapter = new() { SelectCommand = command };
            dataAdapter.Fill(result);
            return result;
        }

        public async Task<DataTable> QueryCommandAsync(string queryString)
        {
            DataTable result = new();
            using SqlConnection connection = CreateConnection();
            using SqlCommand command = new(queryString, connection);
            await connection.OpenAsync().ConfigureAwait(false);
            await using SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);

            for (int columnIndex = 0; columnIndex < reader.FieldCount; columnIndex++)
            {
                string baseName = reader.GetName(columnIndex);
                if (string.IsNullOrEmpty(baseName))
                    baseName = $"Column{columnIndex}";

                string columnName = baseName;
                int suffix = 1;
                while (result.Columns.Contains(columnName))
                    columnName = $"{baseName}{suffix++}";

                result.Columns.Add(columnName, reader.GetFieldType(columnIndex));
            }

            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                DataRow row = result.NewRow();
                for (int columnIndex = 0; columnIndex < reader.FieldCount; columnIndex++)
                    row[columnIndex] = reader.GetValue(columnIndex);
                result.Rows.Add(row);
            }

            return result;
        }

        SqlConnection CreateConnection() => Credentials is SqlCredential credentials
            ? new SqlConnection(ConnectionString, credentials)
            : new SqlConnection(ConnectionString);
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

            }
        }
        #endregion
    }
}
