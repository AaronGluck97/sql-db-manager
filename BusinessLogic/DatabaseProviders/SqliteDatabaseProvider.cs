using Microsoft.Data.Sqlite;
using System.Data;
using SqlDbManager.BusinessLogic.Models;
using SqlDbManager.BusinessLogic.Services;

namespace SqlDbManager.BusinessLogic.DatabaseProviders;

public sealed class SqliteDatabaseProvider : IDatabaseProvider
{
    public const string MainDatabaseName = "main";

    private readonly string _databasePath;

    public SqliteDatabaseProvider(string databasePath)
    {
        _databasePath = databasePath;
    }

    public string Name => "SQLite";
    public DatabaseEngineType EngineType => DatabaseEngineType.SQLite;
    public string DatabaseDescription => _databasePath;
    public string DefaultSql => "select * from People;";
    public string DatabasePath => _databasePath;

    private string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = _databasePath
    }.ToString();

    public void EnsureCreated()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            create table if not exists People (
                Id integer primary key autoincrement,
                Name text not null,
                Email text,
                CreatedAt text not null
            );

            insert into People (Name, Email, CreatedAt)
            select 'Ada Lovelace', 'ada@example.com', datetime('now')
            where not exists (select 1 from People);
            """;

        command.ExecuteNonQuery();
    }

    public IReadOnlyList<DatabaseInfo> ListDatabases()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "pragma database_list;";

        var databases = new List<DatabaseInfo>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var name = reader.GetString(1);
            var filePath = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
            databases.Add(new DatabaseInfo(name, string.IsNullOrWhiteSpace(filePath) ? "In-memory database" : filePath));
        }

        return databases;
    }

    public IReadOnlyList<string> ListTables(string databaseName)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            $"""
            select name
            from {QuoteIdentifier(databaseName)}.sqlite_master
            where type = 'table'
              and name not like 'sqlite_%'
            order by name;
            """;

        var tables = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    public DataTable LoadTableForEditing(string databaseName, string tableName)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"select rowid as __rowid, * from {QuoteIdentifier(databaseName)}.{QuoteIdentifier(tableName)};";

        using var reader = command.ExecuteReader();
        var table = new DataTable(tableName);
        table.Load(reader);

        if (table.Columns.Contains("__rowid"))
        {
            table.Columns["__rowid"]!.ReadOnly = true;
        }

        return table;
    }

    public DataTable ExecuteQuery(string sql)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        using var reader = command.ExecuteReader();
        var result = new DataTable("QueryResult");
        result.Load(reader);
        return result;
    }

    public int ExecuteNonQuery(string sql)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteNonQuery();
    }

    public Task<int> ExecuteScriptAsync(string sql, IProgress<ScriptProgress>? progress, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            var statements = SqlStatementSplitter.Split(sql);
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            var affectedRows = 0;

            for (var i = 0; i < statements.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = statements[i];
                affectedRows += command.ExecuteNonQuery();
                progress?.Report(new ScriptProgress(i + 1, statements.Count, statements[i]));
            }

            transaction.Commit();
            return affectedRows;
        }, cancellationToken);
    }

    public void SaveChanges(string databaseName, string tableName, DataTable changes)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        foreach (DataRow row in changes.Rows)
        {
            if (row.RowState == DataRowState.Modified)
            {
                UpdateRow(connection, transaction, databaseName, tableName, row);
            }
            else if (row.RowState == DataRowState.Deleted)
            {
                DeleteRow(connection, transaction, databaseName, tableName, row);
            }
        }

        transaction.Commit();
    }

    public void ImportRows(string databaseName, string tableName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        using (var createCommand = connection.CreateCommand())
        {
            createCommand.Transaction = transaction;
            createCommand.CommandText = $"create table if not exists {QuoteIdentifier(databaseName)}.{QuoteIdentifier(tableName)} ({string.Join(", ", headers.Select(h => $"{QuoteIdentifier(h)} text"))});";
            createCommand.ExecuteNonQuery();
        }

        foreach (var row in rows)
        {
            using var insertCommand = connection.CreateCommand();
            insertCommand.Transaction = transaction;
            insertCommand.CommandText =
                $"insert into {QuoteIdentifier(databaseName)}.{QuoteIdentifier(tableName)} ({string.Join(", ", headers.Select(QuoteIdentifier))}) values ({string.Join(", ", headers.Select((_, i) => $"$p{i}"))});";

            for (var i = 0; i < headers.Count; i++)
            {
                insertCommand.Parameters.AddWithValue($"$p{i}", i < row.Count ? row[i] : string.Empty);
            }

            insertCommand.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public string QuoteIdentifier(string identifier)
    {
        return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    public bool LooksLikeQuery(string sql)
    {
        var firstWord = sql.Split([' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return firstWord is not null &&
               (firstWord.Equals("select", StringComparison.OrdinalIgnoreCase) ||
                firstWord.Equals("with", StringComparison.OrdinalIgnoreCase) ||
                firstWord.Equals("pragma", StringComparison.OrdinalIgnoreCase));
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    private void UpdateRow(SqliteConnection connection, SqliteTransaction transaction, string databaseName, string tableName, DataRow row)
    {
        var editableColumns = row.Table.Columns
            .Cast<DataColumn>()
            .Where(column => column.ColumnName != "__rowid")
            .ToList();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            $"update {QuoteIdentifier(databaseName)}.{QuoteIdentifier(tableName)} set {string.Join(", ", editableColumns.Select(c => $"{QuoteIdentifier(c.ColumnName)} = ${c.ColumnName}"))} where rowid = $rowid;";

        command.Parameters.AddWithValue("$rowid", row["__rowid", DataRowVersion.Original]);
        foreach (var column in editableColumns)
        {
            command.Parameters.AddWithValue($"${column.ColumnName}", row[column] is DBNull ? DBNull.Value : row[column]);
        }

        command.ExecuteNonQuery();
    }

    private void DeleteRow(SqliteConnection connection, SqliteTransaction transaction, string databaseName, string tableName, DataRow row)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"delete from {QuoteIdentifier(databaseName)}.{QuoteIdentifier(tableName)} where rowid = $rowid;";
        command.Parameters.AddWithValue("$rowid", row["__rowid", DataRowVersion.Original]);
        command.ExecuteNonQuery();
    }
}
