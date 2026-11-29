using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ayikla.Tests;

// A made-up group export: four months of messages with landscape-like JPEGs, a few videos and omitted media.
static class Fixture
{
    public static void Write(string zipPath)
    {
        var rnd = new Random(7);
        var chat = new StringBuilder();
        chat.AppendLine("01.08.2026 09:00 - Mesajlar ve aramalar uçtan uca şifrelidir.");
        var start = new DateTime(2026, 8, 1);
        var seq = 1;
        var files = new List<(string Name, byte[] Data)>();
        var people = new[] { "Ayşe", "Mehmet", "Elif", "Can" };

        for (var day = start; day <= new DateTime(2026, 11, 28); day = day.AddDays(1))
        {
            var wednesday = day.DayOfWeek == DayOfWeek.Wednesday;
            var photos = wednesday ? rnd.Next(2, 7) : rnd.Next(0, 3) == 0 ? rnd.Next(1, 3) : 0;
            var time = day.AddHours(wednesday ? 18 : rnd.Next(8, 21)).AddMinutes(rnd.Next(0, 50));
            var who = people[rnd.Next(people.Length)];
            if (photos > 0)
                chat.AppendLine($"{time:dd.MM.yyyy HH:mm} - {who}: Bugünün fotoğrafları");
            for (var i = 0; i < photos; i++)
            {
                time = time.AddMinutes(rnd.Next(0, 3));
                var video = rnd.Next(0, 9) == 0;
                var name = video ? $"VID-{day:yyyyMMdd}-WA{seq:D4}.mp4" : $"IMG-{day:yyyyMMdd}-WA{seq:D4}.jpg";
                seq++;
                if (wednesday && day.Month == 8 && i == 0)
                {
                    chat.AppendLine($"{time:dd.MM.yyyy HH:mm} - {who}: <Medya dahil edilmedi>");
                    continue;
                }
                chat.AppendLine($"{time:dd.MM.yyyy HH:mm} - {who}: ‎{name} (dosya ekli)");
                files.Add((name, video ? new byte[2048] : Photo(rnd)));
            }
            if (rnd.Next(0, 3) == 0)
                chat.AppendLine($"{day.AddHours(21):dd.MM.yyyy HH:mm} - {people[rnd.Next(people.Length)]}: Görüşürüz 👋\nyarın da gelir misiniz?");
        }

        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        using (var w = new StreamWriter(zip.CreateEntry("WhatsApp Sohbeti - Çarşamba Yürüyüşü.txt").Open(), new UTF8Encoding(false)))
            w.Write(chat.ToString());
        foreach (var (name, data) in files)
        {
            using var s = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
            s.Write(data);
        }
        Console.WriteLine($"{files.Count} files written to {zipPath}");
    }

    static byte[] Photo(Random rnd)
    {
        const int w = 640, h = 480;
        var hue = rnd.NextDouble() * 360;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var sky = new LinearGradientBrush(Hsl(hue, 0.55, 0.72), Hsl(hue + 30, 0.6, 0.88), 90);
            dc.DrawRectangle(sky, null, new Rect(0, 0, w, h));
            dc.DrawEllipse(new SolidColorBrush(Hsl(hue + 180, 0.7, 0.85)), null, new Point(rnd.Next(80, 560), rnd.Next(60, 160)), 42, 42);
            for (var layer = 0; layer < 3; layer++)
            {
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    var baseY = 260 + layer * 70;
                    ctx.BeginFigure(new Point(0, h), true, true);
                    ctx.LineTo(new Point(0, baseY), false, false);
                    for (var x = 0; x <= w; x += 80)
                        ctx.LineTo(new Point(x, baseY - rnd.Next(0, 90)), false, false);
                    ctx.LineTo(new Point(w, h), false, false);
                }
                dc.DrawGeometry(new SolidColorBrush(Hsl(hue + 90 + layer * 12, 0.35, 0.45 - layer * 0.1)), null, g);
            }
        }
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new JpegBitmapEncoder { QualityLevel = 80 };
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    static Color Hsl(double h, double s, double l)
    {
        h = ((h % 360) + 360) % 360 / 360;
        double Hue(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6) return p + (q - p) * 6 * t;
            if (t < 0.5) return q;
            if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
            return p;
        }
        var q2 = l < 0.5 ? l * (1 + s) : l + s - l * s;
        var p2 = 2 * l - q2;
        return Color.FromRgb((byte)(Hue(p2, q2, h + 1.0 / 3) * 255), (byte)(Hue(p2, q2, h) * 255), (byte)(Hue(p2, q2, h - 1.0 / 3) * 255));
    }
}
