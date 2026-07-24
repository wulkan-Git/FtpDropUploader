using System.Drawing.Drawing2D;

namespace FtpDropUploader.Ui;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(11, 17, 32);
    public static readonly Color Surface = Color.FromArgb(17, 26, 47);
    public static readonly Color SurfaceLight = Color.FromArgb(24, 35, 59);
    public static readonly Color Border = Color.FromArgb(41, 55, 82);
    public static readonly Color Accent = Color.FromArgb(91, 140, 255);
    public static readonly Color AccentHover = Color.FromArgb(116, 160, 255);
    public static readonly Color Text = Color.FromArgb(244, 247, 252);
    public static readonly Color Muted = Color.FromArgb(157, 170, 197);
    public static readonly Color Success = Color.FromArgb(61, 220, 151);
    public static readonly Color Danger = Color.FromArgb(255, 107, 122);
    public static readonly Color Warning = Color.FromArgb(255, 191, 94);

    public static Button CreateButton(string text, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = false,
            Height = 40,
            Width = 132,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            BackColor = primary ? Accent : SurfaceLight,
            ForeColor = Text,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            TabStop = true
        };

        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Accent : Border;
        button.FlatAppearance.MouseOverBackColor = primary ? AccentHover : Color.FromArgb(33, 46, 73);
        button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(72, 119, 224) : Color.FromArgb(28, 40, 64);
        button.Resize += (_, _) => ApplyRoundedRegion(button, 10);
        ApplyRoundedRegion(button, 10);
        return button;
    }

    public static TextBox CreateTextBox(bool password = false)
    {
        return new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = SurfaceLight,
            ForeColor = Text,
            Font = new Font("Segoe UI", 10F),
            UseSystemPasswordChar = password,
            Margin = new Padding(0, 4, 0, 12)
        };
    }

    public static Label CreateLabel(string text, float size = 10F, FontStyle style = FontStyle.Regular)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = Text,
            Font = new Font("Segoe UI", size, style)
        };
    }

    public static void ApplyRoundedRegion(Control control, int radius)
    {
        if (control.Width <= 0 || control.Height <= 0)
            return;

        using var path = RoundedRectangle(new Rectangle(0, 0, control.Width, control.Height), radius);
        control.Region?.Dispose();
        control.Region = new Region(path);
    }

    public static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
