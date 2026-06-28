using System;
using System.Windows.Forms;
using SqlDbManager.Cli;
using SqlDbManager.UI;

namespace SqlDbManager;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (SqliteScriptCommand.TryRun(args))
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
