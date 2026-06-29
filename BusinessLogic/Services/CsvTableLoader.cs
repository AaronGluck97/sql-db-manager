namespace SqlDbManager.BusinessLogic.Services;

public static class CsvTableLoader
{
    public static (IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows) Load(string filePath)
    {
        var lines = File.ReadAllLines(filePath);
        if (lines.Length == 0)
        {
            return ([], []);
        }

        var headers = CsvParser.ParseLine(lines[0]).Select(ColumnNameCleaner.Clean).ToList();
        var rows = lines.Skip(1)
            .Select(line => (IReadOnlyList<string>)CsvParser.ParseLine(line))
            .ToList();

        return (headers, rows);
    }
}
