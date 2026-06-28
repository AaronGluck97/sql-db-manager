using Microsoft.Data.Sqlite;
using System.Data;

namespace SqlDbManager.BusinessLogic.DatabaseProviders;

public sealed class SqliteDatabaseProvider : IDatabaseProvider
{
    private readonly string _databasePath;

    public SqliteDatabaseProvider(string databasePath)
    {
        _databasePath = databasePath;
    }

    public string Name => "SQLite";
    public string DatabaseDescription => _databasePath;
    public string DefaultSql => "select * from People;";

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

    public IReadOnlyList<string> ListTables()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            select name
            from sqlite_master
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

    public DataTable LoadTableForEditing(string tableName)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"select rowid as __rowid, * from {QuoteIdentifier(tableName)};";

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

    public void SaveChanges(string tableName, DataTable changes)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        foreach (DataRow row in changes.Rows)
        {
            if (row.RowState == DataRowState.Modified)
            {
                UpdateRow(connection, transaction, tableName, row);
            }
            else if (row.RowState == DataRowState.Deleted)
            {
                DeleteRow(connection, transaction, tableName, row);
            }
        }

        transaction.Commit();
    }

    public void ImportRows(string tableName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        using (var createCommand = connection.CreateCommand())
        {
            createCommand.Transaction = transaction;
            createCommand.CommandText = $"create table if not exists {QuoteIdentifier(tableName)} ({string.Join(", ", headers.Select(h => $"{QuoteIdentifier(h)} text"))});";
            createCommand.ExecuteNonQuery();
        }

        foreach (var row in rows)
        {
            using var insertCommand = connection.CreateCommand();
            insertCommand.Transaction = transaction;
            insertCommand.CommandText =
                $"insert into {QuoteIdentifier(tableName)} ({string.Join(", ", headers.Select(QuoteIdentifier))}) values ({string.Join(", ", headers.Select((_, i) => $"$p{i}"))});";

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

    private void UpdateRow(SqliteConnection connection, SqliteTransaction transaction, string tableName, DataRow row)
    {
        var editableColumns = row.Table.Columns
            .Cast<DataColumn>()
            .Where(column => column.ColumnName != "__rowid")
            .ToList();

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            $"update {QuoteIdentifier(tableName)} set {string.Join(", ", editableColumns.Select(c => $"{QuoteIdentifier(c.ColumnName)} = ${c.ColumnName}"))} where rowid = $rowid;";

        command.Parameters.AddWithValue("$rowid", row["__rowid", DataRowVersion.Original]);
        foreach (var column in editableColumns)
        {
            command.Parameters.AddWithValue($"${column.ColumnName}", row[column] is DBNull ? DBNull.Value : row[column]);
        }

        command.ExecuteNonQuery();
    }

    private void DeleteRow(SqliteConnection connection, SqliteTransaction transaction, string tableName, DataRow row)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"delete from {QuoteIdentifier(tableName)} where rowid = $rowid;";
        command.Parameters.AddWithValue("$rowid", row["__rowid", DataRowVersion.Original]);
        command.ExecuteNonQuery();
    }
}
