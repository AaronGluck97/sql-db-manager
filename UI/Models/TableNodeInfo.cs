using SqlDbManager.BusinessLogic.DatabaseProviders;

namespace SqlDbManager.UI.Models;

public sealed class TableNodeInfo
{
    public TableNodeInfo(IDatabaseProvider databaseProvider, string databaseName, string tableName)
    {
        DatabaseProvider = databaseProvider;
        DatabaseName = databaseName;
        TableName = tableName;
    }

    public IDatabaseProvider DatabaseProvider { get; }
    public string DatabaseName { get; }
    public string TableName { get; }
}
