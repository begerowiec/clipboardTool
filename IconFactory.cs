namespace ClipboardTool;

internal static class IconFactory
{
    public static Icon CreateClipboardIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var boardBrush = new SolidBrush(Color.FromArgb(255, 90, 130, 200));
            using var bodyBrush = new SolidBrush(Color.White);
            using var pen = new Pen(Color.FromArgb(255, 60, 90, 140), 1.5f);
            using var clipBrush = new SolidBrush(Color.FromArgb(255, 70, 100, 160));

            // Clipboard body
            var bodyRect = new Rectangle(5, 4, 22, 26);
            g.FillRectangle(boardBrush, bodyRect);
            g.DrawRectangle(pen, bodyRect);

            var innerRect = new Rectangle(8, 8, 16, 19);
            g.FillRectangle(bodyBrush, innerRect);

            // Clip at the top
            var clipRect = new Rectangle(11, 2, 10, 5);
            g.FillRectangle(clipBrush, clipRect);

            // Lines representing text
            using var linePen = new Pen(Color.FromArgb(255, 150, 160, 180), 1.6f);
            g.DrawLine(linePen, 10, 13, 21, 13);
            g.DrawLine(linePen, 10, 17, 21, 17);
            g.DrawLine(linePen, 10, 21, 18, 21);
        }

        var hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }
}
