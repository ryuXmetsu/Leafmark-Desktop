namespace LeafmarkDesktop;

internal static class DialogLayout
{
    public static void Setup(Form form, string title, int width, int height)
    {
        form.Text = title; form.Size = new Size(width, height);
        form.AutoScaleDimensions = new SizeF(96F, 96F);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.StartPosition = FormStartPosition.CenterParent;
        form.MinimizeBox = false; form.MaximizeBox = false;
        form.BackColor = Theme.Paper; form.ForeColor = Theme.Ink;
        form.Font = new Font("Segoe UI", 10);
        form.Padding = new Padding(18);
        form.Shown += (_, _) => Theme.ApplyWindowChrome(form);
    }
    public static FlowLayoutPanel Buttons(Form form, string accept, Action onAccept)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46,
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var ok = Theme.Button(accept, true);
        ok.Click += (_, _) => onAccept();
        var cancel = Theme.Button("Cancel");
        cancel.DialogResult = DialogResult.Cancel;
        panel.Controls.Add(ok); panel.Controls.Add(cancel);
        form.AcceptButton = ok; form.CancelButton = cancel;
        return panel;
    }
}

internal sealed class ProfilePicker : Form
{
    readonly CheckedListBox list = new();
    public List<BrowserProfile> SelectedProfiles => list.CheckedItems.Cast<BrowserProfile>().ToList();
    public ProfilePicker(List<BrowserProfile> profiles)
    {
        DialogLayout.Setup(this, "Import browser profiles", 530, 410);
        var label = Theme.Label("Select profiles to copy into the local library.", 11, Theme.Muted);
        label.Dock = DockStyle.Top; label.Height = 35;
        list.Dock = DockStyle.Fill; list.CheckOnClick = true;
        list.BorderStyle = BorderStyle.FixedSingle;
        foreach (var p in profiles) list.Items.Add(p, true);
        var buttons = DialogLayout.Buttons(this, "Import", () =>
        {
            if (list.CheckedItems.Count == 0) { MessageBox.Show(this, "Select at least one profile."); return; }
            DialogResult = DialogResult.OK;
        });
        Controls.Add(list); Controls.Add(label); Controls.Add(buttons);
        Theme.Apply(this);
    }
}

internal sealed class TextPrompt : Form
{
    readonly TextBox input = new();
    public string Value => input.Text;
    public TextPrompt(string title, string prompt, string initial)
    {
        DialogLayout.Setup(this, title, 510, 205);
        var label = Theme.Label(prompt, 10, Theme.Muted);
        label.Dock = DockStyle.Top; label.Height = 35;
        input.Text = initial; input.Dock = DockStyle.Top;
        var buttons = DialogLayout.Buttons(this, "Save", () => DialogResult = DialogResult.OK);
        Controls.Add(input); Controls.Add(label); Controls.Add(buttons);
        Theme.Apply(this);
        Shown += (_, _) => { input.Focus(); input.SelectAll(); };
    }
}

internal sealed class BookmarkEditor : Form
{
    readonly TextBox title = new(), url = new(), folder = new(), description = new(), tags = new();
    public string TitleValue => title.Text.Trim();
    public string UrlValue => url.Text.Trim();
    public string FolderValue => folder.Text.Trim();
    public string DescriptionValue => description.Text.Trim();
    public List<string> TagsValue => tags.Text.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    public BookmarkEditor(Bookmark item)
    {
        DialogLayout.Setup(this, "Edit bookmark", 590, 465);
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 10 };
        foreach (var (label, box, value) in new[]
        {
            ("Title", title, item.Title), ("URL", url, item.Url), ("Folder", folder, item.Folder),
            ("Description", description, item.Description), ("Tags (comma separated)", tags, string.Join(", ", item.Tags))
        })
        {
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            fields.Controls.Add(Theme.Label(label, 10, Theme.Muted));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            box.Text = value; box.Dock = DockStyle.Fill;
            if (box == description) { box.Multiline = true; box.Height = 54; box.ScrollBars = ScrollBars.Vertical; }
            fields.Controls.Add(box);
        }
        var buttons = DialogLayout.Buttons(this, "Save", () =>
        {
            if (TitleValue.Length == 0 || !BookmarkRules.IsWebUrl(UrlValue))
            { MessageBox.Show(this, "Enter a title and a valid HTTP or HTTPS URL."); return; }
            DialogResult = DialogResult.OK;
        });
        Controls.Add(fields); Controls.Add(buttons);
        Theme.Apply(this);
    }
}

internal sealed class DuplicateReview : Form
{
    readonly DataGridView grid = new();
    readonly List<List<Bookmark>> groups;
    public HashSet<string> RemoveIds { get; private set; } = new();
    public DuplicateReview(List<List<Bookmark>> groups)
    {
        this.groups = groups;
        DialogLayout.Setup(this, "Review duplicate bookmarks", 880, 530);
        var label = Theme.Label("Check bookmarks to remove. Keep at least one per group. URL fragments are ignored.", 10, Theme.Muted);
        label.Dock = DockStyle.Top; label.Height = 35;
        grid.Dock = DockStyle.Fill; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        Theme.Grid(grid);
        grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Remove", HeaderText = "Remove", FillWeight = 12 });
        foreach (string name in new[] { "Group", "Title", "URL", "Folder", "Source" })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, ReadOnly = true, FillWeight = name == "Group" ? 12 : name == "URL" ? 38 : 22 });
        for (int g = 0; g < groups.Count; g++)
            for (int i = 0; i < groups[g].Count; i++)
            {
                var item = groups[g][i];
                int row = grid.Rows.Add(i > 0, g + 1, item.Title, item.Url, item.Folder, item.Source);
                grid.Rows[row].Tag = (g, item.Id);
            }
        var buttons = DialogLayout.Buttons(this, "Remove checked", Apply);
        Controls.Add(new ThemedGridHost(grid)); Controls.Add(label); Controls.Add(buttons);
        Theme.Apply(this);
    }
    void Apply()
    {
        grid.EndEdit();
        var ids = new HashSet<string>();
        var counts = new int[groups.Count];
        foreach (DataGridViewRow row in grid.Rows)
            if (row.Cells[0].Value is bool selected && selected && row.Tag is ValueTuple<int, string> tag)
            { counts[tag.Item1]++; ids.Add(tag.Item2); }
        for (int i = 0; i < groups.Count; i++)
            if (counts[i] >= groups[i].Count)
            { MessageBox.Show(this, "Keep at least one bookmark in every group."); return; }
        if (ids.Count == 0) { MessageBox.Show(this, "Check at least one bookmark to remove."); return; }
        RemoveIds = ids; DialogResult = DialogResult.OK;
    }
}
