namespace SqlDbManager.BusinessLogic.Services;

public static class ColumnNameCleaner
{
    public static string Clean(string value)
    {
        var cleaned = new string(value.Trim().Select(character => char.IsLetterOrDigit(character) ? character : '_').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "Column" : cleaned;
    }
}
