using SqlDbManager.BusinessLogic.DatabaseProviders;
using SqlDbManager.BusinessLogic.Models;

namespace SqlDbManager.UI.Models;

public sealed class DatabaseNodeInfo
{
    public DatabaseNodeInfo(IDatabaseProvider databaseProvider, DatabaseInfo database)
    {
        DatabaseProvider = databaseProvider;
        Database = database;
    }

    public IDatabaseProvider DatabaseProvider { get; }
    public DatabaseInfo Database { get; }
}
