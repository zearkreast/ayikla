using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ayikla.Core;

namespace Ayikla;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public sealed class DateGroup : Observable
{
    readonly IReadOnlyList<MediaItem> items;
    readonly CancellationToken ct;
    bool expanded;

    public DateGroup(DateOnly date, IReadOnlyList<MediaItem> items, int missing, bool files, CancellationToken ct)
    {
        this.items = items;
        this.ct = ct;
        Title = L.DateTitle(date);
        CountText = L.Count(items.Count, files);
        MissingText = L.F("Missing", missing);
        HasMissing = missing > 0;
        IsEmpty = items.Count == 0;
    }

    public string Title { get; }
    public string CountText { get; }
    public string MissingText { get; }
    public bool HasMissing { get; }
    public bool IsEmpty { get; }
    public ObservableCollection<Thumb> Thumbs { get; } = [];
    public Task Loaded { get; private set; } = Task.CompletedTask;

    // Thumbnails are only decoded once a day is opened, so a long chat stays light.
    public bool IsExpanded
    {
        get => expanded;
        set
        {
            Set(ref expanded, value);
            if (!value || Thumbs.Count > 0 || items.Count == 0) return;
            foreach (var item in items) Thumbs.Add(new Thumb(item));
            Loaded = Task.WhenAll(Thumbs.Select(t => t.LoadAsync(ct)));
        }
    }
}

public sealed class Thumb : Observable
{
    static readonly SemaphoreSlim Gate = new(3);
    const long MaxThumbnailSource = 64L * 1024 * 1024;
    ImageSource? image;
    bool showExtension;

    public Thumb(MediaItem item)
    {
        Item = item;
        Caption = $"{item.When.Hour:D2}:{item.When.Minute:D2}";
        Tooltip = L.F("ThumbTip", item.Name);
        AccessibleName = $"{item.Name}, {Caption}";
        Extension = Path.GetExtension(item.Name).TrimStart('.').ToUpperInvariant();
    }

    public MediaItem Item { get; }
    public string Caption { get; }
    public string Tooltip { get; }
    public string AccessibleName { get; }
    public string Extension { get; }
    public bool IsVideo => Item.IsVideo;
    public ImageSource? Image { get => image; private set => Set(ref image, value); }
    public bool ShowExtension { get => showExtension; private set => Set(ref showExtension, value); }

    public async Task LoadAsync(CancellationToken ct)
    {
        if (IsVideo) return;
        // A thumbnail reads the whole file into memory; skip anything no phone photo reaches.
        if (Item.Entry.Length > MaxThumbnailSource)
        {
            ShowExtension = true;
            return;
        }
        try
        {
            await Gate.WaitAsync(ct);
            try
            {
                Image = await Task.Run(() => Decode(Item.Entry.ReadAll()), ct);
            }
            finally
            {
                Gate.Release();
            }
        }
        catch (OperationCanceledException) { }
        catch
        {
            // HEIC without the Windows codec, or a damaged file: show the type instead of a picture.
            ShowExtension = true;
        }
    }

    static BitmapSource Decode(byte[] data)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        bmp.DecodePixelWidth = 264;
        bmp.StreamSource = new MemoryStream(data);
        bmp.EndInit();

        BitmapSource result = bmp;
        var angle = ExifRotation(data);
        if (angle != 0) result = new TransformedBitmap(bmp, new RotateTransform(angle));
        result.Freeze();
        return result;
    }

    static int ExifRotation(byte[] data)
    {
        try
        {
            var frame = BitmapFrame.Create(new MemoryStream(data), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            const string query = "/app1/ifd/{ushort=274}";
            if (frame.Metadata is BitmapMetadata md && md.ContainsQuery(query) && md.GetQuery(query) is ushort o)
                return o switch { 3 => 180, 6 => 90, 8 => 270, _ => 0 };
        }
        catch { }
        return 0;
    }
}
