using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Ayikla.Core;

public interface IMediaEntry
{
    string Name { get; }
    long Length { get; }
    byte[] ReadAll();
    void SaveTo(string path);
    void CopyTo(Stream destination);
}

public enum UserError { NoChatText, NotAZip, DamagedEntry, NoDatedMessages }

// Carries a code instead of text so the app can show the message in the user's language.
public sealed class UserFacingException(UserError error, string? detail = null, Exception? inner = null)
    : Exception($"{error}{(detail is null ? "" : ": " + detail)}", inner)
{
    public UserError Error { get; } = error;
    public string? Detail { get; } = detail;
}

sealed class FileMediaEntry(string path) : IMediaEntry
{
    public string Name { get; } = Path.GetFileName(path);
    public long Length { get; } = new FileInfo(path).Length;
    public byte[] ReadAll() => File.ReadAllBytes(path);
    public void SaveTo(string dest) => File.Copy(path, dest, overwrite: true);

    public void CopyTo(Stream destination)
    {
        using var fs = File.OpenRead(path);
        fs.CopyTo(destination);
    }
}

// ZipArchive isn't safe for concurrent reads, and thumbnails load in parallel, so every read takes the archive's lock.
sealed class ZipMediaEntry(ZipArchiveEntry entry, object gate) : IMediaEntry
{
    public string Name { get; } = entry.Name;
    public long Length => entry.Length;

    public byte[] ReadAll()
    {
        lock (gate)
        {
            using var s = Open();
            var ms = new MemoryStream((int)Math.Min(entry.Length, int.MaxValue));
            s.CopyTo(ms);
            return ms.ToArray();
        }
    }

    public void SaveTo(string dest)
    {
        lock (gate)
        {
            using var s = Open();
            using var fs = File.Create(dest);
            s.CopyTo(fs);
        }
    }

    public void CopyTo(Stream destination)
    {
        lock (gate)
        {
            using var s = Open();
            s.CopyTo(destination);
        }
    }

    Stream Open()
    {
        try { return entry.Open(); }
        catch (InvalidDataException e) { throw new UserFacingException(UserError.DamagedEntry, entry.FullName, e); }
    }
}

public sealed class MediaSource : IDisposable
{
    static readonly Regex ChatNameHint = new("_chat|whatsapp|sohbet", RegexOptions.IgnoreCase);

    readonly List<IDisposable> owned;

    public string ChatText { get; }
    public string ChatName { get; }
    public IReadOnlyDictionary<string, IMediaEntry> Media { get; }
    public string Title { get; }

    MediaSource(string chatText, string chatName, string title, Dictionary<string, IMediaEntry> media, List<IDisposable> owned)
    {
        ChatText = chatText;
        ChatName = chatName;
        Title = title;
        Media = media;
        this.owned = owned;
    }

    public static MediaSource Load(IReadOnlyList<string> paths)
    {
        var owned = new List<IDisposable>();
        try
        {
            var entries = new List<IMediaEntry>();
            foreach (var p in paths)
            {
                if (Directory.Exists(p))
                {
                    foreach (var f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories))
                        entries.Add(new FileMediaEntry(f));
                }
                else if (File.Exists(p) && p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    entries.AddRange(OpenZip(p, owned));
                }
                else if (File.Exists(p))
                {
                    entries.Add(new FileMediaEntry(p));
                }
            }

            var chats = entries
                .Where(e => e.Name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) && !e.Name.StartsWith('.'))
                .OrderByDescending(e => ChatNameHint.IsMatch(e.Name))
                .ThenByDescending(e => e.Length)
                .ToList();
            if (chats.Count == 0)
                throw new UserFacingException(UserError.NoChatText);

            var chat = chats[0];
            var text = DecodeText(chat.ReadAll());

            var media = new Dictionary<string, IMediaEntry>(StringComparer.Ordinal);
            foreach (var e in entries)
            {
                if (e.Name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) continue;
                media.TryAdd(e.Name.ToLowerInvariant(), e);
            }

            var sourceName = paths.Count == 1 ? Path.GetFileName(paths[0].TrimEnd('\\', '/')) : "";
            return new MediaSource(text, chat.Name, ChatTitle.From(chat.Name, sourceName), media, owned);
        }
        catch
        {
            foreach (var d in owned) d.Dispose();
            throw;
        }
    }

    static IEnumerable<IMediaEntry> OpenZip(string path, List<IDisposable> owned)
    {
        ZipArchive zip;
        try
        {
            var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            zip = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false);
        }
        catch (InvalidDataException e)
        {
            throw new UserFacingException(UserError.NotAZip, Path.GetFileName(path), e);
        }
        owned.Add(zip);
        var gate = new object();
        return zip.Entries
            .Where(e => e.Name.Length > 0)
            .Select(e => (IMediaEntry)new ZipMediaEntry(e, gate))
            .ToList();
    }

    static string DecodeText(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    public void Dispose()
    {
        foreach (var d in owned) d.Dispose();
        owned.Clear();
    }
}
