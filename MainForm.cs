using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace LeafmarkDesktop;

internal static class Theme
{
    const int DwmwaUseImmersiveDarkMode = 20;
    const int DwmwaUseImmersiveDarkModeLegacy = 19;
    const int DwmwaBorderColor = 34;
    const int DwmwaCaptionColor = 35;
    const int DwmwaTextColor = 36;
    static Icon? appIcon;
    public static bool DarkMode { get; set; }
    public static Color Ink => DarkMode ? Color.FromArgb(232, 239, 235) : Color.FromArgb(35, 54, 45);
    public static Color Muted => DarkMode ? Color.FromArgb(181, 194, 185) : Color.FromArgb(78, 93, 82);
    public static Color Dark => DarkMode ? Color.FromArgb(15, 27, 21) : Color.FromArgb(25, 61, 47);
    public static Color Green => DarkMode ? Color.FromArgb(50, 103, 75) : Color.FromArgb(40, 91, 71);
    public static Color Lime => Color.FromArgb(214, 239, 157);
    public static Color Paper => DarkMode ? Color.FromArgb(24, 31, 27) : Color.FromArgb(246, 248, 243);
    public static Color Surface => DarkMode ? Color.FromArgb(33, 43, 37) : Color.White;
    public static Color Line => DarkMode ? Color.FromArgb(61, 75, 65) : Color.FromArgb(207, 220, 207);
    public static Color SidebarText => Color.FromArgb(238, 245, 239);
    public static Color SidebarMuted => Color.FromArgb(188, 207, 191);
    public static Color SidebarButton => DarkMode ? Color.FromArgb(34, 55, 43) : Color.FromArgb(39, 78, 60);
    [DllImport("dwmapi.dll", PreserveSig = true)]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    static extern int SetWindowTheme(IntPtr hwnd, string applicationName, string? idList);
    public static Button Button(string text, bool primary = false)
    {
        var b = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Green : Surface, ForeColor = primary ? Color.White : Ink,
            Padding = new Padding(10, 6, 10, 6), Cursor = Cursors.Hand, Margin = new Padding(3) };
        b.FlatAppearance.BorderColor = primary ? Green : Line;
        if (primary) b.Tag = "primary-button";
        return b;
    }
    public static Label Label(string text, float size, Color color, bool bold = false) =>
        new() { Text = text, AutoSize = true, ForeColor = color,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            Tag = color == Muted ? "muted" : color == Lime ? "brand-name" : null };
    public static Control LogoMark()
    {
        var mark = new Panel { Width = 52, Height = 52, Margin = new Padding(0, 2, 7, 0), BackColor = Color.Transparent, Tag = "logo-mark" };
        mark.Paint += (_, e) => { e.Graphics.TranslateTransform(4, 4); DrawLogo(e.Graphics); };
        return mark;
    }
    public static Icon AppIcon()
    {
        if (appIcon != null) return appIcon;
        using var stream = typeof(Theme).Assembly.GetManifestResourceStream("LeafmarkDesktop.Assets.leafmark.ico") ?? throw new InvalidOperationException("Missing application icon.");
        appIcon = new Icon(stream);
        return appIcon;
    }
    static void DrawLogo(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var dark = new Pen(Color.FromArgb(23, 62, 48), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var handleEdge = new Pen(Color.FromArgb(150, 186, 126), 8) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(handleEdge, 29, 29, 41, 41);
        g.DrawLine(dark, 29, 29, 41, 41);
        using var lens = new SolidBrush(Color.FromArgb(247, 248, 242));
        using var contrast = new Pen(Color.FromArgb(214, 239, 157), 5);
        using var ring = new Pen(Color.FromArgb(47, 105, 75), 3);
        g.DrawEllipse(contrast, 1, 1, 33, 33);
        g.FillEllipse(lens, 2, 2, 31, 31); g.DrawEllipse(ring, 2, 2, 31, 31);
        using var spiralPen = new Pen(Color.FromArgb(170, 197, 165), 1.1f);
        using var spiral = new GraphicsPath();
        spiral.AddBezier(18, 18, 18, 14, 24, 15, 24, 19);
        spiral.AddBezier(24, 19, 24, 25, 15, 25, 13, 19);
        spiral.AddBezier(13, 19, 11, 12, 22, 9, 27, 16);
        g.DrawPath(spiralPen, spiral);
        using var medallion = new SolidBrush(Color.FromArgb(234, 241, 220));
        using var border = new Pen(Color.FromArgb(201, 218, 191), .7f) { DashPattern = new float[] { 1, 2 } };
        g.FillEllipse(medallion, 11, 11, 14, 14); g.DrawEllipse(border, 11, 11, 14, 14);
        var points = new PointF[10];
        for (var i = 0; i < points.Length; i++)
        {
            var angle = -Math.PI / 2 + i * Math.PI / 5;
            var radius = i % 2 == 0 ? 8.2f : 3.8f;
            points[i] = new PointF(18 + (float)Math.Cos(angle) * radius, 18 + (float)Math.Sin(angle) * radius);
        }
        using var star = new SolidBrush(Color.FromArgb(190, 225, 133));
        using var outline = new Pen(Color.FromArgb(46, 101, 74), .7f);
        g.FillPolygon(star, points); g.DrawPolygon(outline, points);
    }
    public static void Grid(DataGridView grid)
    {
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Line;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = DarkMode ? Color.FromArgb(39, 52, 44) : Color.FromArgb(232, 240, 226);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        grid.ColumnHeadersHeight = 44;
        grid.RowTemplate.Height = 44;
        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.SelectionBackColor = DarkMode ? Color.FromArgb(56, 79, 63) : Color.FromArgb(218, 235, 197);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.AlternatingRowsDefaultCellStyle.BackColor = DarkMode ? Color.FromArgb(29, 39, 33) : Color.FromArgb(248, 250, 246);
        grid.RowHeadersVisible = false;
    }
    public static void Apply(Control root)
    {
        root.BackColor = Paper;
        root.ForeColor = Ink;
        if (root is Form form) ApplyWindowChrome(form);
        ApplyChildren(root);
    }
    public static void ApplyWindowChrome(Form form)
    {
        if (!form.IsHandleCreated || SystemInformation.HighContrast) return;
        try
        {
            int dark = DarkMode ? 1 : 0;
            if (DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkModeLegacy, ref dark, sizeof(int));
            int caption = ColorTranslator.ToWin32(DarkMode ? Paper : Color.FromArgb(246, 248, 243));
            int text = ColorTranslator.ToWin32(DarkMode ? Ink : Color.FromArgb(35, 54, 45));
            int border = ColorTranslator.ToWin32(DarkMode ? Line : Color.FromArgb(207, 220, 207));
            DwmSetWindowAttribute(form.Handle, DwmwaCaptionColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(form.Handle, DwmwaTextColor, ref text, sizeof(int));
            DwmSetWindowAttribute(form.Handle, DwmwaBorderColor, ref border, sizeof(int));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }
    static void ApplyChildren(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            var role = control.Tag as string;
            if (role == "sidebar")
            { control.BackColor = Dark; control.ForeColor = SidebarText; }
            else if (role == "sidebar-brand-row")
            { control.BackColor = Color.Transparent; control.ForeColor = SidebarText; }
            else if (role == "logo-mark")
            { control.BackColor = Color.Transparent; }
            else if (role == "sidebar-button" && control is Button sideButton)
            {
                sideButton.BackColor = SidebarButton; sideButton.ForeColor = SidebarText;
                sideButton.FlatAppearance.BorderColor = DarkMode ? Color.FromArgb(57, 78, 64) : Color.FromArgb(62, 99, 75);
            }
            else if (role == "sidebar-muted")
            { control.BackColor = Color.Transparent; control.ForeColor = SidebarMuted; }
            else if (role == "sidebar-toggle")
            { control.BackColor = Color.Transparent; control.ForeColor = SidebarText; }
            else if (role == "theme-toggle")
            { control.BackColor = Color.Transparent; control.ForeColor = Ink; }
            else if (role == "brand-name")
            { control.BackColor = Color.Transparent; control.ForeColor = Lime; }
            else if (role == "muted")
            { control.BackColor = Color.Transparent; control.ForeColor = Muted; }
            else if (role == "primary-button" && control is Button primary)
            { primary.BackColor = Green; primary.ForeColor = Color.White; primary.FlatAppearance.BorderColor = Green; }
            else if (control is Button button)
            { button.BackColor = Surface; button.ForeColor = Ink; button.FlatAppearance.BorderColor = Line; }
            else if (control is TextBox || control is ComboBox || control is CheckedListBox)
            { control.BackColor = Surface; control.ForeColor = Ink; }
            else if (control is DataGridView grid)
            { Grid(grid); }
            else if (control is Label)
            { control.BackColor = Color.Transparent; control.ForeColor = Ink; }
            else
            { control.BackColor = Paper; control.ForeColor = Ink; }
            if (control is SearchFrame searchFrame) searchFrame.ApplyTheme();
            if (control is FolderComboBox) control.Invalidate();
            if (control is ThemedVerticalScrollBar) control.Invalidate();
            if (control is ScrollableControl scrollable && scrollable.IsHandleCreated)
            {
                try { SetWindowTheme(scrollable.Handle, DarkMode ? "DarkMode_Explorer" : "Explorer", null); }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
            }
            if (control is not DataGridView && control is not SearchFrame) ApplyChildren(control);
        }
    }
}

public sealed class MainForm : Form
{
    static readonly HttpClient UpdateClient = CreateUpdateClient();
    readonly DataGridView grid = new();
    readonly TextBox search = new();
    readonly FolderComboBox folders = new();
    readonly CheckBox darkModeToggle = new();
    readonly Label stats = Theme.Label("", 11, Theme.Muted);
    readonly Label status = Theme.Label("", 9, Theme.Muted);
    readonly Stack<List<Bookmark>> undo = new();
    List<Bookmark> library = new();
    bool refreshing;
    bool checkingUpdates;
    readonly List<Button> actions = new();
    static HttpClient CreateUpdateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("LeafmarkDesktop", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
    public MainForm()
    {
        Theme.DarkMode = AppSettings.LoadDarkMode();
        Text = "Leafmark Desktop";
        Icon = Theme.AppIcon();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10.5f);
        BackColor = Theme.Paper;
        ForeColor = Theme.Ink;
        MinimumSize = new Size(850, 520);
        Size = new Size(1120, 690);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(BuildSidebar(), 0, 0);
        layout.Controls.Add(BuildMain(), 1, 0);
        Controls.Add(layout);
        Theme.Apply(this);
        Load += (_, _) =>
        {
            try { library = LibraryStore.Load(); RefreshLibrary(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The local library could not be opened. Its file has been left unchanged.\n\n" + ex.Message,
                    "Leafmark Desktop", MessageBoxButtons.OK, MessageBoxIcon.Error);
                BeginInvoke(new Action(Close));
            }
        };
        Shown += (_, _) => Theme.Apply(this);
        KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.F) { search.Focus(); search.SelectAll(); e.SuppressKeyPress = true; }
            if (e.Control && e.KeyCode == Keys.Z && !search.Focused) { Undo(); e.SuppressKeyPress = true; }
        };
    }
    Control BuildSidebar()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, BackColor = Theme.Dark, Padding = new Padding(12, 12, 10, 8), Tag = "sidebar" };
        var brand = new FlowLayoutPanel { Width = 280, Height = 56, WrapContents = false, Margin = new Padding(0), BackColor = Color.Transparent, FlowDirection = FlowDirection.LeftToRight, Tag = "sidebar-brand-row" };
        brand.Controls.Add(Theme.LogoMark());
        brand.Controls.Add(Theme.Label("Leafmark", 23, Theme.Lime, true));
        panel.Controls.Add(brand);
        var sub = Theme.Label("DESKTOP", 10, Theme.SidebarMuted, true); sub.Tag = "sidebar-muted";
        sub.Margin = new Padding(3, 0, 0, 8); panel.Controls.Add(sub);
        void Section(string text)
        {
            var label = Theme.Label(text, 10, Theme.SidebarMuted, true);
            label.Tag = "sidebar-muted";
            label.Margin = new Padding(3, 6, 0, 2); panel.Controls.Add(label);
        }
        void Side(string text, Action action)
        {
            var b = Theme.Button(text);
            b.AutoSize = false; b.Width = 280; b.Height = 50; b.MinimumSize = new Size(280, 50); b.Font = new Font("Segoe UI", 11f); b.TextAlign = ContentAlignment.MiddleLeft; b.AutoEllipsis = false;
            b.BackColor = Color.FromArgb(39, 78, 60); b.ForeColor = Color.White;
            b.FlatAppearance.BorderColor = Color.FromArgb(62, 99, 75);
            b.Tag = "sidebar-button";
            b.Click += (_, _) => action(); panel.Controls.Add(b);
        }
        Section("IMPORT");
        Side("Browser profiles", ImportBrowsers);
        Side("Firefox backup file", ImportFirefoxFile);
        Side("Bookmark files", ImportFiles);
        Section("ORGANIZE");
        Side("Find duplicates", ReviewDuplicates);
        Side("Move to folder", MoveSelected);
        Side("Flatten folders", FlattenFolders);
        Side("Auto tag & describe", EnrichBookmarks);
        Side("Edit bookmark", EditSelected);
        Side("Remove selected", RemoveSelected);
        Section("LIBRARY");
        Side("Export HTML", Export);
        Side("Undo last change", Undo);
        Side("Check for updates", CheckForUpdates);
        darkModeToggle.Text = "Dark mode";
        darkModeToggle.AutoSize = true;
        darkModeToggle.Checked = Theme.DarkMode;
        darkModeToggle.Margin = new Padding(0, 5, 0, 0);
        darkModeToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        darkModeToggle.Tag = "theme-toggle";
        darkModeToggle.CheckedChanged += (_, _) =>
        {
            Theme.DarkMode = darkModeToggle.Checked;
            try { AppSettings.SaveDarkMode(Theme.DarkMode); }
            catch (Exception ex) { MessageBox.Show(this, "The theme preference could not be saved.\n\n" + ex.Message, "Dark mode", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            Theme.Apply(this);
        };
        var local = Theme.Label("●  Stored on this device", 9, Theme.SidebarMuted); local.Tag = "sidebar-muted";
        local.Margin = new Padding(3, 8, 0, 0); panel.Controls.Add(local);
        return panel;
    }
    async void CheckForUpdates()
    {
        if (checkingUpdates) return;
        checkingUpdates = true;
        UseWaitCursor = true;
        try
        {
            using var response = await UpdateClient.GetAsync("https://api.github.com/repos/ryuXmetsu/Leafmark-Desktop/releases/latest");
            response.EnsureSuccessStatusCode();
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = document.RootElement;
            var tag = root.GetProperty("tag_name").GetString() ?? "";
            var releaseUrl = root.GetProperty("html_url").GetString() ?? "";
            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest))
                throw new InvalidOperationException("GitHub returned a release version Leafmark could not read.");
            if (!Uri.TryCreate(releaseUrl, UriKind.Absolute, out var releaseUri) ||
                releaseUri.Host != "github.com" ||
                !releaseUri.AbsolutePath.StartsWith("/ryuXmetsu/Leafmark-Desktop/releases/tag/", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("GitHub returned an invalid release download link.");

            var current = typeof(MainForm).Assembly.GetName().Version ?? new Version(0, 0, 0);
            var currentLabel = $"{current.Major}.{current.Minor}.{Math.Max(0, current.Build)}";
            if (latest <= current)
            {
                MessageBox.Show(this, $"Leafmark Desktop is up to date (v{currentLabel}).", "Check for updates",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var choice = MessageBox.Show(this,
                $"Leafmark Desktop v{latest} is available. You have v{currentLabel}.\n\nOpen the release page to download and install the update?",
                "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (choice == DialogResult.Yes)
                Process.Start(new ProcessStartInfo(releaseUri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Leafmark Desktop could not check for updates. Check your internet connection and try again.\n\n" + ex.Message,
                "Check for updates", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
            checkingUpdates = false;
        }
    }
    Control BuildMain()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 22, 24, 16),
            ColumnCount = 1, RowCount = 5 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 83));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Paper };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 76));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        heading.Controls.Add(Theme.Label("Bookmark library", 26, Theme.Ink, true));
        heading.Controls.Add(stats);
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(darkModeToggle, 1, 0);
        panel.Controls.Add(header, 0, 0);
        var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        search.Dock = DockStyle.Fill; search.Margin = new Padding(0, 8, 8, 8);
        search.PlaceholderText = "Search titles, URLs, folders…";
        search.TextChanged += (_, _) => RefreshLibrary();
        folders.Dock = DockStyle.Fill; folders.DropDownStyle = ComboBoxStyle.DropDownList;
        folders.Margin = new Padding(0, 8, 0, 8);
        folders.SelectedIndexChanged += (_, _) => { if (!refreshing) BindRows(); };
        var searchFrame = new SearchFrame(search) { Dock = DockStyle.Fill, Margin = new Padding(0, 8, 8, 8) };
        filters.Controls.Add(searchFrame, 0, 0); filters.Controls.Add(folders, 1, 0);
        panel.Controls.Add(filters, 0, 1);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        var import = Theme.Button("+ Import profiles", true);
        import.Click += (_, _) => ImportBrowsers();
        var dedupe = Theme.Button("Review duplicates");
        dedupe.Click += (_, _) => ReviewDuplicates();
        var enrich = Theme.Button("✦ Auto tags & descriptions");
        enrich.Click += (_, _) => EnrichBookmarks();
        var flatten = Theme.Button("Flatten folders");
        flatten.Click += (_, _) => FlattenFolders();
        bar.Controls.Add(import); bar.Controls.Add(dedupe); bar.Controls.Add(enrich); bar.Controls.Add(flatten);
        panel.Controls.Add(bar, 0, 2);
        grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false; grid.MultiSelect = true; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoGenerateColumns = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        Theme.Grid(grid);
        foreach (var (property, title, weight) in new[] { ("Title", "Title", 22f), ("Url", "URL", 31f), ("Description", "Description", 25f), ("TagsText", "Tags", 18f), ("Folder", "Folder", 16f), ("Source", "Source", 14f) })
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = title, FillWeight = weight, MinimumWidth = 65 });
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        panel.Controls.Add(new ThemedGridHost(grid), 0, 3);
        status.Margin = new Padding(0, 7, 0, 0); panel.Controls.Add(status, 0, 4);
        return panel;
    }
    List<Bookmark> Selected() => grid.SelectedRows.Cast<DataGridViewRow>()
        .Select(r => r.DataBoundItem).OfType<Bookmark>().ToList();
    void RefreshLibrary()
    {
        refreshing = true;
        string? previous = folders.SelectedItem as string;
        folders.Items.Clear(); folders.Items.Add("All folders");
        foreach (string folder in library.Select(x => x.Folder).Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x))
            folders.Items.Add(folder);
        folders.SelectedItem = previous != null && folders.Items.Contains(previous) ? previous : "All folders";
        refreshing = false;
        int groups = BookmarkRules.Duplicates(library).Count;
        stats.Text = library.Count + " bookmarks   ·   " + library.Select(x => x.Folder).Distinct().Count() + " folders   ·   " + groups + " duplicate groups";
        BindRows();
    }
    void BindRows()
    {
        if (refreshing) return;
        string q = search.Text.Trim();
        string? folder = folders.SelectedItem as string;
        var rows = library.Where(x => (folder == null || folder == "All folders" || x.Folder == folder) &&
            (q.Length == 0 || (x.Title + " " + x.Url + " " + x.Description + " " + string.Join(" ", x.Tags) + " " + x.Folder + " " + x.Source).Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
        grid.DataSource = rows;
        status.Text = "Showing " + rows.Count + " of " + library.Count + " bookmarks   ·   Ctrl+F to search";
    }
    void Change(Action change)
    {
        var snapshot = library.Select(x => new Bookmark { Id=x.Id, Title=x.Title, Url=x.Url, Folder=x.Folder, Source=x.Source, Added=x.Added, Description=x.Description, Tags=x.Tags.ToList() }).ToList();
        try
        {
            change(); LibraryStore.Save(library); undo.Push(snapshot);
            if (undo.Count > 20) { var recent = undo.Take(20).Reverse().ToArray(); undo.Clear(); foreach (var s in recent) undo.Push(s); }
            RefreshLibrary();
        }
        catch (Exception ex) { library = snapshot; RefreshLibrary(); Error(ex); }
    }
    void Error(Exception ex) => MessageBox.Show(this, ex.Message, "Leafmark Desktop", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    void Undo()
    {
        if (undo.Count == 0) { status.Text = "Nothing to undo."; return; }
        var prior = undo.Peek();
        try { LibraryStore.Save(prior); library = undo.Pop(); RefreshLibrary(); status.Text = "Last change undone."; }
        catch (Exception ex) { Error(ex); }
    }
    async void ImportBrowsers()
    {
        var profiles = BrowserImport.Discover();
        if (profiles.Count == 0) { MessageBox.Show(this, "No supported browser profiles were found. You can import bookmark files instead."); return; }
        using var picker = new ProfilePicker(profiles);
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        var selected = picker.SelectedProfiles;
        await ImportBatch(() => selected.Select(p =>
        {
            try { return (BrowserImport.Read(p), ""); }
            catch (Exception ex) { return (new List<Bookmark>(), p + ": " + ex.Message); }
        }).ToList());
    }
    async void ImportFiles()
    {
        using var dialog = new OpenFileDialog { Title = "Import bookmark files", Multiselect = true,
            Filter = "Bookmark exports (*.html;*.htm;*.json)|*.html;*.htm;*.json|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var files = dialog.FileNames;
        await ImportBatch(() => files.Select(file =>
        {
            try { return (BookmarkFiles.Read(file), ""); }
            catch (Exception ex) { return (new List<Bookmark>(), Path.GetFileName(file) + ": " + ex.Message); }
        }).ToList());
    }
    async void ImportFirefoxFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Import Firefox bookmark backup",
            Multiselect = true,
            Filter = "Firefox bookmark backups (*.jsonlz4;*.json;*.html;*.htm)|*.jsonlz4;*.json;*.html;*.htm|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var files = dialog.FileNames;
        await ImportBatch(() => files.Select(file =>
        {
            try { return (BookmarkFiles.Read(file), ""); }
            catch (Exception ex) { return (new List<Bookmark>(), Path.GetFileName(file) + ": " + ex.Message); }
        }).ToList());
    }
    async Task ImportBatch(Func<List<(List<Bookmark>, string)>> read)
    {
        Enabled = false; status.Text = "Reading bookmarks…"; UseWaitCursor = true;
        try
        {
            var batches = await Task.Run(read);
            var imported = batches.SelectMany(b => b.Item1).ToList();
            var errors = batches.Select(b => b.Item2).Where(s => s.Length > 0).ToArray();
            if (imported.Count > 0) Change(() => library.AddRange(imported));
            status.Text = "Imported " + imported.Count + " bookmarks.";
            if (errors.Length > 0) MessageBox.Show(this, string.Join("\n", errors), "Some imports failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex) { Error(ex); }
        finally { Enabled = true; UseWaitCursor = false; }
    }
    void ReviewDuplicates()
    {
        var groups = BookmarkRules.Duplicates(library);
        if (groups.Count == 0) { MessageBox.Show(this, "No duplicate URLs found."); return; }
        using var dialog = new DuplicateReview(groups);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var ids = dialog.RemoveIds;
        if (ids.Count > 0) Change(() => library.RemoveAll(x => ids.Contains(x.Id)));
    }
    void MoveSelected()
    {
        var selected = Selected(); if (selected.Count == 0) return;
        using var input = new TextPrompt("Move to folder", "Folder path (use / between levels). Leave empty for root.", selected.Count == 1 ? selected[0].Folder : "");
        if (input.ShowDialog(this) == DialogResult.OK)
            Change(() => { foreach (var item in selected) item.Folder = input.Value.Trim(); });
    }
    void FlattenFolders()
    {
        int count = library.Count(x => !string.IsNullOrWhiteSpace(x.Folder));
        if (count == 0) { status.Text = "All bookmarks are already in one place."; return; }
        if (MessageBox.Show(this, $"Remove folder paths from {count} bookmarks? The bookmarks and their metadata will stay in your library.",
            "Flatten folders", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Change(() => { foreach (var item in library) item.Folder = ""; });
        status.Text = $"Flattened folders for {count} bookmarks.";
    }
    void EnrichBookmarks()
    {
        var target = Selected();
        if (target.Count == 0) target = library;
        int missing = target.Count(x => string.IsNullOrWhiteSpace(x.Description) || x.Tags.Count == 0);
        if (missing == 0) { status.Text = "Selected bookmarks already have descriptions and tags."; return; }
        if (MessageBox.Show(this,
            $"Generate local suggestions for missing descriptions and tags on {missing} bookmarks? Existing descriptions and tags will be kept.",
            "Auto tags and descriptions", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Change(() => BookmarkEnrichment.FillMissing(target));
        status.Text = $"Added descriptions or tags to {missing} bookmarks.";
    }
    void EditSelected()
    {
        var selected = Selected(); if (selected.Count != 1) { status.Text = "Select one bookmark to edit."; return; }
        var item = selected[0];
        using var editor = new BookmarkEditor(item);
        if (editor.ShowDialog(this) == DialogResult.OK)
            Change(() => { item.Title = editor.TitleValue; item.Url = editor.UrlValue; item.Folder = editor.FolderValue;
                item.Description = editor.DescriptionValue; item.Tags = editor.TagsValue; });
    }
    void RemoveSelected()
    {
        var selected = Selected(); if (selected.Count == 0) return;
        if (MessageBox.Show(this, "Remove " + selected.Count + " selected bookmarks from the local library?", "Remove bookmarks",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            var ids = selected.Select(x => x.Id).ToHashSet();
            Change(() => library.RemoveAll(x => ids.Contains(x.Id)));
        }
    }
    void Export()
    {
        using var dialog = new SaveFileDialog { Title = "Export cleaned bookmarks", Filter = "Bookmark HTML (*.html)|*.html",
            FileName = "leafmark-bookmarks.html" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { BookmarkHtml.Write(dialog.FileName, library); status.Text = "Exported " + library.Count + " bookmarks."; }
        catch (Exception ex) { Error(ex); }
    }
}
