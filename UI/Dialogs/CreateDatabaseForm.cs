using SqlDbManager.BusinessLogic.Models;

namespace SqlDbManager.UI.Dialogs;

public sealed class CreateDatabaseForm : Form
{
    private readonly ComboBox _engineComboBox = new();
    private readonly TextBox _pathTextBox = new();
    private readonly CheckBox _readOnlyCheckBox = new();
    private readonly TextBox _seedFileTextBox = new();

    public CreateDatabaseForm()
    {
        Text = "Create Database";
        Width = 620;
        Height = 310;
        MinimumSize = new Size(560, 300);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        BuildLayout();
    }

    public DatabaseEngineType EngineType => (DatabaseEngineType)_engineComboBox.SelectedItem!;
    public string DatabasePath => _pathTextBox.Text.Trim();
    public string SeedFilePath => _seedFileTextBox.Text.Trim();
    public bool IsReadOnly => _readOnlyCheckBox.Checked;

    private void BuildLayout()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 3,
            RowCount = 7
        };

        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));

        _engineComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _engineComboBox.Items.AddRange(Enum.GetValues<DatabaseEngineType>().Cast<object>().ToArray());
        _engineComboBox.SelectedItem = DatabaseEngineType.SQLite;

        var browseDbButton = new Button { Text = "Browse", Dock = DockStyle.Fill };
        browseDbButton.Click += (_, _) => BrowseDatabasePath();

        var browseSeedButton = new Button { Text = "Browse", Dock = DockStyle.Fill };
        browseSeedButton.Click += (_, _) => BrowseSeedFile();

        AddRow(panel, 0, "Type", _engineComboBox);
        AddRow(panel, 1, "Location", _pathTextBox, browseDbButton);
        AddRow(panel, 2, "Seed File", _seedFileTextBox, browseSeedButton);

        panel.Controls.Add(new Label { Text = "Permissions", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        panel.Controls.Add(_readOnlyCheckBox, 1, 3);
        _readOnlyCheckBox.Text = "Open as read-only after create";

        var note = new Label
        {
            Text = "SQLite creation is available today. Seed with a SQLite-compatible .sql file or a .csv file.",
            Dock = DockStyle.Fill,
            AutoSize = false
        };
        panel.Controls.Add(note, 1, 4);
        panel.SetColumnSpan(note, 2);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft
        };

        var createButton = new Button { Text = "Create", DialogResult = DialogResult.OK, Width = 90 };
        var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 };
        buttons.Controls.Add(createButton);
        buttons.Controls.Add(cancelButton);
        panel.Controls.Add(buttons, 1, 6);
        panel.SetColumnSpan(buttons, 2);

        AcceptButton = createButton;
        CancelButton = cancelButton;
        Controls.Add(panel);
    }

    private static void AddRow(TableLayoutPanel panel, int row, string labelText, Control control, Control? extra = null)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        panel.Controls.Add(new Label { Text = labelText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        control.Dock = DockStyle.Fill;
        panel.Controls.Add(control, 1, row);
        if (extra is not null)
        {
            panel.Controls.Add(extra, 2, row);
        }
    }

    private void BrowseDatabasePath()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "SQLite databases (*.db)|*.db|SQLite files (*.sqlite)|*.sqlite|All files (*.*)|*.*",
            Title = "Create SQLite Database"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _pathTextBox.Text = dialog.FileName;
        }
    }

    private void BrowseSeedFile()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "SQL or CSV files (*.sql;*.csv)|*.sql;*.csv|SQL files (*.sql)|*.sql|CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            Title = "Select Seed File"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _seedFileTextBox.Text = dialog.FileName;
        }
    }
}
