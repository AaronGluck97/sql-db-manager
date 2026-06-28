using Microsoft.Data.Sqlite;
using SqlDbManager.BusinessLogic.Services;

namespace SqlDbManager.Cli;

public static class SqliteScriptCommand
{
    public static bool TryRun(string[] args)
    {
        if (args.Length != 3 ||
            !args[0].Equals("--run-sqlite-script", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var scriptPath = args[1];
        var databasePath = args[2];
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var statements = SqlStatementSplitter.Split(SqlFileLoader.Load(scriptPath));
        for (var i = 0; i < statements.Count; i++)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = statements[i];

            try
            {
                command.ExecuteNonQuery();
            }
            catch (SqliteException ex)
            {
                throw new InvalidOperationException($"SQLite script failed at statement {i + 1}: {statements[i]}", ex);
            }
        }

        transaction.Commit();
        return true;
    }
}
