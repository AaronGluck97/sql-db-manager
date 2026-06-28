using System.Text;

namespace SqlDbManager.BusinessLogic.Services;

public static class CsvParser
{
    public static List<string> ParseLine(string line)
    {
        var values = new List<string>();
        var builder = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var current = line[i];
            if (current == '"' && inQuotes && i + 1 < line.Length && line[i + 1] == '"')
            {
                builder.Append('"');
                i++;
            }
            else if (current == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (current == ',' && !inQuotes)
            {
                values.Add(builder.ToString());
                builder.Clear();
            }
            else
            {
                builder.Append(current);
            }
        }

        values.Add(builder.ToString());
        return values;
    }
}
