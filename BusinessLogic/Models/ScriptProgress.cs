namespace SqlDbManager.BusinessLogic.Models;

public sealed class ScriptProgress
{
    public ScriptProgress(int completedStatements, int totalStatements, string currentStatement)
    {
        CompletedStatements = completedStatements;
        TotalStatements = totalStatements;
        CurrentStatement = currentStatement;
    }

    public int CompletedStatements { get; }
    public int TotalStatements { get; }
    public string CurrentStatement { get; }
}
