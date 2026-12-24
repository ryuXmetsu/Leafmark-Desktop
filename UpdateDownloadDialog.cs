namespace LeafmarkDesktop;

internal sealed class UpdateDownloadDialog : Form
{
    readonly Label message = new();
    readonly ProgressBar progress = new();
    public Exception? Failure { get; private set; }
    public UpdateDownloadDialog(DesktopUpdater.Release release)
    {
        DialogLayout.Setup(this, "Download update", 530, 205);
        ControlBox = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Padding = new Padding(8, 8, 8, 12), AutoSize = false };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        message.Text = $"Downloading update… 0%";
        message.AutoSize = true;
        message.Font = new Font("Segoe UI Variable", 11);
        message.Margin = new Padding(0, 0, 0, 10);
        progress.Dock = DockStyle.Fill;
        progress.Margin = new Padding(0, 2, 0, 4);
        layout.Controls.Add(message, 0, 0);
        layout.Controls.Add(progress, 0, 1);
        Controls.Add(layout);
        Theme.Apply(this);
        Shown += async (_, _) =>
        {
            try
            {
                var reporter = new Progress<int>(n =>
                {
                    if (IsDisposed) return;
                    int percent = Math.Clamp(n, 0, 100);
                    progress.Value = percent;
                    message.Text = $"Downloading update… {percent}%";
                });
                await DesktopUpdater.DownloadAndInstallAsync(release, reporter);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { Failure = ex; DialogResult = DialogResult.Cancel; }
        };
    }
}
