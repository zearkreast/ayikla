using System.IO;
using System.IO.Compression;
using System.Text;
using Ayikla.Core;
using Ayikla.Tests;

// Usage:
//   (no args)          run the tests
//   --fixture <zip>    write a fake WhatsApp export with real JPEGs, for trying the app
//   --icon <ico>       draw the app icon
static int Sta(Action work)
{
    var t = new Thread(() => work());
    t.SetApartmentState(ApartmentState.STA);
    t.Start();
    t.Join();
    return 0;
}
if (args.Length == 2 && args[0] == "--fixture") return Sta(() => Fixture.Write(args[1]));
if (args.Length == 2 && args[0] == "--icon") return Sta(() => IconMaker.Write(args[1]));

var failures = 0;
var count = 0;
void Check(bool ok, string what)
{
    count++;
    if (ok) return;
    failures++;
    Console.WriteLine("FAIL: " + what);
}

static Dictionary<string, IMediaEntry> Media(params string[] names) =>
    names.ToDictionary(n => n.ToLowerInvariant(), n => (IMediaEntry)new FakeEntry(n, 10));

// Android, Turkish, 24 h
{
    var media = Media("IMG-20241120-WA0001.jpg", "VID-20241120-WA0002.mp4", "IMG-20241121-WA0003.jpg", "STK-20241120-WA0004.webp");
    var chat = """
        20.11.2024 10:30 - Ali: IMG-20241120-WA0001.jpg (dosya ekli)
        20.11.2024 10:31 - Ali: VID-20241120-WA0002.mp4 (dosya ekli)
        20.11.2024 10:32 - Ayşe: STK-20241120-WA0004.webp (dosya ekli)
        20.11.2024 11:00 - Ayşe: <Medya dahil edilmedi>
        21.11.2024 09:05 - Ali: ‎IMG-20241121-WA0003.jpg (dosya ekli)
        ikinci satır
        """;
    var p = ChatParser.Parse(chat, media);
    Check(p.MessageCount == 5, "android: 5 messages");
    Check(p.Order == DateOrder.DayMonthYear, "android: d.m.y");
    Check(p.Items.Count == 3, "android: sticker left out, 3 media");
    Check(p.Items[0].When == new MessageTime(2024, 11, 20, 10, 30, 0), "android: first time");
    Check(p.Items[1].IsVideo, "android: mp4 is video");
    Check(p.Omitted.Count == 1, "android: one omitted");
    Check(p.FirstDate == new DateOnly(2024, 11, 20) && p.LastDate == new DateOnly(2024, 11, 21), "android: date span");

    var wednesday = new HashSet<DayOfWeek> { DayOfWeek.Wednesday };
    var (photos, om) = ChatParser.Filter(p, new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31), wednesday, includeVideo: false);
    Check(photos.Count == 1 && photos[0].Name == "IMG-20241120-WA0001.jpg", "filter: one Wednesday photo");
    Check(om.Count == 1, "filter: omitted Wednesday counted");
    var (withVideo, _) = ChatParser.Filter(p, new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31), wednesday, includeVideo: true);
    Check(withVideo.Count == 2, "filter: video included on request");
    var (outside, _) = ChatParser.Filter(p, new DateOnly(2024, 11, 21), new DateOnly(2024, 12, 31), wednesday, includeVideo: true);
    Check(outside.Count == 0, "filter: date range respected");
}

// iOS, bracketed, seconds
{
    var media = Media("00000012-PHOTO-2024-11-20-10-30-15.jpg");
    var chat = "[20.11.2024 10:30:15] Ali: ‎<ekli: 00000012-PHOTO-2024-11-20-10-30-15.jpg>\n[20.11.2024 10:31:00] Ali: ‎görüntü dahil edilmedi";
    var p = ChatParser.Parse(chat, media);
    Check(p.Items.Count == 1 && p.Items[0].When.Second == 15, "ios: photo with seconds");
    Check(p.Omitted.Count == 1, "ios: omitted image");
}

// US, ambiguous day ≤ 12, AM/PM; file names settle the order
{
    var media = Media("IMG-20240506-WA0001.jpg", "IMG-20240506-WA0002.jpg");
    var chat = "5/6/24, 12:15 AM - Bob: IMG-20240506-WA0001.jpg (file attached)\n5/6/24, 1:05 PM - Bob: IMG-20240506-WA0002.jpg (file attached)";
    var p = ChatParser.Parse(chat, media);
    Check(p.Order == DateOrder.MonthDayYear, "us: m/d/y from file dates");
    Check(p.Items.Count == 2, "us: two photos");
    Check(p.Items[0].When == new MessageTime(2024, 5, 6, 0, 15, 0), "us: 12 AM is midnight");
    Check(p.Items[1].When.Hour == 13, "us: 1 PM is 13");
}

// Same ambiguity, but the file dates say day-first
{
    var media = Media("IMG-20240605-WA0001.jpg");
    var p = ChatParser.Parse("05.06.2024 09:00 - A: IMG-20240605-WA0001.jpg (dosya ekli)", media);
    Check(p.Order == DateOrder.DayMonthYear, "ambiguous: d.m.y from file dates");
    Check(p.Items[0].When.Month == 6, "ambiguous: June");
}

// Turkish ÖÖ/ÖS clock, ISO dates, junk lines
{
    var media = Media("IMG-20241120-WA0009.jpg");
    var chat = "Mesajlar uçtan uca şifrelidir.\n2024-11-20 03:10 ÖS - A: IMG-20241120-WA0009.jpg (dosya ekli)\n2024-02-31 10:00 - A: geçersiz tarih";
    var p = ChatParser.Parse(chat, media);
    Check(p.Order == DateOrder.YearMonthDay, "iso: y-m-d");
    Check(p.Items.Count == 1 && p.Items[0].When.Hour == 15, "ös: afternoon");
    Check(p.LastDate == new DateOnly(2024, 11, 20), "iso: impossible date skipped");
}

// Media listed in the chat but missing from the export is ignored; same file twice in a message counted once
{
    var media = Media("IMG-20241120-WA0001.jpg");
    var p = ChatParser.Parse("20.11.2024 10:30 - A: IMG-20241120-WA0001.jpg IMG-20241120-WA0001.jpg IMG-20241120-WA0099.jpg", media);
    Check(p.Items.Count == 1, "missing media ignored, duplicates once");
}

// Group name from the export's file names
{
    Check(ChatTitle.From("WhatsApp Chat with Hiking Club.txt", "x.zip") == "Hiking Club", "title: English Android");
    Check(ChatTitle.From("WhatsApp Sohbeti - Çarşamba Yürüyüşü.txt", "") == "Çarşamba Yürüyüşü", "title: Turkish Android");
    Check(ChatTitle.From("_chat.txt", "WhatsApp Chat - Aile.zip") == "Aile", "title: iPhone falls back to the ZIP name");
    Check(ChatTitle.From("_chat.txt", "") == "_chat", "title: nothing better than the file");
}

// Interface text exists in both languages
{
    var missing = Ayikla.L.MissingKeys().ToList();
    Check(missing.Count == 0, "strings: keys missing in one language: " + string.Join(", ", missing));
    var missingAndroid = Ayikla.Droid.S.MissingKeys().ToList();
    Check(missingAndroid.Count == 0, "android strings: keys missing in one language: " + string.Join(", ", missingAndroid));
}

// End to end: ZIP in, folder and ZIP out
{
    var dir = Path.Combine(Path.GetTempPath(), "ayikla-test-" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(dir);
    try
    {
        var input = Path.Combine(dir, "WhatsApp Chat - Grup.zip");
        using (var zip = ZipFile.Open(input, ZipArchiveMode.Create))
        {
            void Add(string name, string body)
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(true));
                w.Write(body);
            }
            Add("WhatsApp Sohbeti - Grup.txt",
                "20.11.2024 10:30 - Ali: IMG-20241120-WA0001.jpg (dosya ekli)\n" +
                "20.11.2024 10:30 - Ali: IMG-20241120-WA0002.jpg (dosya ekli)\n" +
                "27.11.2024 18:45 - Ali: IMG-20241127-WA0003.jpg (dosya ekli)\n");
            Add("IMG-20241120-WA0001.jpg", "one");
            Add("IMG-20241120-WA0002.jpg", "two!");
            Add("IMG-20241127-WA0003.jpg", "three");
        }

        using var source = MediaSource.Load([input]);
        Check(source.ChatName == "WhatsApp Sohbeti - Grup.txt", "zip: chat found");
        var p = ChatParser.Parse(source.ChatText, source.Media);
        Check(p.Items.Count == 3, "zip: three photos");

        var outDir = Path.Combine(dir, "out");
        var r = Exporter.ToFolder(p.Items, outDir);
        var first = Path.Combine(outDir, "2024-11-20", "10-30_IMG-20241120-WA0001.jpg");
        Check(r.Written == 3 && File.Exists(first), "folder: files in date folders");
        Check(File.ReadAllText(first) == "one", "folder: content intact");
        Check(File.GetLastWriteTime(first) == new DateTime(2024, 11, 20, 10, 30, 0), "folder: file time is the message time");
        var again = Exporter.ToFolder(p.Items, outDir);
        Check(again.Written == 0 && again.AlreadyThere == 3, "folder: second export skips what's there");
        Check(Directory.GetFiles(outDir, "*", SearchOption.AllDirectories).Length == 3, "folder: no duplicates, no leftovers");

        var outZip = Path.Combine(dir, "out.zip");
        Exporter.ToZip(p.Items, outZip);
        using var z = ZipFile.OpenRead(outZip);
        Check(z.Entries.Count == 3, "zip out: three entries");
        Check(z.GetEntry("2024-11-27/18-45_IMG-20241127-WA0003.jpg")?.LastWriteTime.DateTime == new DateTime(2024, 11, 27, 18, 45, 0),
              "zip out: entry path and time");
        Check(!File.Exists(outZip + ".part"), "zip out: no leftover part file");

        // Unzipped export: a folder works the same
        var unzipped = Path.Combine(dir, "unzipped");
        ZipFile.ExtractToDirectory(input, unzipped);
        using var folderSource = MediaSource.Load([unzipped]);
        Check(ChatParser.Parse(folderSource.ChatText, folderSource.Media).Items.Count == 3, "folder input: three photos");

        // Streams instead of paths, as Android hands files over
        static SourceFile Opened(string path) => new(Path.GetFileName(path), new FileInfo(path).Length, () => File.OpenRead(path));
        using (var streamed = MediaSource.Open([Opened(input)]))
        {
            Check(streamed.Title == "Grup", "stream zip: title");
            Check(ChatParser.Parse(streamed.ChatText, streamed.Media).Items.Count == 3, "stream zip: three photos");
        }
        var loose = Directory.GetFiles(unzipped).Select(Opened).ToList();
        using (var streamedLoose = MediaSource.Open(loose))
        {
            var lp = ChatParser.Parse(streamedLoose.ChatText, streamedLoose.Media);
            Check(lp.Items.Count == 3, "stream files: three photos");
            using var ms = new MemoryStream();
            Exporter.ToZip(lp.Items, ms);
            Check(ms.CanWrite, "zip to stream: stream left open");
            ms.Position = 0;
            using var back = new ZipArchive(ms, ZipArchiveMode.Read);
            Check(back.Entries.Count == 3 && back.GetEntry("2024-11-20/10-30_IMG-20241120-WA0001.jpg") != null, "zip to stream: entries");
        }
        try { MediaSource.Open([new SourceFile("bad.zip", 3, () => new MemoryStream("bad"u8.ToArray()))]); Check(false, "bad zip: error expected"); }
        catch (UserFacingException e) { Check(e.Error == UserError.NotAZip && e.Detail == "bad.zip", "bad zip: clear error"); }

        try { MediaSource.Load([outDir]); Check(false, "no chat text: error expected"); }
        catch (UserFacingException e) { Check(e.Error == UserError.NoChatText, "no chat text: clear error"); }
    }
    finally
    {
        Directory.Delete(dir, recursive: true);
    }
}

Console.WriteLine(failures == 0 ? $"OK: {count} checks passed" : $"{failures} of {count} checks failed");
return failures == 0 ? 0 : 1;

sealed class FakeEntry(string name, long length) : IMediaEntry
{
    public string Name => name;
    public long Length => length;
    public byte[] ReadAll() => new byte[length];
    public void SaveTo(string path) => File.WriteAllBytes(path, ReadAll());
    public void CopyTo(Stream destination) => destination.Write(ReadAll());
}
