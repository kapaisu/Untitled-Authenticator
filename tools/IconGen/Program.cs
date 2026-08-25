using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

var outDir = args.Length > 0 ? args[0] : "out";
Directory.CreateDirectory(outDir);

int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
var pngs = new byte[sizes.Length][];

for (int i = 0; i < sizes.Length; i++)
{
    pngs[i] = RenderIcon(sizes[i]);
    File.WriteAllBytes(Path.Combine(outDir, $"icon-{sizes[i]}.png"), pngs[i]);
}

var icoPath = Path.Combine(outDir, "app.ico");
WriteIco(icoPath, sizes, pngs);
Console.WriteLine("wrote " + icoPath);

var bannerPath = Path.Combine(outDir, "banner.png");
File.WriteAllBytes(bannerPath, RenderBanner(1600, 380));
Console.WriteLine("wrote " + bannerPath);
return 0;

static byte[] RenderIcon(int size)
{
    var visual = new DrawingVisual();
    using (var dc = visual.RenderOpen())
    {
        double s = size;
        double r = s * 0.22;
        var bg = new SolidColorBrush(Color.FromRgb(0x19, 0x1B, 0x1E));
        var fg = new SolidColorBrush(Color.FromRgb(0xF5, 0xF5, 0xF7));
        var accent = new SolidColorBrush(Color.FromRgb(0x39, 0xA8, 0x6B));

        dc.DrawRoundedRectangle(bg, null, new Rect(0, 0, s, s), r, r);

        var cx = s / 2.0;
        var cy = s / 2.0;
        var arcR = s * 0.34;
        var stroke = Math.Max(1.5, s * 0.055);

        var pen = new Pen(fg, stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        var accentPen = new Pen(accent, stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            double startAngle = -90 + 360 * 0.20;
            var start = PointAt(cx, cy, arcR, startAngle);
            ctx.BeginFigure(start, isFilled: false, isClosed: false);
            ctx.ArcTo(PointAt(cx, cy, arcR, -90 + 360 * 0.999),
                new Size(arcR, arcR), 0, true, SweepDirection.Clockwise, true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(null, pen, geo);

        var tipAngle = -90 + 360 * 0.20;
        var tip = PointAt(cx, cy, arcR, tipAngle);
        dc.DrawEllipse(accent, null, tip, stroke * 0.75, stroke * 0.75);

        double barW = Math.Max(1.5, s * 0.075);
        double barH = s * 0.30;
        double gap = s * 0.045;
        double totalW = barW * 3 + gap * 2;
        double x0 = cx - totalW / 2;
        double y0 = cy - barH / 2;
        for (int i = 0; i < 3; i++)
        {
            var rc = new Rect(x0 + i * (barW + gap), y0, barW, barH);
            dc.DrawRoundedRectangle(fg, null, rc, barW / 2, barW / 2);
        }
    }

    var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
    rtb.Render(visual);

    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(rtb));
    using var ms = new MemoryStream();
    encoder.Save(ms);
    return ms.ToArray();
}

static Point PointAt(double cx, double cy, double r, double angleDeg)
{
    double a = angleDeg * Math.PI / 180.0;
    return new Point(cx + r * Math.Cos(a), cy + r * Math.Sin(a));
}

static byte[] RenderBanner(int w, int h)
{
    var visual = new DrawingVisual();
    using (var dc = visual.RenderOpen())
    {
        var bg = new SolidColorBrush(Color.FromRgb(0x14, 0x16, 0x18));
        var fg = new SolidColorBrush(Color.FromRgb(0xF5, 0xF5, 0xF7));
        var muted = new SolidColorBrush(Color.FromRgb(0x8B, 0x90, 0x98));
        var accent = new SolidColorBrush(Color.FromRgb(0x39, 0xA8, 0x6B));

        dc.DrawRectangle(bg, null, new Rect(0, 0, w, h));

        double markSize = h * 0.55;
        double markX = h * 0.30;
        double markY = (h - markSize) / 2.0;
        DrawMark(dc, markX, markY, markSize, fg, accent);

        double textX = markX + markSize + h * 0.22;
        double textY = h * 0.32;
        var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var title = new FormattedText(
            "Untited Authenticator",
            System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            typeface,
            h * 0.22,
            fg,
            96);
        dc.DrawText(title, new Point(textX, textY));

        var subFace = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var sub = new FormattedText(
            "Local, encrypted TOTP two-factor authentication for Windows.",
            System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            subFace,
            h * 0.09,
            muted,
            96);
        dc.DrawText(sub, new Point(textX + 2, textY + title.Height + h * 0.03));
    }

    var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
    rtb.Render(visual);
    var encoder = new PngBitmapEncoder();
    encoder.Frames.Add(BitmapFrame.Create(rtb));
    using var ms = new MemoryStream();
    encoder.Save(ms);
    return ms.ToArray();
}

static void DrawMark(DrawingContext dc, double x, double y, double size, Brush fg, Brush accent)
{
    double s = size;
    double r = s * 0.22;
    var bg = new SolidColorBrush(Color.FromRgb(0x19, 0x1B, 0x1E));
    dc.DrawRoundedRectangle(bg, new Pen(new SolidColorBrush(Color.FromRgb(0x2A, 0x2D, 0x31)), 1.5), new Rect(x, y, s, s), r, r);

    var cx = x + s / 2.0;
    var cy = y + s / 2.0;
    var arcR = s * 0.34;
    var stroke = Math.Max(1.5, s * 0.055);

    var pen = new Pen(fg, stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    var geo = new StreamGeometry();
    using (var ctx = geo.Open())
    {
        double startAngle = -90 + 360 * 0.20;
        var start = PointAt(cx, cy, arcR, startAngle);
        ctx.BeginFigure(start, isFilled: false, isClosed: false);
        ctx.ArcTo(PointAt(cx, cy, arcR, -90 + 360 * 0.999),
            new Size(arcR, arcR), 0, true, SweepDirection.Clockwise, true, false);
    }
    geo.Freeze();
    dc.DrawGeometry(null, pen, geo);

    var tip = PointAt(cx, cy, arcR, -90 + 360 * 0.20);
    dc.DrawEllipse(accent, null, tip, stroke * 0.75, stroke * 0.75);

    double barW = Math.Max(1.5, s * 0.075);
    double barH = s * 0.30;
    double gap = s * 0.045;
    double totalW = barW * 3 + gap * 2;
    double x0 = cx - totalW / 2;
    double y0 = cy - barH / 2;
    for (int i = 0; i < 3; i++)
    {
        var rc = new Rect(x0 + i * (barW + gap), y0, barW, barH);
        dc.DrawRoundedRectangle(fg, null, rc, barW / 2, barW / 2);
    }
}

static void WriteIco(string path, int[] sizes, byte[][] pngs)
{
    using var fs = File.Create(path);
    using var bw = new BinaryWriter(fs);
    bw.Write((ushort)0);
    bw.Write((ushort)1);
    bw.Write((ushort)sizes.Length);

    int headerBytes = 6 + 16 * sizes.Length;
    int offset = headerBytes;
    for (int i = 0; i < sizes.Length; i++)
    {
        byte w = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];
        byte h = w;
        bw.Write(w);
        bw.Write(h);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((ushort)1);
        bw.Write((ushort)32);
        bw.Write((uint)pngs[i].Length);
        bw.Write((uint)offset);
        offset += pngs[i].Length;
    }
    foreach (var png in pngs) bw.Write(png);
}
