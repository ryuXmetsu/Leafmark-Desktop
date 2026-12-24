namespace LeafmarkDesktop;

internal sealed class SearchFrame : Panel
{
    readonly TextBox input;
    readonly Label hint;
    public SearchFrame(TextBox input)
    {
        this.input = input;
        Padding = new Padding(10, 5, 10, 5);
        input.BorderStyle = BorderStyle.None;
        input.Dock = DockStyle.Fill;
        input.PlaceholderText = "";
        hint = new Label { Text = "Search titles, URLs, folders…", AutoSize = false,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Cursor = Cursors.IBeam };
        hint.Click += (_, _) => input.Focus();
        Controls.Add(input);
        Controls.Add(hint);
        hint.BringToFront();
        input.TextChanged += (_, _) => UpdateHint();
        input.GotFocus += (_, _) => UpdateHint();
        input.LostFocus += (_, _) => UpdateHint();
        UpdateHint();
    }
    void UpdateHint() { hint.Visible = input.TextLength == 0 && !input.Focused; }
    public void ApplyTheme()
    {
        BackColor = Theme.Surface;
        input.BackColor = Theme.Surface; input.ForeColor = Theme.Ink;
        hint.BackColor = Theme.Surface; hint.ForeColor = Theme.Muted;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(input.Focused ? Theme.Green : Theme.Line);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

internal sealed class FolderComboBox : ComboBox
{
    public FolderComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using var background = new SolidBrush(selected ? Theme.Green : Theme.Surface);
        e.Graphics.FillRectangle(background, e.Bounds);
        if (e.Index >= 0 && e.Index < Items.Count)
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, e.Bounds,
                selected ? Color.White : Theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
    protected override void WndProc(ref Message m)
    {
        const int WmPaint = 0x000F;
        base.WndProc(ref m);
        if (m.Msg != WmPaint || !IsHandleCreated || SystemInformation.HighContrast) return;
        using var g = Graphics.FromHwnd(Handle);
        using var background = new SolidBrush(Theme.Surface);
        using var border = new Pen(Theme.Line);
        g.FillRectangle(background, ClientRectangle);
        g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        var arrow = new Rectangle(Width - 30, 0, 29, Height);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(9, 0, Math.Max(0, Width - 42), Height),
            Theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        using var pen = new Pen(Theme.Ink, 1.6f);
        int x = arrow.Left + arrow.Width / 2, y = Height / 2;
        g.DrawLines(pen, new[] { new Point(x - 5, y - 2), new Point(x, y + 3), new Point(x + 5, y - 2) });
    }
    protected override void OnSelectedIndexChanged(EventArgs e)
    { base.OnSelectedIndexChanged(e); Invalidate(); }
    protected override void OnDropDownClosed(EventArgs e)
    { base.OnDropDownClosed(e); Invalidate(); }
}
