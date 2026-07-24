using System.Drawing.Drawing2D;

namespace FtpDropUploader.Ui;

internal sealed class DropZonePanel : Panel
{
    public DropZonePanel()
    {
        DoubleBuffered = true;
        BackColor = Theme.Surface;
        AllowDrop = true;
        Padding = new Padding(24);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rectangle = ClientRectangle;
        rectangle.Inflate(-2, -2);

        using var path = Theme.RoundedRectangle(rectangle, 18);
        using var pen = new Pen(Theme.Accent, 2)
        {
            DashStyle = DashStyle.Dash,
            DashPattern = [5, 4]
        };
        e.Graphics.DrawPath(pen, path);
    }
}
