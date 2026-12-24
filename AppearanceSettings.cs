using System.Text.Json;

namespace LeafmarkDesktop;

internal enum AppearanceStyle { Acrylic, Fluent, Glass, Windows }

internal sealed class AppearancePreferences
{
    public AppearanceStyle Style { get; set; } = AppearanceStyle.Fluent;
    public Dictionary<AppearanceStyle, int> Transparency { get; set; } = new()
    {
        [AppearanceStyle.Acrylic] = 15, [AppearanceStyle.Fluent] = 0,
        [AppearanceStyle.Glass] = 25, [AppearanceStyle.Windows] = 0
    };
    static string FilePath => Path.Combine(LibraryStore.DirectoryPath, "appearance.json");
    public int Amount(AppearanceStyle style) => Transparency.TryGetValue(style, out var value) ? Math.Clamp(value, 0, 65) : 0;
    public static AppearancePreferences Load()
    {
        try
        {
            var p = JsonSerializer.Deserialize<AppearancePreferences>(File.ReadAllText(FilePath));
            if (p != null && Enum.IsDefined(typeof(AppearanceStyle), p.Style) && p.Transparency != null) return p;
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
    readonly Action<AppearancePreferences> preview;
    readonly ComboBox style = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    readonly TrackBar slider = new() { Minimum = 0, Maximum = 65, TickFrequency = 5, Dock = DockStyle.Top };
    readonly Label value = new() { AutoSize = true };
    bool syncing;
    public AppearancePreferences Result => working;
    public AppearanceDialog(AppearancePreferences current, Action<AppearancePreferences> preview)
    {
        working = current.Copy();
        this.preview = preview;
        Text = "Appearance settings";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(420, 250);
        Padding = new Padding(18);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(Theme.Label("Appearance style", 11, Theme.Ink), 0, 0);
        style.Items.AddRange(new object[] { "Acrylic", "Fluent", "Glass", "Windows stock" });
        layout.Controls.Add(style, 0, 1);
        layout.Controls.Add(value, 0, 2);
        layout.Controls.Add(slider, 0, 3);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = Theme.Button("Save", true); save.DialogResult = DialogResult.OK;
        var cancel = Theme.Button("Cancel"); cancel.DialogResult = DialogResult.Cancel;
        buttons.Controls.Add(save); buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 5);
        Controls.Add(layout);
        AcceptButton = save; CancelButton = cancel;
        Theme.Apply(this);
        style.SelectedIndex = (int)working.Style;
        void Sync()
        {
            syncing = true;
            slider.Value = working.Amount(working.Style);
            value.Text = $"Window transparency · {slider.Value}%";
            syncing = false;
        }
        Sync();
        style.SelectedIndexChanged += (_, _) =>
        {
            if (style.SelectedIndex < 0) return;
            working.Style = (AppearanceStyle)style.SelectedIndex;
            Sync(); preview(working);
        };
        slider.ValueChanged += (_, _) =>
        {
            if (syncing) return;
            working.Transparency[working.Style] = slider.Value;
            value.Text = $"Window transparency · {slider.Value}%";
            preview(working);
        };
    }
}
