using SqlDbManager.BusinessLogic.DatabaseProviders;
using SqlDbManager.BusinessLogic.Models;
using SqlDbManager.BusinessLogic.Services;
using SqlDbManager.UI.Dialogs;
using SqlDbManager.UI.Models;
using System.Data;

namespace SqlDbManager.UI;

public sealed class MainForm : Form
{
    private readonly List<IDatabaseProvider> _databaseProviders = [];
    private readonly TreeView _databaseTree = new();
    private readonly TextBox _sqlTextBox = new();
    private readonly DataGridView _dataGrid = new();
    private readonly ListBox _historyList = new();
    private readonly StatusStrip _statusStrip = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly ToolStripProgressBar _progressBar = new();

    private IDatabaseProvider? _currentProvider;
    private DataTable? _currentTable;
    private string? _currentDatabaseName;
    private string? _currentTableName;

    public MainForm()
    {
        var defaultProvider = new SqliteDatabaseProvider(Path.Combine(AppContext.BaseDirectory, "app.db"));
        _databaseProviders.Add(defaultProvider);
        _currentProvider = defaultProvider;

        Text = "Database Explorer";
        Width = 1200;
        Height = 760;
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        defaultProvider.EnsureCreated();
        _sqlTextBox.Text = defaultProvider.DefaultSql;
        SetStatus($"{defaultProvider.Name}: {defaultProvider.DatabaseDescription}");
        LoadDatabases();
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

        var addDatabaseButton = CreateButton("Add DB", (_, _) => AddDatabase());
        var createDatabaseButton = CreateButton("Create DB", async (_, _) => await CreateDatabaseAsync());
        var refreshButton = CreateButton("Refresh DBs", (_, _) => LoadDatabases());
        var openSqlButton = CreateButton("Open SQL File", (_, _) => OpenSqlFile());
        var runButton = CreateButton("Run SQL", async (_, _) => await RunSqlAsync());
        var saveButton = CreateButton("Save Edits", (_, _) => SaveEdits());
        var exportButton = CreateButton("Export Excel", (_, _) => ExportExcel());

        topPanel.Controls.AddRange([addDatabaseButton, createDatabaseButton, refreshButton, openSqlButton, runButton, saveButton, exportButton]);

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

        _databaseTree.Dock = DockStyle.Fill;
        _databaseTree.HideSelection = false;
        _databaseTree.ShowNodeToolTips = true;
        _databaseTree.AfterSelect += (_, args) => LoadSelectedTreeNode(args.Node);

        _historyList.Dock = DockStyle.Fill;
        _historyList.DoubleClick += (_, _) =>
        {
            if (_historyList.SelectedItem is string sql)
            {
                _sqlTextBox.Text = sql;
            }
        };

        leftSplit.Panel1.Controls.Add(WrapWithLabel("DBs", _databaseTree));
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

        _progressBar.Visible = false;
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 100;
        _progressBar.Width = 220;
        _statusStrip.Items.Add(_statusLabel);
        _statusStrip.Items.Add(_progressBar);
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

    private void LoadDatabases()
    {
        _databaseTree.Nodes.Clear();

        foreach (var provider in _databaseProviders)
        {
            var providerNode = new TreeNode(GetProviderDisplayName(provider))
            {
                Tag = new ProviderNodeInfo(provider),
                ToolTipText = provider.DatabaseDescription
            };

            foreach (var database in provider.ListDatabases())
            {
                var databaseNode = new TreeNode($"{provider.Name}: {database.Name}")
                {
                    Tag = new DatabaseNodeInfo(provider, database),
                    ToolTipText = database.Description
                };

                foreach (var tableName in provider.ListTables(database.Name))
                {
                    databaseNode.Nodes.Add(new TreeNode(tableName)
                    {
                        Tag = new TableNodeInfo(provider, database.Name, tableName)
                    });
                }

                providerNode.Nodes.Add(databaseNode);
            }

            _databaseTree.Nodes.Add(providerNode);
        }

        _databaseTree.ExpandAll();
        SetStatus("Databases loaded.");
    }

    private void LoadSelectedTreeNode(TreeNode? selectedNode)
    {
        if (selectedNode?.Tag is ProviderNodeInfo providerNode)
        {
            _currentProvider = providerNode.DatabaseProvider;
            SetStatus($"{_currentProvider.Name}: {_currentProvider.DatabaseDescription}");
            return;
        }

        if (selectedNode?.Tag is DatabaseNodeInfo databaseNode)
        {
            _currentProvider = databaseNode.DatabaseProvider;
            _currentDatabaseName = databaseNode.Database.Name;
            SetStatus($"{_currentProvider.Name} {databaseNode.Database.Name}: {databaseNode.Database.Description}");
            return;
        }

        if (selectedNode?.Tag is not TableNodeInfo table)
        {
            return;
        }

        _currentProvider = table.DatabaseProvider;
        _currentDatabaseName = table.DatabaseName;
        _currentTableName = table.TableName;
        _sqlTextBox.Text = $"select * from {_currentProvider.QuoteIdentifier(table.DatabaseName)}.{_currentProvider.QuoteIdentifier(table.TableName)};";
        LoadTableForEditing(_currentProvider, table.DatabaseName, table.TableName);
    }

    private void LoadTableForEditing(IDatabaseProvider provider, string databaseName, string tableName)
    {
        var table = provider.LoadTableForEditing(databaseName, tableName);
        _currentTable = table;
        _dataGrid.DataSource = table;
        if (_dataGrid.Columns.Contains("__rowid"))
        {
            _dataGrid.Columns["__rowid"]!.Visible = false;
        }

        SetStatus($"Loaded {table.Rows.Count} row(s) from {databaseName}.{tableName}.");
    }

    private async Task RunSqlAsync()
    {
        var sql = _sqlTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(sql))
        {
            return;
        }

        if (_currentProvider is null)
        {
            MessageBox.Show(this, "Select or add a database before running SQL.", "No Database Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            if (_currentProvider.LooksLikeQuery(sql))
            {
                var result = _currentProvider.ExecuteQuery(sql);
                _currentTable = null;
                _currentDatabaseName = null;
                _currentTableName = null;
                _dataGrid.DataSource = result;
                SetStatus($"Query returned {result.Rows.Count} row(s).");
            }
            else
            {
                var affectedRows = await RunScriptWithProgressAsync(_currentProvider, sql);
                LoadDatabases();
                SetStatus($"SQL script executed. Rows affected: {affectedRows}.");
            }

            AddHistory(sql);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "SQL Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("SQL failed.");
        }
    }

    private void AddDatabase()
    {
        using var dialog = new AddDatabaseForm();
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (dialog.EngineType != DatabaseEngineType.SQLite)
        {
            MessageBox.Show(this, $"{dialog.EngineType} provider DLL support is not wired up yet.", "Provider Not Available", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (string.IsNullOrWhiteSpace(dialog.DatabasePath))
        {
            MessageBox.Show(this, "Choose a SQLite database file.", "Missing Location", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var provider = new SqliteDatabaseProvider(dialog.DatabasePath);
        provider.EnsureCreated();
        _databaseProviders.Add(provider);
        _currentProvider = provider;
        _sqlTextBox.Text = provider.DefaultSql;
        LoadDatabases();
        SetStatus($"Added SQLite database: {provider.DatabaseDescription}");
    }

    private async Task CreateDatabaseAsync()
    {
        using var dialog = new CreateDatabaseForm();
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (dialog.EngineType != DatabaseEngineType.SQLite)
        {
            MessageBox.Show(this, $"{dialog.EngineType} creation will come with its provider DLL.", "Provider Not Available", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (string.IsNullOrWhiteSpace(dialog.DatabasePath))
        {
            MessageBox.Show(this, "Choose where to create the SQLite database.", "Missing Location", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var provider = new SqliteDatabaseProvider(dialog.DatabasePath);
        provider.EnsureCreated();
        _databaseProviders.Add(provider);
        _currentProvider = provider;

        if (!string.IsNullOrWhiteSpace(dialog.SeedFilePath))
        {
            await SeedDatabaseAsync(provider, dialog.SeedFilePath);
        }

        LoadDatabases();
        SetStatus($"Created SQLite database: {provider.DatabaseDescription}");
    }

    private void OpenSqlFile()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "SQL files (*.sql)|*.sql|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            Title = "Open SQL File",
            InitialDirectory = @"C:\Users\Aaron\Class\Projects\SQL files\SQL files"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _sqlTextBox.Text = SqlFileLoader.Load(dialog.FileName);
            AddHistory($"-- opened {Path.GetFileName(dialog.FileName)}");
            SetStatus($"Loaded SQL file: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Open SQL File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Could not load SQL file.");
        }
    }

    private async Task SeedDatabaseAsync(SqliteDatabaseProvider provider, string seedFilePath)
    {
        var extension = Path.GetExtension(seedFilePath);
        if (extension.Equals(".sql", StringComparison.OrdinalIgnoreCase))
        {
            await RunScriptWithProgressAsync(provider, SqlFileLoader.Load(seedFilePath));
            return;
        }

        if (extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            var tableName = Path.GetFileNameWithoutExtension(seedFilePath)
                .Replace(" ", "_", StringComparison.Ordinal)
                .Replace("-", "_", StringComparison.Ordinal);

            var (headers, rows) = CsvTableLoader.Load(seedFilePath);
            provider.ImportRows(SqliteDatabaseProvider.MainDatabaseName, tableName, headers, rows);
        }
    }

    private void SaveEdits()
    {
        if (_currentProvider is null || _currentTable is null || _currentDatabaseName is null || _currentTableName is null)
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
            _currentProvider.SaveChanges(_currentDatabaseName, _currentTableName, changes);
            _currentTable.AcceptChanges();
            LoadTableForEditing(_currentProvider, _currentDatabaseName, _currentTableName);
            SetStatus("Edits saved.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Save failed.");
        }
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

    private async Task<int> RunScriptWithProgressAsync(IDatabaseProvider provider, string sql)
    {
        _progressBar.Value = 0;
        _progressBar.Visible = true;

        var progress = new Progress<ScriptProgress>(scriptProgress =>
        {
            _progressBar.Maximum = Math.Max(1, scriptProgress.TotalStatements);
            _progressBar.Value = Math.Min(scriptProgress.CompletedStatements, _progressBar.Maximum);
            SetStatus($"Running SQL {scriptProgress.CompletedStatements}/{scriptProgress.TotalStatements}...");
        });

        try
        {
            return await provider.ExecuteScriptAsync(sql, progress, CancellationToken.None);
        }
        finally
        {
            _progressBar.Visible = false;
        }
    }

    private static string GetProviderDisplayName(IDatabaseProvider provider)
    {
        return $"{provider.Name} - {Path.GetFileName(provider.DatabaseDescription)}";
    }
}
