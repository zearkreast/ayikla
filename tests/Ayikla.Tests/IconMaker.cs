using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ayikla.Tests;

// Draws the app icon (brick tile, calendar page holding a photo) and packs it as a PNG-based .ico.
static class IconMaker
{
    public static void Write(string icoPath)
    {
        int[] sizes = [16, 24, 32, 48, 64, 128, 256];
        var pngs = sizes.Select(Render).ToList();

        using var fs = File.Create(icoPath);
        using var bw = new BinaryWriter(fs);
        bw.Write((ushort)0);
        bw.Write((ushort)1);
        bw.Write((ushort)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            bw.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            bw.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write(pngs[i].Length);
            bw.Write(offset);
            offset += pngs[i].Length;
        }
        foreach (var p in pngs) bw.Write(p);
        File.WriteAllBytes(Path.ChangeExtension(icoPath, ".png"), pngs[^1]);
    }

    static byte[] Render(int size)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(size / 256.0, size / 256.0));
            var brick = new SolidColorBrush(Color.FromRgb(0xC8, 0x37, 0x1E));
            var paper = new SolidColorBrush(Color.FromRgb(0xFF, 0xFB, 0xF6));
            var ink = new SolidColorBrush(Color.FromRgb(0x14, 0x12, 0x10));
            dc.DrawRoundedRectangle(brick, null, new Rect(8, 8, 240, 240), 52, 52);

            dc.DrawRoundedRectangle(paper, null, new Rect(48, 58, 160, 150), 18, 18);
            dc.DrawRoundedRectangle(ink, null, new Rect(48, 58, 160, 38), 18, 18);
            dc.DrawRectangle(ink, null, new Rect(48, 78, 160, 18));
            var ring = new Pen(ink, 12) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawLine(ring, new Point(92, 42), new Point(92, 70));
            dc.DrawLine(ring, new Point(164, 42), new Point(164, 70));

            var hills = new StreamGeometry();
            using (var c = hills.Open())
            {
                c.BeginFigure(new Point(66, 190), true, true);
                c.LineTo(new Point(108, 132), false, true);
                c.LineTo(new Point(136, 166), false, true);
                c.LineTo(new Point(158, 144), false, true);
                c.LineTo(new Point(190, 190), false, true);
            }
            dc.DrawGeometry(brick, null, hills);
            dc.DrawEllipse(brick, null, new Point(170, 122), 12, 12);
            dc.Pop();
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }
}
