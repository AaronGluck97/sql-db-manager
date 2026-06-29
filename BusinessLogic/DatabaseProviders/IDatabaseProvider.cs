using System.Data;
using SqlDbManager.BusinessLogic.Models;

namespace SqlDbManager.BusinessLogic.DatabaseProviders;

public interface IDatabaseProvider
{
    string Name { get; }
    DatabaseEngineType EngineType { get; }
    string DatabaseDescription { get; }
    string DefaultSql { get; }

    void EnsureCreated();
    IReadOnlyList<DatabaseInfo> ListDatabases();
    IReadOnlyList<string> ListTables(string databaseName);
    DataTable LoadTableForEditing(string databaseName, string tableName);
    DataTable ExecuteQuery(string sql);
    int ExecuteNonQuery(string sql);
    Task<int> ExecuteScriptAsync(string sql, IProgress<ScriptProgress>? progress, CancellationToken cancellationToken);
    void SaveChanges(string databaseName, string tableName, DataTable changes);
    void ImportRows(string databaseName, string tableName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows);
    string QuoteIdentifier(string identifier);
    bool LooksLikeQuery(string sql);
}
