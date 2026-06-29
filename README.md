# Database Explorer

Barebones C# WinForms desktop app for exploring SQL databases.

The first provider is SQLite. The UI now talks to `IDatabaseProvider`, so later providers can be added behind the same shape, including providers that live in separate DLLs.

## What is in here

- Add existing database connections
- Create SQLite databases
- Browse databases with tables nested underneath each branded database type
- Open `.sql` files into the SQL editor
- Run SQL with background progress for scripts
- View results in a data grid
- Edit and save existing table rows
- Seed a new SQLite database from a SQLite-compatible `.sql` file or `.csv` file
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
- `BusinessLogic/Models/DatabaseInfo.cs` describes a database shown in the UI tree.
- `BusinessLogic/Models/DatabaseEngineType.cs` lists supported and planned database types.
- `BusinessLogic/Services/` holds CSV parsing, Excel export, SQL loading, and script splitting.
- `BusinessLogic/Services/SqlFileLoader.cs` loads SQL scripts into the editor.
- `BusinessLogic/Services/SqlStatementSplitter.cs` splits SQL scripts for SQLite smoke tests.
- `UI/Dialogs/` holds add/create database dialogs.
- `UI/MainForm.cs` holds the WinForms screen.
- `UI/Models/TableNodeInfo.cs` tracks which database/table a tree node represents.

When you add another database later, make a new provider class or external provider DLL that implements the same basic operations: list tables, run SQL, load editable rows, save edits, import rows, and quote identifiers for that database.

## Script smoke test

You can smoke-test a SQLite-compatible script against a SQLite database:

```powershell
dotnet run -- --run-sqlite-script "output.sqlite.sql" "test.db"
```
