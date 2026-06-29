namespace SqlDbManager.BusinessLogic.Services;

public static class SqlStatementSplitter
{
    public static IReadOnlyList<string> Split(string sql)
    {
        var statements = new List<string>();
        var start = 0;
        var inString = false;
        var inLineComment = false;
        var inBlockComment = false;

        for (var i = 0; i < sql.Length; i++)
        {
            var current = sql[i];
            var next = i + 1 < sql.Length ? sql[i + 1] : '\0';

            if (inLineComment)
            {
                if (current == '\n')
                {
                    inLineComment = false;
                }

                continue;
            }

            if (inBlockComment)
            {
                if (current == '*' && next == '/')
                {
                    inBlockComment = false;
                    i++;
                }

                continue;
            }

            if (!inString && current == '-' && next == '-')
            {
                inLineComment = true;
                i++;
                continue;
            }

            if (!inString && current == '/' && next == '*')
            {
                inBlockComment = true;
                i++;
                continue;
            }

            if (current == '\'')
            {
                if (inString && next == '\'')
                {
                    i++;
                    continue;
                }

                inString = !inString;
                continue;
            }

            if (!inString && current == ';')
            {
                AddStatement(sql[start..i], statements);
                start = i + 1;
            }
        }

        AddStatement(sql[start..], statements);
        return statements;
    }

    private static void AddStatement(string statement, List<string> statements)
    {
        var trimmed = statement.Trim();
        if (!string.IsNullOrWhiteSpace(trimmed))
        {
            statements.Add(trimmed);
        }
    }
}
