namespace LeafmarkDesktop;

// DataGridView uses a native vertical scrollbar even when its cells are themed.
internal sealed class ThemedGridHost : UserControl
{
    readonly DataGridView grid;
    readonly ThemedVerticalScrollBar scroll = new();
    bool syncing;

    public ThemedGridHost(DataGridView grid)
    {
        this.grid = grid;
        Dock = DockStyle.Fill;
        grid.ScrollBars = ScrollBars.Horizontal;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 16));
        grid.Dock = DockStyle.Fill;
        grid.Margin = Padding.Empty;
        scroll.Dock = DockStyle.Fill;
        scroll.Margin = Padding.Empty;
        layout.Controls.Add(grid, 0, 0);
        layout.Controls.Add(scroll, 1, 0);
        Controls.Add(layout);
        grid.Scroll += (_, _) => Sync();
        grid.SizeChanged += (_, _) => Sync();
        grid.DataBindingComplete += (_, _) => Sync();
        grid.RowsAdded += (_, _) => Sync();
        grid.RowsRemoved += (_, _) => Sync();
        grid.HandleCreated += (_, _) => BeginInvoke((Action)Sync);
        grid.MouseWheel += (_, e) =>
        {
            if (grid.RowCount == 0) return;
            int first = Math.Max(0, grid.FirstDisplayedScrollingRowIndex);
            int steps = Math.Max(1, Math.Abs(e.Delta) / 120) * Math.Max(1, SystemInformation.MouseWheelScrollLines);
            MoveTo(first - Math.Sign(e.Delta) * steps);
            if (e is HandledMouseEventArgs handled) handled.Handled = true;
        };
        scroll.ScrollRequested += (_, _) => MoveTo(scroll.Value);
    }

    void MoveTo(int index)
    {
        if (grid.RowCount == 0 || !grid.IsHandleCreated) return;
        try { grid.FirstDisplayedScrollingRowIndex = Math.Clamp(index, 0, grid.RowCount - 1); }
        catch (InvalidOperationException) { }
        Sync();
    }

    public void Sync()
    {
        if (syncing) return;
        syncing = true;
        try
        {
            int page = Math.Max(1, grid.DisplayedRowCount(false));
            int max = Math.Max(0, grid.RowCount - page);
            scroll.SetRange(max, page, Math.Max(0, grid.FirstDisplayedScrollingRowIndex));
        }
        finally { syncing = false; }
    }
}

internal sealed class ThemedVerticalScrollBar : Control
{
    int maximum, page = 1, value, dragOffset;
    bool dragging, hovering;
    public int Value => value;
    public event EventHandler? ScrollRequested;
    public ThemedVerticalScrollBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AccessibleName = "Bookmark list scroll bar";
        AccessibleRole = AccessibleRole.ScrollBar;
    }
    public void SetRange(int max, int visible, int position)
    {
        maximum = Math.Max(0, max);
        page = Math.Max(1, visible);
        value = Math.Clamp(position, 0, maximum);
        Invalidate();
    }
    Rectangle Thumb()
    {
        int h = ClientSize.Height;
        int size = maximum == 0 ? h : Math.Min(h, Math.Max(24, (int)(h * (double)page / (maximum + page))));
        int top = maximum == 0 ? 0 : (int)((h - size) * (double)value / maximum);
        return new Rectangle(4, top, Math.Max(1, ClientSize.Width - 8), size);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Theme.Paper);
        if (maximum > 0)
        {
            var thumb = Thumb();
            thumb = new Rectangle(thumb.X, thumb.Y + 2, thumb.Width, Math.Max(1, thumb.Height - 4));
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = Math.Min(thumb.Width, thumb.Height);
            if (diameter <= 0) return;
            path.AddArc(thumb.Left, thumb.Top, diameter, diameter, 180, 180);
            path.AddArc(thumb.Left, thumb.Bottom - diameter, diameter, diameter, 0, 180);
            path.CloseFigure();
            using var brush = new SolidBrush(Theme.DarkMode
                ? (hovering || dragging ? Color.FromArgb(164, 188, 169) : Color.FromArgb(134, 157, 140))
                : (hovering || dragging ? Color.FromArgb(100, 132, 108) : Color.FromArgb(124, 151, 130)));
            e.Graphics.FillPath(brush, path);
        }
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering = false; Invalidate(); }
    void Request(int next)
    {
        next = Math.Clamp(next, 0, maximum);
        if (next == value) return;
        value = next;
        Invalidate();
        ScrollRequested?.Invoke(this, EventArgs.Empty);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || maximum == 0) return;
        var thumb = Thumb();
        if (thumb.Contains(e.Location) || (e.Y >= thumb.Top && e.Y < thumb.Bottom))
        { dragging = true; dragOffset = e.Y - thumb.Top; Capture = true; }
        else Request(value + (e.Y < thumb.Top ? -page : page));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        int travel = ClientSize.Height - Thumb().Height;
        if (travel > 0) Request((int)Math.Round((e.Y - dragOffset) * (double)maximum / travel));
    }
    protected override void OnMouseUp(MouseEventArgs e)
    { base.OnMouseUp(e); dragging = false; Capture = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e)
    { base.OnMouseCaptureChanged(e); if (!Capture) dragging = false; }
}
