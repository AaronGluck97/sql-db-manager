using System.Data;

namespace SqlDbManager.BusinessLogic.DatabaseProviders;

public interface IDatabaseProvider
{
    string Name { get; }
    string DatabaseDescription { get; }
    string DefaultSql { get; }

    void EnsureCreated();
    IReadOnlyList<string> ListTables();
    DataTable LoadTableForEditing(string tableName);
    DataTable ExecuteQuery(string sql);
    int ExecuteNonQuery(string sql);
    void SaveChanges(string tableName, DataTable changes);
    void ImportRows(string tableName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows);
    string QuoteIdentifier(string identifier);
    bool LooksLikeQuery(string sql);
}
