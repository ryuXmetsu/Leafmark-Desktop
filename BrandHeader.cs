namespace LeafmarkDesktop;

internal sealed class BrandHeader : Panel
{
    readonly Label name;
    readonly Control mark;
    float fittedSize = 19;
    public BrandHeader()
    {
        Tag = "sidebar-brand-row";
        BackColor = Color.Transparent;
        Margin = Padding.Empty;
        Height = 56;
        mark = Theme.LogoMark();
        mark.Dock = DockStyle.Left;
        mark.Margin = Padding.Empty;
        mark.Width = 48;
        name = Theme.Label("Leafmark", fittedSize, Theme.Lime, true);
        name.AutoSize = false;
        name.Dock = DockStyle.Fill;
        name.Margin = Padding.Empty;
        name.TextAlign = ContentAlignment.MiddleLeft;
        name.UseMnemonic = false;
        name.AutoEllipsis = false;
        Controls.Add(name);
        Controls.Add(mark);
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (name == null || mark == null) return;
        int available = Math.Max(1, ClientSize.Width - mark.Width - 4);
        float size = 19;
        while (size > 11)
        {
            using var candidate = new Font("Segoe UI Variable", size, FontStyle.Bold);
            int width = TextRenderer.MeasureText(name.Text, candidate, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
            if (width <= available) break;
            size -= .5f;
        }
        if (Math.Abs(size - fittedSize) < .1f) return;
        fittedSize = size;
        var old = name.Font;
        name.Font = new Font("Segoe UI Variable", size, FontStyle.Bold);
        old.Dispose();
    }
}
