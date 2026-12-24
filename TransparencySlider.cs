namespace LeafmarkDesktop;

internal sealed class TransparencySlider : Control
{
    int value;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => value;
        set
        {
            int next = Math.Clamp(value, 0, 65);
            if (this.value == next) return;
            this.value = next;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public event EventHandler? ValueChanged;
    public TransparencySlider()
    {
        Height = 34;
        TabStop = true;
        AccessibleName = "Background tint strength";
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
    }
    int TrackWidth => Math.Max(1, ClientSize.Width - 24);
    void SetFromX(int x) => Value = (int)Math.Round(Math.Clamp((x - 12) / (double)TrackWidth, 0, 1) * 65);
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus(); Capture = true; SetFromX(e.X);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    { base.OnMouseMove(e); if (Capture) SetFromX(e.X); }
    protected override void OnMouseUp(MouseEventArgs e)
    { base.OnMouseUp(e); Capture = false; }
    protected override bool IsInputKey(Keys key) => key is Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(key);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) Value -= 1;
        else if (e.KeyCode == Keys.Right) Value += 1;
        else if (e.KeyCode == Keys.Home) Value = 0;
        else if (e.KeyCode == Keys.End) Value = 65;
        else { base.OnKeyDown(e); return; }
        e.Handled = true;
    }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Theme.Paper);
        int y = Height / 2, x = 12 + TrackWidth * value / 65;
        using var track = new Pen(Theme.Line, 5) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
        using var active = new Pen(Theme.Green, 5) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
        using var knob = new SolidBrush(Theme.Green);
        g.DrawLine(track, 12, y, 12 + TrackWidth, y);
        g.DrawLine(active, 12, y, x, y);
        g.FillEllipse(knob, x - 8, y - 8, 16, 16);
        if (Focused) ControlPaint.DrawFocusRectangle(g, ClientRectangle, Theme.Ink, Theme.Paper);
    }
}
