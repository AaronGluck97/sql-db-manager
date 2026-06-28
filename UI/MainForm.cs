using SqlDbManager.BusinessLogic.DatabaseProviders;
using SqlDbManager.BusinessLogic.Services;
using System.Data;

namespace SqlDbManager.UI;

public sealed class MainForm : Form
{
    private readonly IDatabaseProvider _databaseProvider;
    private readonly ListBox _tablesList = new();
    private readonly TextBox _sqlTextBox = new();
    private readonly DataGridView _dataGrid = new();
    private readonly ListBox _historyList = new();
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _statusLabel = new();

    private DataTable? _currentTable;
    private string? _currentTableName;

    public MainForm()
    {
        _databaseProvider = new SqliteDatabaseProvider(Path.Combine(AppContext.BaseDirectory, "app.db"));

        Text = "SQL Database Explorer";
        Width = 1200;
        Height = 760;
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        _databaseProvider.EnsureCreated();
        _sqlTextBox.Text = _databaseProvider.DefaultSql;
        SetStatus($"{_databaseProvider.Name}: {_databaseProvider.DatabaseDescription}");
        LoadTables();
    }

    private void BuildLayout()
    {
        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(8),
            FlowDirection = FlowDirection.LeftToRight
        };

        var refreshButton = CreateButton("Refresh Tables", (_, _) => LoadTables());
        var runButton = CreateButton("Run SQL", (_, _) => RunSql());
        var saveButton = CreateButton("Save Edits", (_, _) => SaveEdits());
        var importButton = CreateButton("Import CSV", (_, _) => ImportCsv());
        var exportButton = CreateButton("Export Excel", (_, _) => ExportExcel());

        topPanel.Controls.AddRange([refreshButton, runButton, saveButton, importButton, exportButton]);

        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 240,
            FixedPanel = FixedPanel.Panel1
        };

        var leftSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 320
        };

        _tablesList.Dock = DockStyle.Fill;
        _tablesList.SelectedIndexChanged += (_, _) => LoadSelectedTable();

        _historyList.Dock = DockStyle.Fill;
        _historyList.DoubleClick += (_, _) =>
        {
            if (_historyList.SelectedItem is string sql)
            {
                _sqlTextBox.Text = sql;
            }
        };

        leftSplit.Panel1.Controls.Add(WrapWithLabel("Tables", _tablesList));
        leftSplit.Panel2.Controls.Add(WrapWithLabel("Query History", _historyList));
        mainSplit.Panel1.Controls.Add(leftSplit);

        var rightSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 170
        };

        _sqlTextBox.Dock = DockStyle.Fill;
        _sqlTextBox.Multiline = true;
        _sqlTextBox.ScrollBars = ScrollBars.Vertical;
        _sqlTextBox.AcceptsReturn = true;
        _sqlTextBox.AcceptsTab = true;
        _sqlTextBox.Font = new Font(FontFamily.GenericMonospace, 10);
        _sqlTextBox.Text = "";

        _dataGrid.Dock = DockStyle.Fill;
        _dataGrid.AllowUserToAddRows = false;
        _dataGrid.AllowUserToDeleteRows = true;
        _dataGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

        rightSplit.Panel1.Controls.Add(WrapWithLabel("SQL", _sqlTextBox));
        rightSplit.Panel2.Controls.Add(WrapWithLabel("Data", _dataGrid));
        mainSplit.Panel2.Controls.Add(rightSplit);

        _statusStrip.Items.Add(_statusLabel);
        Controls.Add(mainSplit);
        Controls.Add(topPanel);
        Controls.Add(_statusStrip);
    }

    private static Button CreateButton(string text, EventHandler clickHandler)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 28,
            Margin = new Padding(0, 0, 8, 0)
        };

        button.Click += clickHandler;
        return button;
    }

    private static Control WrapWithLabel(string labelText, Control child)
    {
        var panel = new Panel { Dock = DockStyle.Fill };
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0)
        };

        child.Dock = DockStyle.Fill;
        panel.Controls.Add(child);
        panel.Controls.Add(label);
        return panel;
    }

    private void LoadTables()
    {
        _tablesList.Items.Clear();
        foreach (var tableName in _databaseProvider.ListTables())
        {
            _tablesList.Items.Add(tableName);
        }

        SetStatus("Tables loaded.");
    }

    private void LoadSelectedTable()
    {
        if (_tablesList.SelectedItem is not string tableName)
        {
            return;
        }

        _currentTableName = tableName;
        _sqlTextBox.Text = $"select * from {_databaseProvider.QuoteIdentifier(tableName)};";
        LoadTableForEditing(tableName);
    }

    private void LoadTableForEditing(string tableName)
    {
        var table = _databaseProvider.LoadTableForEditing(tableName);
        _currentTable = table;
        _dataGrid.DataSource = table;
        if (_dataGrid.Columns.Contains("__rowid"))
        {
            _dataGrid.Columns["__rowid"]!.Visible = false;
        }

        SetStatus($"Loaded {table.Rows.Count} row(s) from {tableName}.");
    }

    private void RunSql()
    {
        var sql = _sqlTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(sql))
        {
            return;
        }

        try
        {
            if (_databaseProvider.LooksLikeQuery(sql))
            {
                var result = _databaseProvider.ExecuteQuery(sql);
                _currentTable = null;
                _currentTableName = null;
                _dataGrid.DataSource = result;
                SetStatus($"Query returned {result.Rows.Count} row(s).");
            }
            else
            {
                var affectedRows = _databaseProvider.ExecuteNonQuery(sql);
                LoadTables();
                SetStatus($"SQL executed. Rows affected: {affectedRows}.");
            }

            AddHistory(sql);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "SQL Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("SQL failed.");
        }
    }

    private void SaveEdits()
    {
        if (_currentTable is null || _currentTableName is null)
        {
            MessageBox.Show(this, "Select a table before saving edits.", "Nothing to Save", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _dataGrid.EndEdit();
        var changes = _currentTable.GetChanges();
        if (changes is null)
        {
            SetStatus("No changes to save.");
            return;
        }

        try
        {
            _databaseProvider.SaveChanges(_currentTableName, changes);
            _currentTable.AcceptChanges();
            LoadTableForEditing(_currentTableName);
            SetStatus("Edits saved.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Save failed.");
        }
    }

    private void ImportCsv()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            Title = "Import CSV"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var tableName = Path.GetFileNameWithoutExtension(dialog.FileName)
            .Replace(" ", "_", StringComparison.Ordinal)
            .Replace("-", "_", StringComparison.Ordinal);

        var lines = File.ReadAllLines(dialog.FileName);
        if (lines.Length == 0)
        {
            SetStatus("CSV was empty.");
            return;
        }

        var headers = CsvParser.ParseLine(lines[0]).Select(ColumnNameCleaner.Clean).ToList();
        var rows = lines.Skip(1)
            .Select(line => (IReadOnlyList<string>)CsvParser.ParseLine(line))
            .ToList();

        _databaseProvider.ImportRows(tableName, headers, rows);
        LoadTables();
        SetStatus($"Imported {lines.Length - 1} row(s) into {tableName}.");
    }

    private void ExportExcel()
    {
        if (_dataGrid.DataSource is not DataTable table)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel files (*.xls)|*.xls",
            Title = "Export Excel",
            FileName = $"{(string.IsNullOrWhiteSpace(_currentTableName) ? "query-result" : _currentTableName)}.xls"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        ExcelExporter.Export(table, dialog.FileName);
        SetStatus($"Exported {table.Rows.Count} row(s).");
    }

    private void AddHistory(string sql)
    {
        _historyList.Items.Insert(0, sql);
    }

    private void SetStatus(string message)
    {
        _statusLabel.Text = message;
    }
}
