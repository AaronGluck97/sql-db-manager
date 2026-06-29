using SqlDbManager.BusinessLogic.DatabaseProviders;

namespace SqlDbManager.UI.Models;

public sealed class ProviderNodeInfo
{
    public ProviderNodeInfo(IDatabaseProvider databaseProvider)
    {
        DatabaseProvider = databaseProvider;
    }

    public IDatabaseProvider DatabaseProvider { get; }
}
