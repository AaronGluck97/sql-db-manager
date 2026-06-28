namespace SqlDbManager.BusinessLogic.Models;

public sealed class DatabaseInfo
{
    public DatabaseInfo(string name, string description)
    {
        Name = name;
        Description = description;
    }

    public string Name { get; }
    public string Description { get; }

    public override string ToString()
    {
        return Name;
    }
}
