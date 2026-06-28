using System.Text;

namespace SqlDbManager.BusinessLogic.Services;

public static class SqlFileLoader
{
    public static string Load(string filePath)
    {
        return File.ReadAllText(filePath, Encoding.UTF8);
    }
}
