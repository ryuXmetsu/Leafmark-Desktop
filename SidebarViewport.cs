namespace LeafmarkDesktop;

// The sidebar scrolls with the wheel and keyboard without a visible scrollbar.
internal sealed class SidebarViewport : UserControl
{
    readonly FlowLayoutPanel content;
    int offset;
    bool layingOut;
    public SidebarViewport(FlowLayoutPanel content)
    {
        this.content = content;
        Dock = DockStyle.Fill;
        content.AutoScroll = false;
        content.Dock = DockStyle.None;
        content.Margin = Padding.Empty;
        Controls.Add(content);
        MouseWheel += Wheel;
        foreach (Control child in content.Controls) Attach(child);
        content.MouseWheel += Wheel;
        Resize += (_, _) => ArrangeContent();
    }
    void Attach(Control child)
    {
        child.MouseWheel += Wheel;
        child.Enter += (_, _) =>
        {
            int top = child.Top + offset;
            if (child.Top < 0) offset = top;
            else if (child.Bottom > ClientSize.Height) offset += child.Bottom - ClientSize.Height;
            ArrangeContent();
        };
    }
    void Wheel(object? sender, MouseEventArgs e)
    {
        offset -= Math.Sign(e.Delta) * Math.Max(36, Font.Height * 3);
        ArrangeContent();
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
    }
    void ArrangeContent()
    {
        if (layingOut || ClientSize.Width < 40) return;
        layingOut = true;
        try
        {
            int height = content.Padding.Vertical + content.Controls.Cast<Control>()
                .Sum(c => c.Height + c.Margin.Vertical);
            int width = ClientSize.Width;
            content.SuspendLayout();
            foreach (Control child in content.Controls)
                if (child is Button || Equals(child.Tag, "sidebar-brand-row"))
                {
                    child.MinimumSize = Size.Empty;
                    child.Width = Math.Max(40, width - content.Padding.Horizontal - child.Margin.Horizontal);
                    if (child is Button) child.MinimumSize = new Size(0, child.Height);
                }
            content.SetBounds(0, -Math.Clamp(offset, 0, Math.Max(0, height - ClientSize.Height)), width, Math.Max(height, ClientSize.Height));
            content.ResumeLayout();
            offset = Math.Clamp(offset, 0, Math.Max(0, height - ClientSize.Height));
            content.Top = -offset;
        }
        finally { layingOut = false; }
    }
    protected override void OnVisibleChanged(EventArgs e)
    { base.OnVisibleChanged(e); if (Visible) ArrangeContent(); }
    protected override void OnHandleCreated(EventArgs e)
    { base.OnHandleCreated(e); BeginInvoke((Action)ArrangeContent); }
}
