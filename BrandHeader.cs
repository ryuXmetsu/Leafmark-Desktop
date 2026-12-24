namespace LeafmarkDesktop;

internal sealed class BrandHeader : Panel
{
    readonly Control mark;
    public BrandHeader()
    {
        Tag = "sidebar-brand-row";
        BackColor = Color.Transparent;
        Margin = Padding.Empty;
        Size = new Size(236, 56);
        DoubleBuffered = true;
        mark = Theme.LogoMark();
        mark.Dock = DockStyle.Left;
        mark.Margin = Padding.Empty;
        mark.Width = 48;
        Controls.Add(mark);
        AccessibleName = "Leafmark";
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (mark == null) return;
        int left = mark.Right + 4;
        var bounds = new Rectangle(left, 0, Math.Max(0, ClientSize.Width - left - 4), ClientSize.Height);
        if (bounds.Width == 0) return;
        var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.Left | TextFormatFlags.NoPrefix;
        float scale = DeviceDpi / 96f;
        for (float size = 19; size >= 9; size -= .5f)
        {
            // Font size is specified in pixels relative to the desired point size.
            using var displayFont = new Font("Segoe UI", size * 96f / 72f * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            var measured = TextRenderer.MeasureText(e.Graphics, "Leafmark", displayFont, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (measured.Width > bounds.Width || measured.Height > bounds.Height) continue;
            TextRenderer.DrawText(e.Graphics, "Leafmark", displayFont, bounds,
                Theme.DarkMode ? Theme.Lime : Theme.Green, flags);
            break;
        }
    }
}
