using System.Drawing.Drawing2D;

namespace LeafmarkDesktop;

internal sealed class FluentButton : Button
{
    public FluentButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(ThemeBackground.Resolve(Parent));
        var bounds = new Rectangle(1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3));
        int r = Math.Min(8, Math.Min(bounds.Width, bounds.Height) / 2);
        using var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, r * 2, r * 2, 180, 90);
        path.AddArc(bounds.Right - r * 2, bounds.Top, r * 2, r * 2, 270, 90);
        path.AddArc(bounds.Right - r * 2, bounds.Bottom - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(BackColor);
        using var border = new Pen(Focused ? Theme.Green : FlatAppearance.BorderColor);
        g.FillPath(brush, path); g.DrawPath(border, path);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
            (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, Text, Font, Rectangle.Inflate(bounds, -10, 0), Enabled ? ForeColor : Theme.Muted, flags);
    }
}

internal sealed class FluentToggle : CheckBox
{
    public FluentToggle()
    {
        AutoSize = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = TextRenderer.MeasureText(Text, Font);
        return new Size(size.Width + 48, Math.Max(28, size.Height + 6));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(ThemeBackground.Resolve(Parent));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int y = (Height - 20) / 2;
        using var track = new SolidBrush(Checked ? Theme.Green : Theme.Line);
        g.FillEllipse(track, 1, y, 20, 20); g.FillEllipse(track, 21, y, 20, 20);
        g.FillRectangle(track, 11, y, 20, 20);
        using var knob = new SolidBrush(Checked ? Color.White : Theme.Muted);
        g.FillEllipse(knob, Checked ? 24 : 4, y + 3, 14, 14);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(48, 0, Math.Max(0, Width - 48), Height),
            ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }
}

internal static class ThemeBackground
{
    public static Color Resolve(Control? control)
    {
        while (control != null)
        {
            if (control.BackColor.A == 255) return control.BackColor;
            control = control.Parent;
        }
        return Theme.Paper;
    }
}