# SQLite Database Explorer

Barebones C# WinForms desktop app for exploring SQL databases.

The first provider is SQLite. The UI now talks to `IDatabaseProvider`, so later providers can be added behind the same shape, including providers that live in separate DLLs.

## What is in here

- Browse SQLite tables
- Run SQL
- View results in a data grid
- Edit and save existing table rows
- Import CSV into a SQLite table
- Export the current grid to an Excel-readable `.xls` file
- Reuse queries from the history list

## How to run

Open `SqlDbManager.sln` in Visual Studio and press F5.

The starter database is created at runtime as `app.db` beside the compiled `.exe`.

## Main entry point

The app starts in `Program.cs`:

```csharp
[STAThread]
private static void Main()
{
    ApplicationConfiguration.Initialize();
    Application.Run(new MainForm());
}
```

Most of the first-pass app behavior lives in `MainForm.cs`.

## Provider shape

Database-specific code lives under `BusinessLogic/DatabaseProviders/`.

- `BusinessLogic/DatabaseProviders/IDatabaseProvider.cs` is the small contract the UI depends on.
- `BusinessLogic/DatabaseProviders/SqliteDatabaseProvider.cs` is the first implementation.
- `BusinessLogic/Services/` holds CSV parsing, Excel export, and column-name cleanup.
- `UI/MainForm.cs` holds the WinForms screen.

When you add another database later, make a new provider class or external provider DLL that implements the same basic operations: list tables, run SQL, load editable rows, save edits, import rows, and quote identifiers for that database.
