using System.Text.Json;

namespace LeafmarkDesktop;

internal enum AppearanceStyle { Acrylic, Fluent, Glass, Windows }

internal sealed class AppearancePreferences
{
    public AppearanceStyle Style { get; set; } = AppearanceStyle.Fluent;
    public Dictionary<AppearanceStyle, int> Transparency { get; set; } = new()
    {
        [AppearanceStyle.Acrylic] = 15, [AppearanceStyle.Fluent] = 0

    };
    static string FilePath => Path.Combine(LibraryStore.DirectoryPath, "appearance.json");
    public int Amount(AppearanceStyle style) => Transparency.TryGetValue(style, out var value) ? Math.Clamp(value, 0, 65) : 0;
    public static AppearancePreferences Load()
    {
        try
        {
            var p = JsonSerializer.Deserialize<AppearancePreferences>(File.ReadAllText(FilePath));
            if (p != null && p.Transparency != null)
            {
                if (p.Style != AppearanceStyle.Acrylic && p.Style != AppearanceStyle.Fluent)
                    p.Style = AppearanceStyle.Fluent;
                p.Transparency.Remove(AppearanceStyle.Glass);
                p.Transparency.Remove(AppearanceStyle.Windows);
                return p;
            }
        }
        catch { }
        return new();
    }
    public void Save()
    {
        Directory.CreateDirectory(LibraryStore.DirectoryPath);
        File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this));
        File.Move(FilePath + ".tmp", FilePath, true);
    }
    public AppearancePreferences Copy() => new() { Style = Style, Transparency = new(Transparency) };
}

internal sealed class AppearanceDialog : Form
{
    readonly AppearancePreferences working;
    readonly Action<AppearancePreferences, bool> preview;
    readonly FolderComboBox style = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    readonly TransparencySlider slider = new() { Dock = DockStyle.Top };
    readonly Label value = new() { AutoSize = true };
    bool syncing;
    public AppearancePreferences Result => working;
    public bool DarkMode => darkMode.Checked;
    readonly FluentToggle darkMode = new() { Text = "Dark mode" };
    readonly FluentToggle automatic = new() { Text = "Install updates automatically" };
    public bool Automatic => automatic.Checked;
    public AppearanceDialog(AppearancePreferences current, bool dark, Action<AppearancePreferences, bool> preview, Func<IWin32Window, Task> checkUpdates)
    {
        working = current.Copy();
        this.preview = preview;
        Text = "Settings";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(460, 420);
        Padding = new Padding(18);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 10 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(Theme.Label("Appearance style", 11, Theme.Ink), 0, 0);
        style.Items.AddRange(new object[] { "Acrylic", "Fluent" });
        layout.Controls.Add(style, 0, 1);
        layout.Controls.Add(value, 0, 2);
        layout.Controls.Add(slider, 0, 3);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = Theme.Button("Save", true); save.DialogResult = DialogResult.OK;
        var cancel = Theme.Button("Cancel"); cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.Add(save); buttons.Controls.Add(cancel);
        darkMode.Checked = dark;
        layout.Controls.Add(darkMode, 0, 4);
                layout.Controls.Add(Theme.Label("Updates", 12, Theme.Ink, true), 0, 5);
        automatic.Checked = UpdatePreferences.Automatic;
        layout.Controls.Add(automatic, 0, 6);
        var check = Theme.Button("Check for updates");
        check.Click += async (_, _) =>
        {
            check.Enabled = false;
            try { await checkUpdates(this); }
            finally { if (!check.IsDisposed) check.Enabled = true; }
        };
        layout.Controls.Add(check, 0, 7);
        layout.Controls.Add(buttons, 0, 9);
        layout.RowStyles.Clear();
        for (int row = 0; row < 10; row++)
            layout.RowStyles.Add(new RowStyle(row == 8 ? SizeType.Percent : SizeType.AutoSize, row == 8 ? 100 : 0));
        Controls.Add(layout);
        AcceptButton = save; CancelButton = cancel;
        Theme.Apply(this);
        style.SelectedIndex = (int)working.Style;
        void Sync()
        {
            syncing = true;
            slider.Value = working.Amount(working.Style);
            value.Text = $"Background tint · {slider.Value}%";
            syncing = false;
        }
        Sync();
        darkMode.CheckedChanged += (_, _) => { preview(working, darkMode.Checked); Theme.Apply(this); Invalidate(true); };
        style.SelectedIndexChanged += (_, _) =>
        {
            if (style.SelectedIndex < 0) return;
            working.Style = (AppearanceStyle)style.SelectedIndex;
            Sync(); preview(working, darkMode.Checked); Theme.Apply(this); Invalidate(true);
        };
        slider.ValueChanged += (_, _) =>
        {
            if (syncing) return;
            working.Transparency[working.Style] = slider.Value;
            value.Text = $"Background tint · {slider.Value}%";
            preview(working, darkMode.Checked);
        };
    }
}
