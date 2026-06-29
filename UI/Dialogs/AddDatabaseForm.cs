using SqlDbManager.BusinessLogic.Models;

namespace SqlDbManager.UI.Dialogs;

public sealed class AddDatabaseForm : Form
{
    private readonly ComboBox _engineComboBox = new();
    private readonly TextBox _pathTextBox = new();
    private readonly TextBox _serverTextBox = new();
    private readonly TextBox _databaseTextBox = new();
    private readonly TextBox _userTextBox = new();
    private readonly TextBox _passwordTextBox = new();

    public AddDatabaseForm()
    {
        Text = "Add Database";
        Width = 560;
        Height = 360;
        MinimumSize = new Size(520, 340);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        BuildLayout();
        UpdateEngineFields();
    }

    public DatabaseEngineType EngineType => (DatabaseEngineType)_engineComboBox.SelectedItem!;
    public string DatabasePath => _pathTextBox.Text.Trim();

    private void BuildLayout()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 3,
            RowCount = 8
        };

        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));

        _engineComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _engineComboBox.Items.AddRange(Enum.GetValues<DatabaseEngineType>().Cast<object>().ToArray());
        _engineComboBox.SelectedItem = DatabaseEngineType.SQLite;
        _engineComboBox.SelectedIndexChanged += (_, _) => UpdateEngineFields();

        _passwordTextBox.UseSystemPasswordChar = true;

        var browseButton = new Button { Text = "Browse", Dock = DockStyle.Fill };
        browseButton.Click += (_, _) => BrowseForDatabase();

        AddRow(panel, 0, "Type", _engineComboBox);
        AddRow(panel, 1, "SQLite File", _pathTextBox, browseButton);
        AddRow(panel, 2, "Server", _serverTextBox);
        AddRow(panel, 3, "Database", _databaseTextBox);
        AddRow(panel, 4, "User", _userTextBox);
        AddRow(panel, 5, "Password", _passwordTextBox);

        var note = new Label
        {
            Text = "Only SQLite connects today. The other types reserve the shape for future provider DLLs.",
            Dock = DockStyle.Fill,
            AutoSize = false
        };
        panel.Controls.Add(note, 1, 6);
        panel.SetColumnSpan(note, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        var addButton = new Button { Text = "Add", DialogResult = DialogResult.OK, Width = 90 };
        var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 };
        buttons.Controls.Add(addButton);
        buttons.Controls.Add(cancelButton);
        panel.Controls.Add(buttons, 1, 7);
        panel.SetColumnSpan(buttons, 2);

        AcceptButton = addButton;
        CancelButton = cancelButton;
        Controls.Add(panel);
    }

    private static void AddRow(TableLayoutPanel panel, int row, string labelText, Control control, Control? extra = null)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.Controls.Add(new Label { Text = labelText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        control.Dock = DockStyle.Fill;
        panel.Controls.Add(control, 1, row);
        if (extra is not null)
        {
            panel.Controls.Add(extra, 2, row);
        }
    }

    private void BrowseForDatabase()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "SQLite databases (*.db;*.sqlite;*.sqlite3)|*.db;*.sqlite;*.sqlite3|All files (*.*)|*.*",
            Title = "Select SQLite Database"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _pathTextBox.Text = dialog.FileName;
        }
    }

    private void UpdateEngineFields()
    {
        var isSqlite = EngineType == DatabaseEngineType.SQLite;
        _pathTextBox.Enabled = isSqlite;
        _serverTextBox.Enabled = !isSqlite;
        _databaseTextBox.Enabled = !isSqlite;
        _userTextBox.Enabled = !isSqlite;
        _passwordTextBox.Enabled = !isSqlite;
    }
}
