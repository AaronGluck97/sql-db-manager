using System;
using System.Windows.Forms;
using SqlDbManager.UI;

namespace SqlDbManager;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
