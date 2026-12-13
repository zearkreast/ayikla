using System.IO.Compression;

namespace Ayikla.Core;

public readonly record struct FolderExportResult(int Written, int AlreadyThere);

public static class Exporter
{
    public static string RelativePath(MediaItem item)
    {
        var w = item.When;
        return $"{w.Year:D4}-{w.Month:D2}-{w.Day:D2}/{w.Hour:D2}-{w.Minute:D2}_{item.Name}";
    }

    // A file that's already there with the same size counts as done, so exporting
    // into the same folder twice doesn't leave "_1" copies behind.
    public static FolderExportResult ToFolder(
        IReadOnlyList<MediaItem> items, string folder, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        int written = 0, already = 0;
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var item = items[i];
            var target = Path.Combine(folder, RelativePath(item).Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            if (used.Add(target) && File.Exists(target) && new FileInfo(target).Length == item.Entry.Length)
            {
                already++;
            }
            else
            {
                target = FreePath(target, used);
                var part = target + ".part";
                try
                {
                    item.Entry.SaveTo(part);
                    File.Move(part, target, overwrite: true);
                }
                finally
                {
                    if (File.Exists(part)) File.Delete(part);
                }
                var t = item.When.Local;
                File.SetCreationTime(target, t);
                File.SetLastWriteTime(target, t);
                written++;
            }
            progress?.Report(i + 1);
        }
        return new FolderExportResult(written, already);
    }

    static string FreePath(string target, HashSet<string> used)
    {
        if (!File.Exists(target)) { used.Add(target); return target; }
        var dir = Path.GetDirectoryName(target)!;
        var stem = Path.GetFileNameWithoutExtension(target);
        var ext = Path.GetExtension(target);
        for (var n = 1; ; n++)
        {
            var candidate = Path.Combine(dir, $"{stem}_{n}{ext}");
            if (!File.Exists(candidate) && used.Add(candidate)) return candidate;
        }
    }

    public static void ToZip(
        IReadOnlyList<MediaItem> items, string zipPath, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        var part = zipPath + ".part";
        try
        {
            using (var fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                ToZip(items, fs, progress, ct);
            File.Move(part, zipPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(part)) File.Delete(part);
        }
    }

    // Writes the ZIP into a stream the caller owns, for targets that have no path (an Android document).
    public static void ToZip(
        IReadOnlyList<MediaItem> items, Stream output, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        using var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var item = items[i];
            var name = RelativePath(item);
            for (var n = 1; !used.Add(name); n++)
                name = Path.ChangeExtension(RelativePath(item), null) + $"_{n}" + Path.GetExtension(item.Name);

            // Photos and videos are already compressed; storing them is as small and much faster.
            var entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
            entry.LastWriteTime = new DateTimeOffset(item.When.Local);
            using (var es = entry.Open())
                item.Entry.CopyTo(es);
            progress?.Report(i + 1);
        }
    }
}
