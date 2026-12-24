namespace LeafmarkDesktop;

internal sealed class LinkCheckDialog : Form
{
    readonly ProgressBar progress = new() { Dock = DockStyle.Top, Height = 18 };
    readonly Label message = new() { Dock = DockStyle.Top, Height = 38 };
    readonly CancellationTokenSource cancellation = new();
    bool running;
    public List<LinkResult> Results { get; private set; } = new();
    public LinkCheckDialog(List<Bookmark> bookmarks)
    {
        DialogLayout.Setup(this, "Check bookmark links", 520, 190);
        message.Text = "Checking saved links…";
        var cancel = Theme.Button("Cancel");
        cancel.Dock = DockStyle.Bottom;
        cancel.Click += (_, _) => { if (running) cancellation.Cancel(); else Close(); };
        Controls.Add(progress); Controls.Add(message); Controls.Add(cancel);
        Shown += async (_, _) =>
        {
            running = true;
            progress.Maximum = Math.Max(1, bookmarks.Count);
            try
            {
                var reporter = new Progress<int>(n =>
                {
                    if (IsDisposed) return;
                    progress.Value = Math.Min(n, progress.Maximum);
                    message.Text = $"Checked {n} of {bookmarks.Count} links";
                });
                Results = await BookmarkLinkChecker.CheckAsync(bookmarks, reporter, cancellation.Token);
                running = false; DialogResult = DialogResult.OK;
            }
            catch (OperationCanceledException) { running = false; DialogResult = DialogResult.Cancel; }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Link check", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                running = false; DialogResult = DialogResult.Cancel;
            }
            finally { running = false; }
        };
        FormClosing += (_, e) => { if (running) { e.Cancel = true; cancellation.Cancel(); } };
        FormClosed += (_, _) => cancellation.Dispose();
        Theme.Apply(this);
    }
}

internal sealed class LinkReviewDialog : Form
{
    readonly DataGridView grid = new();
    public HashSet<string> RemoveIds { get; private set; } = new();
    public LinkReviewDialog(List<LinkResult> results)
    {
        DialogLayout.Setup(this, "Review link results", 900, 550);
        var label = Theme.Label($"{results.Count(x => x.Status == "Dead")} dead · {results.Count(x => x.Status == "Review")} need review · {results.Count(x => x.Status == "Working")} working", 11, Theme.Muted);
        label.Dock = DockStyle.Top; label.Height = 36;
        grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        Theme.Grid(grid);
        grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Remove", FillWeight = 12 });
        foreach (var title in new[] { "Status", "Title", "URL", "Result" })
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, ReadOnly = true, FillWeight = title == "URL" ? 35 : 20 });
        foreach (var result in results.Where(x => x.Status == "Dead" || x.Status == "Review"))
        {
            int row = grid.Rows.Add(false, result.Status, result.Bookmark.Title, result.Bookmark.Url, result.Detail);
            grid.Rows[row].Tag = result.Bookmark.Id;
        }
        var buttons = DialogLayout.Buttons(this, "Remove checked", () =>
        {
            grid.EndEdit();
            var ids = grid.Rows.Cast<DataGridViewRow>()
                .Where(r => Equals(r.Cells[0].Value, true)).Select(r => (string)r.Tag!).ToHashSet();
            if (ids.Count == 0) { DialogResult = DialogResult.Cancel; return; }
            if (MessageBox.Show(this, $"Remove {ids.Count} bookmarks from the local library?", "Confirm removal",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            RemoveIds = ids; DialogResult = DialogResult.OK;
        });
        Controls.Add(new ThemedGridHost(grid)); Controls.Add(label); Controls.Add(buttons);
        Theme.Apply(this);
    }
}
