using Android.Content;
using Android.Media;
using Android.Provider;
using Ayikla.Core;
using Path = System.IO.Path;

namespace Ayikla.Droid;

// Saves into the phone's gallery as one album, Pictures/Ayıkla/<album>. The album name is the app's own
// "Wednesday photos" text; file names are Exporter.RelativePath with the date folder folded into the name.
static class Gallery
{
    const string Root = "Ayıkla";

    static string FileName(MediaItem item) => Exporter.RelativePath(item).Replace('/', '_');

    static string Mime(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".heic" => "image/heic",
        ".heif" => "image/heif",
        ".gif" => "image/gif",
        ".mp4" => "video/mp4",
        ".3gp" => "video/3gpp",
        ".mov" => "video/quicktime",
        ".m4v" => "video/x-m4v",
        ".mkv" => "video/x-matroska",
        ".avi" => "video/x-msvideo",
        _ => "application/octet-stream",
    };

    static long Millis(MediaItem item) => new DateTimeOffset(item.When.Local).ToUnixTimeMilliseconds();

    // Android 10 and later: MediaStore, no permission needed. A file this app already saved with the same
    // name and size counts as done, so saving the same days twice doesn't make copies.
    public static FolderExportResult SaveToMediaStore(
        ContentResolver resolver, IReadOnlyList<MediaItem> items, string album, IProgress<int> progress, CancellationToken ct)
    {
        var relative = $"{Android.OS.Environment.DirectoryPictures}/{Root}/{album}/";
        int written = 0, already = 0;
        for (var i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var item = items[i];
            var name = FileName(item);
            var collection = item.IsVideo
                ? MediaStore.Video.Media.GetContentUri(MediaStore.VolumeExternalPrimary)!
                : MediaStore.Images.Media.GetContentUri(MediaStore.VolumeExternalPrimary)!;

            if (Exists(resolver, collection, relative, name, item.Entry.Length))
            {
                already++;
            }
            else
            {
                var values = new ContentValues();
                values.Put("_display_name", name);
                values.Put("mime_type", Mime(name));
                values.Put("relative_path", relative);
                values.Put("datetaken", Millis(item));
                values.Put("is_pending", 1);
                var uri = resolver.Insert(collection, values) ?? throw new IOException(name);
                try
                {
                    using (var os = resolver.OpenOutputStream(uri, "w") ?? throw new IOException(name))
                        item.Entry.CopyTo(os);
                    var done = new ContentValues();
                    done.Put("is_pending", 0);
                    resolver.Update(uri, done, null, null);
                }
                catch
                {
                    try { resolver.Delete(uri, null, null); } catch { }
                    throw;
                }
                written++;
            }
            progress.Report(i + 1);
        }
        return new FolderExportResult(written, already);
    }

    static bool Exists(ContentResolver resolver, Android.Net.Uri collection, string relative, string name, long length)
    {
        if (length < 0) return false;
        using var c = resolver.Query(collection, ["_id"], "relative_path = ? AND _display_name = ? AND _size = ?",
            [relative, name, length.ToString()], null);
        return c != null && c.Count > 0;
    }

    // Android 7 to 9: plain files under Pictures, which needs the storage permission.
    public static FolderExportResult SaveToPictures(
        Context context, IReadOnlyList<MediaItem> items, string album, IProgress<int> progress, CancellationToken ct)
    {
#pragma warning disable CA1422
        var pictures = Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryPictures)!.AbsolutePath;
#pragma warning restore CA1422
        var folder = Path.Combine(pictures, Root, album);
        Directory.CreateDirectory(folder);
        int written = 0, already = 0;
        var saved = new List<string>();
        try
        {
            for (var i = 0; i < items.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var item = items[i];
                var target = Path.Combine(folder, FileName(item));
                if (File.Exists(target) && new FileInfo(target).Length == item.Entry.Length)
                {
                    already++;
                }
                else
                {
                    for (var n = 1; File.Exists(target); n++)
                        target = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(FileName(item))}_{n}{Path.GetExtension(item.Name)}");
                    var part = target + ".part";
                    try
                    {
                        item.Entry.SaveTo(part);
                        File.Move(part, target);
                    }
                    finally
                    {
                        if (File.Exists(part)) File.Delete(part);
                    }
                    File.SetLastWriteTime(target, item.When.Local);
                    saved.Add(target);
                    written++;
                }
                progress.Report(i + 1);
            }
        }
        finally
        {
            if (saved.Count > 0)
                MediaScannerConnection.ScanFile(context, saved.ToArray(), saved.Select(Mime).ToArray(), null);
        }
        return new FolderExportResult(written, already);
    }
}
