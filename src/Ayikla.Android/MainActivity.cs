using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Provider;
using Android.Text;
using Android.Text.Style;
using Android.Views;
using Android.Widget;
using Ayikla.Core;
using Microsoft.Win32.SafeHandles;
using Color = Android.Graphics.Color;
using OperationCanceledException = System.OperationCanceledException;
using Orientation = Android.Widget.Orientation;
using Path = System.IO.Path;
using Uri = Android.Net.Uri;

namespace Ayikla.Droid;

[Activity(
    Label = "Ayıkla",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode | ConfigChanges.Keyboard |
                           ConfigChanges.KeyboardHidden | ConfigChanges.Density)]
// WhatsApp's "Export chat" hands over either one ZIP or the chat .txt plus its media files.
[IntentFilter(new[] { Intent.ActionSend }, Categories = new[] { Intent.CategoryDefault },
    DataMimeTypes = new[] { "application/zip", "application/x-zip", "application/x-zip-compressed" })]
[IntentFilter(new[] { Intent.ActionSendMultiple }, Categories = new[] { Intent.CategoryDefault }, DataMimeType = "*/*")]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault }, DataSchemes = new[] { "content" },
    DataMimeTypes = new[] { "application/zip", "application/x-zip", "application/x-zip-compressed" })]
public class MainActivity : Activity
{
    const int PickRequest = 1, ZipRequest = 2, StorageRequest = 3;
    const long ThumbLimit = 64L << 20;

    static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    // Same roles and colours as App.ApplyPalette on Windows.
    sealed record Palette(Color Bg, Color Panel, Color Raised, Color Ink, Color Mute, Color Line,
                          Color Acc, Color AccInk, Color Ok, Color WarnBg, Color Tile);

    static readonly Palette Light = new(C("#E7E4DF"), C("#FCFBF9"), C("#F3F1ED"), C("#141210"), C("#5D5852"), C("#D4CFC8"),
                                        C("#C8371E"), C("#FFFFFF"), C("#1F6B3A"), C("#FBEEE6"), C("#E4E0DA"));
    static readonly Palette Dark = new(C("#171513"), C("#201E1B"), C("#292623"), C("#EFEBE6"), C("#A9A29A"), C("#3A3632"),
                                       C("#EF6A4F"), C("#1A0E0B"), C("#6FC38C"), C("#3A2420"), C("#2E2B27"));

    static Color C(string hex) => Color.ParseColor(hex);

    Palette p = Light;
    ISharedPreferences prefs = null!;

    readonly HashSet<DayOfWeek> days = [];
    // Days opened in the results list; each new filter opens only the newest day with photos.
    readonly HashSet<DateOnly> expanded = [];
    MediaSource? source;
    ParsedChat? parsed;
    string sourceLabel = "";
    (string Text, bool Error, bool Ok)? loadStatus;
    DateOnly from = DateOnly.FromDateTime(DateTime.Today.AddDays(-90));
    DateOnly to = DateOnly.FromDateTime(DateTime.Today);
    bool video;
    bool loading;
    List<MediaItem> current = [];
    CancellationTokenSource thumbsCts = new();
    readonly SemaphoreSlim thumbGate = new(3);

    CancellationTokenSource? exportCts;
    int exportTotal, exportDone;
    (string Text, bool Error, bool Ok)? exportStatus;
    List<MediaItem>? pendingGallery;

    // Views, rebuilt on language or theme change.
    LinearLayout content = null!;
    TextView sourceText = null!, loadText = null!, countMain = null!, countSub = null!, emptyText = null!;
    TextView exportText = null!, warnTitle = null!;
    View warnBox = null!;
    Button pickButton = null!, galleryButton = null!, zipButton = null!, stopButton = null!, fromButton = null!, toButton = null!;
    ProgressBar exportBar = null!;
    LinearLayout groupList = null!, helpInline = null!;
    readonly List<Button> rangeButtons = [];

    bool Files => video;
    float Density => Resources!.DisplayMetrics!.Density;
    int Dp(float v) => (int)(v * Density + 0.5f);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        prefs = GetSharedPreferences("ayikla", FileCreationMode.Private)!;
        S.Init(prefs.GetString("lang", "") ?? "", Java.Util.Locale.Default.Language ?? "");
        foreach (var d in (prefs.GetString("days", "3") ?? "3").Split(',', StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(d, out var n) && n is >= 0 and <= 6) days.Add((DayOfWeek)n);
        if (days.Count == 0) days.Add(DayOfWeek.Wednesday);
        video = prefs.GetBoolean("video", false);

        BuildUi();
        HandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleIntent(intent);
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        BuildUi();
    }

    protected override void OnDestroy()
    {
        exportCts?.Cancel();
        thumbsCts.Cancel();
        source?.Dispose();
        base.OnDestroy();
    }

    void SaveSettings()
    {
        using var e = prefs.Edit()!;
        e.PutString("days", string.Join(",", days.Select(d => (int)d).Order()));
        e.PutBoolean("video", video);
        e.Apply();
    }

    // ── Building the screen ─────────────────────────────────

    void BuildUi()
    {
        var night = (Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes;
        p = night ? Dark : Light;
        rangeButtons.Clear();

        var scroll = new ScrollView(this) { FillViewport = true };
        scroll.SetBackgroundColor(p.Bg);
        content = new LinearLayout(this) { Orientation = Orientation.Vertical };
        content.SetPadding(Dp(16), Dp(16), Dp(16), Dp(24));
        scroll.AddView(content, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        FitSystemBars(scroll, night);
        SetContentView(scroll);

        // Header
        var header = Row();
        var title = Text(S.T("AppName"), 28, p.Ink, bold: true);
        header.AddView(title, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        var lang = LinkButton(S.T("OtherLanguage"));
        lang.Click += (_, _) => SwitchLanguage();
        header.AddView(lang);
        content.AddView(header);
        var lead = Text(S.T("Lead"), 15, p.Mute);
        lead.SetPadding(0, Dp(4), 0, Dp(12));
        content.AddView(lead);

        // 1. The chat
        var card1 = Card();
        card1.AddView(StepHeader("1", S.T("Step1"), parsed != null));
        pickButton = FilledButton(S.T("PickZip"));
        pickButton.Click += (_, _) => PickFiles();
        card1.AddView(pickButton, Spaced(top: 12));
        sourceText = Text("", 16, p.Ink, bold: true);
        card1.AddView(sourceText, Spaced(top: 10));
        loadText = Text("", 14, p.Mute);
        card1.AddView(loadText, Spaced(top: 4));
        var hint = Text(S.T("ShareHint"), 14, p.Mute);
        card1.AddView(hint, Spaced(top: 10));
        var howTo = LinkButton(S.T("HowTo"));
        howTo.Click += (_, _) => ShowHelpDialog();
        card1.AddView(howTo, Spaced(top: 2));
        content.AddView(card1, CardSpacing());

        // 2. Which days
        var card2 = Card();
        card2.AddView(StepHeader("2", S.T("Step2"), false));
        var dayRow = Row();
        foreach (var day in WeekOrder)
        {
            var chip = new ToggleButton(this)
            {
                TextOn = S.ShortDayName(day),
                TextOff = S.ShortDayName(day),
                Checked = days.Contains(day),
                ContentDescription = S.DayName(day),
            };
            chip.Text = S.ShortDayName(day);
            chip.SetAllCaps(false);
            chip.SetMinWidth(0);
            chip.SetMinimumWidth(0);
            chip.SetPadding(0, 0, 0, 0);
            chip.TextSize = 14;
            StyleChip(chip);
            chip.CheckedChange += (_, e) =>
            {
                if (e.IsChecked) days.Add(day); else days.Remove(day);
                StyleChip(chip);
                SaveSettings();
                Render();
            };
            var lp = new LinearLayout.LayoutParams(0, Dp(48), 1) { LeftMargin = Dp(2), RightMargin = Dp(2) };
            dayRow.AddView(chip, lp);
        }
        card2.AddView(dayRow, Spaced(top: 12));

        var dateRow = Row();
        dateRow.AddView(DateColumn(S.T("From"), out fromButton, true), new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1) { RightMargin = Dp(6) });
        dateRow.AddView(DateColumn(S.T("To"), out toButton, false), new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1) { LeftMargin = Dp(6) });
        card2.AddView(dateRow, Spaced(top: 14));

        card2.AddView(Text(S.T("LastOf"), 14, p.Mute), Spaced(top: 12));
        var rangeRow = Row();
        foreach (var (key, tag) in new[] { ("R30", "30"), ("R3m", "91"), ("R1y", "365"), ("RAll", "all") })
        {
            var b = OutlineButton(S.T(key), small: true);
            b.Click += (_, _) => ApplyRange(tag);
            rangeButtons.Add(b);
            rangeRow.AddView(b, new LinearLayout.LayoutParams(0, Dp(44), 1) { LeftMargin = Dp(2), RightMargin = Dp(2) });
        }
        card2.AddView(rangeRow, Spaced(top: 6));

        var videoBox = new CheckBox(this) { Text = S.T("Videos"), Checked = video, TextSize = 16 };
        videoBox.SetTextColor(p.Ink);
        videoBox.ButtonTintList = ColorStateList.ValueOf(p.Acc);
        videoBox.SetMinHeight(Dp(48));
        videoBox.CheckedChange += (_, e) =>
        {
            video = e.IsChecked;
            SaveSettings();
            Render();
        };
        card2.AddView(videoBox, Spaced(top: 8));
        content.AddView(card2, CardSpacing());

        // Results
        var card3 = Card();
        card3.AddView(Text(S.T("Results"), 14, p.Mute, bold: true));
        var countRow = Row();
        countRow.SetGravity(GravityFlags.Bottom);
        countMain = Text("", 26, p.Ink, bold: true);
        countRow.AddView(countMain);
        countSub = Text("", 15, p.Mute);
        countSub.SetPadding(Dp(6), 0, 0, Dp(3));
        countRow.AddView(countSub);
        card3.AddView(countRow, Spaced(top: 4));

        galleryButton = FilledButton(S.T("SaveGallery"));
        galleryButton.Click += (_, _) => SaveGallery();
        card3.AddView(galleryButton, Spaced(top: 12));
        zipButton = OutlineButton(S.T("SaveZip"));
        zipButton.Click += (_, _) => SaveZip();
        card3.AddView(zipButton, Spaced(top: 8));

        exportBar = new ProgressBar(this, null, Android.Resource.Attribute.ProgressBarStyleHorizontal) { Max = 1 };
        exportBar.ProgressTintList = ColorStateList.ValueOf(p.Acc);
        exportBar.ProgressBackgroundTintList = ColorStateList.ValueOf(p.Line);
        card3.AddView(exportBar, Spaced(top: 12));
        exportText = Text("", 15, p.Ink);
        card3.AddView(exportText, Spaced(top: 4));
        stopButton = OutlineButton(S.T("Stop"));
        stopButton.Click += (_, _) => exportCts?.Cancel();
        card3.AddView(stopButton, Spaced(top: 8));

        var warn = new LinearLayout(this) { Orientation = Orientation.Vertical };
        warn.Background = Rounded(p.WarnBg, 12, p.Acc);
        warn.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
        warnTitle = Text("", 15, p.Ink);
        warn.AddView(warnTitle);
        warnBox = warn;
        card3.AddView(warn, Spaced(top: 14));

        emptyText = Text("", 15, p.Mute);
        card3.AddView(emptyText, Spaced(top: 14));
        helpInline = new LinearLayout(this) { Orientation = Orientation.Vertical };
        FillHelp(helpInline);
        card3.AddView(helpInline, Spaced(top: 10));
        groupList = new LinearLayout(this) { Orientation = Orientation.Vertical };
        card3.AddView(groupList, Spaced(top: 10));
        content.AddView(card3, CardSpacing());

        // Footer
        var privacy = new SpannableString(S.T("PrivacyBold") + S.T("PrivacyRest"));
        privacy.SetSpan(new StyleSpan(TypefaceStyle.Bold), 0, S.T("PrivacyBold").Length, SpanTypes.ExclusiveExclusive);
        var privacyText = Text("", 14, p.Mute);
        privacyText.TextFormatted = privacy;
        content.AddView(privacyText, Spaced(top: 16));
        content.AddView(Text(S.F("Version", AppVersion()), 13, p.Mute), Spaced(top: 6));

        ShowSource();
        ShowDates();
        ShowExport();
        Render();
    }

    void FitSystemBars(View root, bool night)
    {
        var window = Window!;
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
        {
            // Draw behind the bars ourselves on every version, so Android 15's forced edge-to-edge looks the same.
            window.SetDecorFitsSystemWindows(false);
            root.SetOnApplyWindowInsetsListener(new InsetsListener());
        }
#pragma warning disable CA1422
        else
        {
            window.SetStatusBarColor(p.Bg);
            window.SetNavigationBarColor(p.Bg);
        }
        // Dark bar icons on the light palette. The theme sets this at start; a theme switch while open lands here.
        const int lightStatusBar = 0x2000, lightNavigationBar = 0x10;
        window.DecorView.SystemUiFlags = (SystemUiFlags)(night ? 0
            : lightStatusBar | (Build.VERSION.SdkInt >= BuildVersionCodes.OMr1 ? lightNavigationBar : 0));
#pragma warning restore CA1422
        window.DecorView.SetBackgroundColor(p.Bg);
    }

    sealed class InsetsListener : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
            v.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
            return insets;
        }
    }

    string AppVersion()
    {
        try
        {
#pragma warning disable CA1422
            return PackageManager!.GetPackageInfo(PackageName!, 0)!.VersionName ?? "?";
#pragma warning restore CA1422
        }
        catch { return "?"; }
    }

    LinearLayout Card()
    {
        var card = new LinearLayout(this) { Orientation = Orientation.Vertical };
        card.Background = Rounded(p.Panel, 16, p.Line);
        card.SetPadding(Dp(16), Dp(16), Dp(16), Dp(16));
        return card;
    }

    LinearLayout.LayoutParams CardSpacing() =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(12) };

    LinearLayout.LayoutParams Spaced(int top) =>
        new(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(top) };

    LinearLayout Row()
    {
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        return row;
    }

    View StepHeader(string number, string text, bool done)
    {
        var row = Row();
        var badge = Text(done ? "✓" : number, 15, done ? p.AccInk : p.Ink, bold: true);
        badge.Gravity = GravityFlags.Center;
        badge.Background = Rounded(done ? p.Ok : p.Raised, 14, done ? null : p.Line);
        row.AddView(badge, new LinearLayout.LayoutParams(Dp(28), Dp(28)));
        var label = Text(text, 19, p.Ink, bold: true);
        label.SetPadding(Dp(10), 0, 0, 0);
        row.AddView(label);
        return row;
    }

    TextView Text(string text, float sp, Color color, bool bold = false)
    {
        var t = new TextView(this) { Text = text, TextSize = sp };
        t.SetTextColor(color);
        t.SetLineSpacing(0, 1.15f);
        if (bold) t.SetTypeface(Typeface.Create("sans-serif-medium", TypefaceStyle.Normal), TypefaceStyle.Normal);
        return t;
    }

    Drawable Rounded(Color fill, float radiusDp, Color? stroke = null)
    {
        var g = new GradientDrawable();
        g.SetColor(fill);
        g.SetCornerRadius(Dp(radiusDp));
        if (stroke is { } s) g.SetStroke(Math.Max(1, Dp(1)), s);
        return g;
    }

    Drawable Ripple(Drawable body) =>
        new RippleDrawable(ColorStateList.ValueOf(Color.Argb(48, p.Ink.R, p.Ink.G, p.Ink.B)), body, null);

    Button FilledButton(string text)
    {
        var b = BaseButton(text, 17);
        b.SetTextColor(p.AccInk);
        b.Background = Ripple(Rounded(p.Acc, 12));
        b.SetMinHeight(Dp(52));
        b.Tag = FilledTag;
        return b;
    }

    Button OutlineButton(string text, bool small = false)
    {
        var b = BaseButton(text, small ? 14 : 17);
        b.SetTextColor(p.Ink);
        b.Background = Ripple(Rounded(p.Raised, 12, p.Line));
        b.SetMinHeight(Dp(small ? 44 : 52));
        if (small) b.SetPadding(Dp(4), 0, Dp(4), 0);
        return b;
    }

    Button LinkButton(string text)
    {
        var b = BaseButton(text, 15);
        b.SetTextColor(p.Acc);
        b.Background = Ripple(new ColorDrawable(Color.Transparent));
        b.Gravity = GravityFlags.CenterVertical | GravityFlags.Start;
        b.SetPadding(0, 0, Dp(8), 0);
        b.SetMinHeight(Dp(48));
        return b;
    }

    Button BaseButton(string text, float sp)
    {
        var b = new Button(this) { Text = text, TextSize = sp };
        b.SetAllCaps(false);
        b.StateListAnimator = null;
        b.SetMinimumHeight(0);
        b.SetMinWidth(0);
        b.SetMinimumWidth(0);
        b.SetTypeface(Typeface.Create("sans-serif-medium", TypefaceStyle.Normal), TypefaceStyle.Normal);
        return b;
    }

    void StyleChip(ToggleButton chip)
    {
        var on = chip.Checked;
        chip.SetTextColor(on ? p.AccInk : p.Ink);
        chip.Background = Ripple(Rounded(on ? p.Acc : p.Raised, 12, on ? null : p.Line));
        chip.SetTypeface(Typeface.Create(on ? "sans-serif-medium" : "sans-serif", TypefaceStyle.Normal), TypefaceStyle.Normal);
    }

    View DateColumn(string label, out Button button, bool isFrom)
    {
        var col = new LinearLayout(this) { Orientation = Orientation.Vertical };
        col.AddView(Text(label, 14, p.Mute));
        var b = OutlineButton("");
        b.Click += (_, _) => PickDate(isFrom);
        col.AddView(b, Spaced(top: 4));
        button = b;
        return col;
    }

    // Like the Windows app: a disabled main button turns neutral grey rather than pale red.
    void SetEnabled(View v, bool on)
    {
        v.Enabled = on;
        if (v is Button b && ReferenceEquals(b.Tag, FilledTag))
        {
            b.SetTextColor(on ? p.AccInk : p.Mute);
            b.Background = on ? Ripple(Rounded(p.Acc, 12)) : Rounded(p.Line, 12);
        }
        else
        {
            v.Alpha = on ? 1f : 0.5f;
        }
    }

    static readonly Java.Lang.String FilledTag = new("filled");

    // ── Help ────────────────────────────────────────────────

    void FillHelp(LinearLayout box)
    {
        box.AddView(Text(S.T("HelpTitle"), 17, p.Ink, bold: true));
        box.AddView(Text(S.T("HelpIntro"), 15, p.Mute), Spaced(top: 6));
        var n = 1;
        foreach (var key in new[] { "A1", "A2", "A3" })
        {
            var row = Row();
            row.SetGravity(GravityFlags.Top);
            var num = Text(n++.ToString(), 14, p.AccInk, bold: true);
            num.Gravity = GravityFlags.Center;
            num.Background = Rounded(p.Acc, 12);
            row.AddView(num, new LinearLayout.LayoutParams(Dp(24), Dp(24)) { TopMargin = Dp(1) });
            var step = Text(S.T(key), 16, p.Ink);
            step.SetPadding(Dp(10), 0, 0, 0);
            row.AddView(step, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
            box.AddView(row, Spaced(top: 10));
        }
        box.AddView(Text(S.T("HelpOther"), 15, p.Mute), Spaced(top: 12));
    }

    void ShowHelpDialog()
    {
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        FillHelp(box);
        var scroll = new ScrollView(this);
        scroll.AddView(box);
        var dialog = new Dialog(this);
        dialog.RequestWindowFeature((int)WindowFeatures.NoTitle);
        var close = OutlineButton(S.T("Close"));
        close.Click += (_, _) => dialog.Dismiss();
        box.AddView(close, Spaced(top: 16));
        box.SetPadding(Dp(20), Dp(20), Dp(20), Dp(20));
        scroll.Background = Rounded(p.Panel, 16);
        dialog.SetContentView(scroll);
        dialog.Window?.SetBackgroundDrawable(new ColorDrawable(Color.Transparent));
        dialog.Window?.SetLayout((int)(Resources!.DisplayMetrics!.WidthPixels * 0.92), ViewGroup.LayoutParams.WrapContent);
        dialog.Show();
    }

    void SwitchLanguage()
    {
        if (exportCts != null || loading) return;
        var code = S.T("OtherLanguageCode");
        using (var e = prefs.Edit()!) { e.PutString("lang", code); e.Apply(); }
        S.Init(code, "");
        BuildUi();
    }

    // ── Loading ─────────────────────────────────────────────

    void PickFiles()
    {
        if (loading || exportCts != null) return;
        var intent = new Intent(Intent.ActionOpenDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("*/*");
        intent.PutExtra(Intent.ExtraAllowMultiple, true);
        intent.PutExtra(Intent.ExtraMimeTypes, new[] { "application/zip", "application/x-zip-compressed", "application/x-zip", "application/octet-stream", "text/plain", "image/*", "video/*" });
        try { StartActivityForResult(intent, PickRequest); }
        catch (ActivityNotFoundException) { }
    }

    void HandleIntent(Intent? intent)
    {
        if (intent?.Action is not (Intent.ActionSend or Intent.ActionSendMultiple or Intent.ActionView)) return;
        var uris = new List<Uri>();
        if (intent.ClipData is { } clip)
            for (var i = 0; i < clip.ItemCount; i++)
                if (clip.GetItemAt(i)?.Uri is { } u) uris.Add(u);
        if (uris.Count == 0 && intent.Action == Intent.ActionView && intent.Data is { } data) uris.Add(data);
        if (uris.Count == 0) uris.AddRange(StreamExtras(intent));
        Intent = new Intent(this, typeof(MainActivity));

        if (loading || exportCts != null)
        {
            Toast.MakeText(this, S.T("Busy"), ToastLength.Long)?.Show();
            return;
        }
        if (uris.Count == 0)
        {
            loadStatus = (S.T("ErrNoShared"), true, false);
            ShowSource();
            return;
        }
        _ = LoadAsync(uris);
    }

    static IEnumerable<Uri> StreamExtras(Intent intent)
    {
#pragma warning disable CA1422
        if (intent.Action == Intent.ActionSendMultiple)
        {
            var list = intent.GetParcelableArrayListExtra(Intent.ExtraStream);
            if (list != null)
                foreach (var o in list)
                    if (o is Uri u) yield return u;
        }
        else if (intent.GetParcelableExtra(Intent.ExtraStream) is Uri one)
        {
            yield return one;
        }
#pragma warning restore CA1422
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (resultCode != Result.Ok || data == null) return;
        if (requestCode == PickRequest)
        {
            var uris = new List<Uri>();
            if (data.ClipData is { } clip)
                for (var i = 0; i < clip.ItemCount; i++)
                    if (clip.GetItemAt(i)?.Uri is { } u) uris.Add(u);
            if (uris.Count == 0 && data.Data is { } one) uris.Add(one);
            if (uris.Count > 0) _ = LoadAsync(uris);
        }
        else if (requestCode == ZipRequest && data.Data is { } target)
        {
            _ = ExportZip(target);
        }
    }

    async Task LoadAsync(List<Uri> uris)
    {
        if (loading || exportCts != null) return;
        loading = true;
        loadStatus = (S.T("ReadingChat"), false, false);
        ShowSource();
        try
        {
            var resolver = ContentResolver!;
            var cache = CacheDir!.AbsolutePath;
            var (src, chat) = await Task.Run(() =>
            {
                var files = uris.Select(u => ToSourceFile(resolver, cache, u)).ToList();
                var s = MediaSource.Open(files);
                try
                {
                    var c = ChatParser.Parse(s.ChatText, s.Media);
                    if (c.MessageCount == 0) throw new UserFacingException(UserError.NoDatedMessages);
                    return (s, c);
                }
                catch
                {
                    s.Dispose();
                    throw;
                }
            });

            source?.Dispose();
            source = src;
            parsed = chat;
            sourceLabel = src.Title;
            loadStatus = (S.F("Loaded", S.N(chat.MessageCount), S.N(chat.Items.Count)), false, true);
            if (chat.FirstDate is { } first) from = first;
            if (chat.LastDate is { } last) to = last;
            exportStatus = null;
            loading = false;
            BuildUi();
        }
        catch (UserFacingException ex)
        {
            loadStatus = (S.Error(ex), true, false);
        }
        catch (Exception ex)
        {
            loadStatus = (S.F("ReadFailed", ex.Message), true, false);
        }
        finally
        {
            loading = false;
            ShowSource();
        }
    }

    // The name only feeds the chat title and the .zip check; output names never come from it.
    static SourceFile ToSourceFile(ContentResolver resolver, string cacheDir, Uri uri)
    {
        var name = "file";
        long size = -1;
        using (var c = resolver.Query(uri, ["_display_name", "_size"], null, null, null))
        {
            if (c != null && c.MoveToFirst())
            {
                if (!c.IsNull(0)) name = c.GetString(0) ?? name;
                if (!c.IsNull(1)) size = c.GetLong(1);
            }
        }
        name = Path.GetFileName(name.Replace('\\', '/'));
        var type = resolver.GetType(uri) ?? "";
        var isZip = type.Contains("zip", StringComparison.OrdinalIgnoreCase);
        if (isZip && !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) name += ".zip";
        isZip |= name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
        return new SourceFile(name, size, () => OpenRead(resolver, cacheDir, uri, isZip));
    }

    static Stream OpenRead(ContentResolver resolver, string cacheDir, Uri uri, bool needsSeek)
    {
        Stream stream;
        using (var pfd = resolver.OpenFileDescriptor(uri, "r") ?? throw new FileNotFoundException(uri.ToString()))
            stream = new FileStream(new SafeFileHandle((IntPtr)pfd.DetachFd(), ownsHandle: true), FileAccess.Read, 1 << 16);
        if (!needsSeek || stream.CanSeek) return stream;

        // Some providers hand over a pipe; a ZIP needs to seek, so it goes through a private cache file first.
        var temp = Path.Combine(cacheDir, "import-" + Guid.NewGuid().ToString("N") + ".zip");
        using (stream)
        using (var fs = File.Create(temp))
            stream.CopyTo(fs);
        return new FileStream(temp, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.DeleteOnClose);
    }

    void ShowSource()
    {
        if (sourceText == null) return;
        sourceText.Text = parsed != null ? sourceLabel : S.T("NoFile");
        sourceText.SetTextColor(parsed != null ? p.Ink : p.Mute);
        if (loadStatus is { } s)
        {
            loadText.Visibility = ViewStates.Visible;
            loadText.Text = s.Text;
            loadText.SetTextColor(s.Error ? p.Acc : s.Ok ? p.Ok : p.Mute);
        }
        else
        {
            loadText.Visibility = ViewStates.Gone;
        }
        SetEnabled(pickButton, !loading && exportCts == null);
        pickButton.Text = loading ? S.T("ReadingChat") : S.T("PickZip");
    }

    // ── Filters ─────────────────────────────────────────────

    void ShowDates()
    {
        fromButton.Text = S.ShortDate(from);
        toButton.Text = S.ShortDate(to);
    }

    void PickDate(bool isFrom)
    {
        var d = isFrom ? from : to;
        var dialog = new DatePickerDialog(this, (_, e) =>
        {
            var picked = DateOnly.FromDateTime(e.Date);
            if (isFrom) from = picked; else to = picked;
            ShowDates();
            Render();
        }, d.Year, d.Month - 1, d.Day);
        dialog.Show();
    }

    // "The chat's last N days" counts back from its last message, since an export is a snapshot.
    void ApplyRange(string tag)
    {
        var end = parsed?.LastDate ?? DateOnly.FromDateTime(DateTime.Today);
        to = end;
        from = tag == "all" ? parsed?.FirstDate ?? end.AddYears(-1) : end.AddDays(-int.Parse(tag) + 1);
        ShowDates();
        Render();
    }

    // ── Results ─────────────────────────────────────────────

    void Render()
    {
        if (groupList == null) return;
        thumbsCts.Cancel();
        thumbsCts = new CancellationTokenSource();
        groupList.RemoveAllViews();
        current = [];
        warnBox.Visibility = ViewStates.Gone;
        emptyText.Visibility = ViewStates.Gone;
        helpInline.Visibility = ViewStates.Gone;

        if (parsed == null)
        {
            SetCount(S.T("ChooseChatFirst"), "", emphasize: false);
            helpInline.Visibility = ViewStates.Visible;
            UpdateButtons();
            return;
        }
        if (days.Count == 0) { ShowEmpty(S.T("PickDays")); return; }
        if (from > to) { ShowEmpty(S.T("DatesReversed")); return; }

        var (items, omitted) = ChatParser.Filter(parsed, from, to, days, Files);
        current = items;

        var byDate = new SortedDictionary<DateOnly, (List<MediaItem> Items, int Missing)>(
            Comparer<DateOnly>.Create((a, b) => b.CompareTo(a)));
        foreach (var it in items)
        {
            if (!byDate.TryGetValue(it.When.Date, out var g)) byDate[it.When.Date] = g = ([], 0);
            g.Items.Add(it);
        }
        foreach (var o in omitted)
        {
            var g = byDate.TryGetValue(o.When.Date, out var found) ? found : ([], 0);
            byDate[o.When.Date] = (g.Items, g.Missing + 1);
        }

        expanded.Clear();
        foreach (var (date, g) in byDate)
        {
            if (g.Items.Count == 0) continue;
            expanded.Add(date);
            break;
        }
        foreach (var (date, g) in byDate)
            groupList.AddView(GroupView(date, g.Items, g.Missing), Spaced(top: 2));

        var withItems = byDate.Count(kv => kv.Value.Items.Count > 0);
        DayOfWeek? single = days.Count == 1 ? days.First() : null;
        SetCount(S.Count(items.Count, Files), items.Count > 0 ? "·  " + S.DaySpan(withItems, single) : "", emphasize: true);

        if (omitted.Count > 0)
        {
            var w = new SpannableString(S.F("WarnTitle", S.N(omitted.Count)) + S.T("WarnBody"));
            w.SetSpan(new StyleSpan(TypefaceStyle.Bold), 0, S.F("WarnTitle", S.N(omitted.Count)).Length, SpanTypes.ExclusiveExclusive);
            warnTitle.TextFormatted = w;
            warnBox.Visibility = ViewStates.Visible;
        }
        if (byDate.Count == 0)
        {
            emptyText.Text = S.T(Files ? "NoneFoundFiles" : "NoneFoundPhotos");
            emptyText.Visibility = ViewStates.Visible;
        }
        UpdateButtons();
    }

    void ShowEmpty(string text)
    {
        emptyText.Text = text;
        emptyText.Visibility = ViewStates.Visible;
        SetCount(S.Count(0, Files), "", emphasize: true);
        UpdateButtons();
    }

    void SetCount(string main, string sub, bool emphasize)
    {
        countMain.Text = main;
        countMain.TextSize = emphasize ? 26 : 17;
        countMain.SetTextColor(emphasize ? p.Ink : p.Mute);
        countSub.Text = sub;
    }

    void UpdateButtons()
    {
        var can = current.Count > 0 && exportCts == null && !loading;
        SetEnabled(galleryButton, can);
        SetEnabled(zipButton, can);
        var busy = exportCts != null;
        foreach (var b in rangeButtons) SetEnabled(b, !busy);
    }

    View GroupView(DateOnly date, List<MediaItem> items, int missing)
    {
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var head = Row();
        head.SetMinimumHeight(Dp(56));
        head.SetPadding(Dp(4), Dp(6), Dp(4), Dp(6));
        head.Background = Ripple(new ColorDrawable(Color.Transparent));
        var isOpen = expanded.Contains(date);
        var chevron = Text(isOpen ? "▾" : "▸", 18, p.Mute);
        chevron.SetPadding(0, 0, Dp(10), 0);
        head.AddView(chevron);
        var texts = new LinearLayout(this) { Orientation = Orientation.Vertical };
        texts.AddView(Text(S.DateTitle(date), 16, p.Ink, bold: true));
        var sub = S.Count(items.Count, Files) + (missing > 0 ? S.F("Missing", S.N(missing)) : "");
        texts.AddView(Text(sub, 14, missing > 0 ? p.Acc : p.Mute));
        head.AddView(texts, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1));
        head.ContentDescription = S.DateTitle(date) + ", " + sub;
        box.AddView(head);

        var body = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.AddView(body);
        if (isOpen) FillGroup(body, items);
        head.Click += (_, _) =>
        {
            if (!expanded.Remove(date))
            {
                expanded.Add(date);
                FillGroup(body, items);
                chevron.Text = "▾";
            }
            else
            {
                body.RemoveAllViews();
                chevron.Text = "▸";
            }
        };

        var line = new View(this);
        line.SetBackgroundColor(p.Line);
        box.AddView(line, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Math.Max(1, Dp(1))) { TopMargin = Dp(4) });
        return box;
    }

    void FillGroup(LinearLayout body, List<MediaItem> items)
    {
        body.RemoveAllViews();
        if (items.Count == 0)
        {
            var empty = Text(S.T("EmptyDay"), 14, p.Mute);
            empty.SetPadding(Dp(4), 0, 0, Dp(10));
            body.AddView(empty);
            return;
        }
        var width = Resources!.DisplayMetrics!.WidthPixels - Dp(16 * 2 + 16 * 2);
        var gap = Dp(4);
        var cols = Math.Max(3, (int)(width / (Density * 110)));
        var size = (width - gap * (cols - 1)) / cols;
        var token = thumbsCts.Token;
        LinearLayout? row = null;
        for (var i = 0; i < items.Count; i++)
        {
            if (i % cols == 0)
            {
                row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                body.AddView(row, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, size) { BottomMargin = gap });
            }
            var tile = Tile(items[i], size, token);
            row!.AddView(tile, new LinearLayout.LayoutParams(size, size) { RightMargin = i % cols == cols - 1 ? 0 : gap });
        }
        var spacer = new View(this);
        body.AddView(spacer, new LinearLayout.LayoutParams(1, Dp(6)));
    }

    View Tile(MediaItem item, int size, CancellationToken token)
    {
        var frame = new FrameLayout(this) { ContentDescription = item.Name };
        frame.Background = Rounded(p.Tile, 8);
        frame.ClipToOutline = true;
        if (item.IsVideo)
        {
            var label = Text("▶  " + S.T("VideoTile"), 13, p.Mute);
            label.Gravity = GravityFlags.Center;
            frame.AddView(label, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
            return frame;
        }
        var image = new ImageView(this);
        image.SetScaleType(ImageView.ScaleType.CenterCrop);
        frame.AddView(image, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        frame.Click += (_, _) => ShowPhoto(item);
        if (item.Entry.Length <= ThumbLimit) _ = LoadThumb(image, item, size, token);
        return frame;
    }

    async Task LoadThumb(ImageView image, MediaItem item, int size, CancellationToken token)
    {
        try
        {
            await thumbGate.WaitAsync(token);
            Bitmap? bmp;
            try { bmp = await Task.Run(() => Decode(item.Entry.ReadAll(), size), token); }
            finally { thumbGate.Release(); }
            if (!token.IsCancellationRequested && bmp != null) image.SetImageBitmap(bmp);
        }
        catch { }
    }

    static Bitmap? Decode(byte[] data, int target)
    {
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(data, 0, data.Length, bounds);
        if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0) return null;
        var sample = 1;
        while (bounds.OutWidth / (sample * 2) >= target && bounds.OutHeight / (sample * 2) >= target) sample *= 2;
        return BitmapFactory.DecodeByteArray(data, 0, data.Length, new BitmapFactory.Options { InSampleSize = sample });
    }

    void ShowPhoto(MediaItem item)
    {
        var dialog = new Dialog(this, Android.Resource.Style.ThemeBlackNoTitleBarFullScreen);
        var image = new ImageView(this);
        image.SetBackgroundColor(Color.Black);
        image.SetScaleType(ImageView.ScaleType.FitCenter);
        image.ContentDescription = item.Name;
        image.Click += (_, _) => dialog.Dismiss();
        dialog.SetContentView(image);
        dialog.Show();
        var m = Resources!.DisplayMetrics!;
        var target = Math.Max(m.WidthPixels, m.HeightPixels);
        _ = Task.Run(() =>
        {
            try { return item.Entry.Length <= ThumbLimit * 2 ? Decode(item.Entry.ReadAll(), target / 2) : null; }
            catch { return null; }
        }).ContinueWith(t =>
        {
            if (t.Result != null) image.SetImageBitmap(t.Result);
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    // ── Saving ──────────────────────────────────────────────

    string ExportName()
    {
        if (days.Count == 1) return S.F(Files ? "ExportOneV" : "ExportOne", S.DayName(days.First()));
        return S.T(Files ? "ExportManyV" : "ExportMany");
    }

    void SaveZip()
    {
        if (current.Count == 0 || exportCts != null) return;
        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("application/zip");
        intent.PutExtra(Intent.ExtraTitle, ExportName() + ".zip");
        try { StartActivityForResult(intent, ZipRequest); }
        catch (ActivityNotFoundException) { }
    }

    async Task ExportZip(Uri target)
    {
        if (current.Count == 0 || exportCts != null) return;
        var items = current;
        var resolver = ContentResolver!;
        await RunExport(items.Count, (progress, ct) =>
        {
            try
            {
                using (var os = resolver.OpenOutputStream(target, "wt") ?? throw new IOException(target.ToString()))
                    Exporter.ToZip(items, os, progress, ct);
            }
            catch
            {
                // No .part file on a document, so a stopped or failed ZIP is removed instead.
                try { DocumentsContract.DeleteDocument(resolver, target); } catch { }
                throw;
            }
            return S.F("SavedZip", S.N(items.Count));
        }, S.T("CancelledZip"));
    }

    void SaveGallery()
    {
        if (current.Count == 0 || exportCts != null) return;
        if (Build.VERSION.SdkInt < BuildVersionCodes.Q &&
            CheckSelfPermission(Manifest.Permission.WriteExternalStorage) != Permission.Granted)
        {
            pendingGallery = current;
            RequestPermissions([Manifest.Permission.WriteExternalStorage], StorageRequest);
            return;
        }
        _ = ExportGallery(current);
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode != StorageRequest) return;
        var items = pendingGallery;
        pendingGallery = null;
        if (grantResults.Length > 0 && grantResults[0] == Permission.Granted && items != null)
        {
            _ = ExportGallery(items);
        }
        else
        {
            exportStatus = (S.T("NeedStorage"), true, false);
            ShowExport();
        }
    }

    async Task ExportGallery(List<MediaItem> items)
    {
        var album = ExportName();
        var resolver = ContentResolver!;
        await RunExport(items.Count, (progress, ct) =>
        {
            var r = Build.VERSION.SdkInt >= BuildVersionCodes.Q
                ? Gallery.SaveToMediaStore(resolver, items, album, progress, ct)
                : Gallery.SaveToPictures(this, items, album, progress, ct);
            var msg = S.F("SavedGallery", S.N(r.Written), album);
            if (r.AlreadyThere > 0) msg += S.F("AlreadyThere", S.N(r.AlreadyThere));
            return msg;
        }, S.T("CancelledGallery"));
    }

    async Task RunExport(int total, Func<IProgress<int>, CancellationToken, string> work, string cancelled)
    {
        exportCts = new CancellationTokenSource();
        exportTotal = total;
        exportDone = 0;
        exportStatus = (S.T("Saving"), false, false);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        ShowExport();
        UpdateButtons();
        ShowSource();

        var progress = new Progress<int>(n =>
        {
            exportDone = n;
            exportStatus = (S.F("SavingN", S.N(n), S.N(total)), false, false);
            ShowExport();
        });
        var token = exportCts.Token;
        try
        {
            var message = await Task.Run(() => work(progress, token), token);
            exportStatus = (message, false, true);
        }
        catch (OperationCanceledException)
        {
            exportStatus = (cancelled, false, false);
        }
        catch (Exception ex)
        {
            exportStatus = (S.F("SaveFailed", ex is UserFacingException u ? S.Error(u) : ex.Message), true, false);
        }
        finally
        {
            exportCts.Dispose();
            exportCts = null;
            Window?.ClearFlags(WindowManagerFlags.KeepScreenOn);
            ShowExport();
            UpdateButtons();
            ShowSource();
        }
    }

    void ShowExport()
    {
        if (exportText == null) return;
        var busy = exportCts != null;
        exportBar.Visibility = busy ? ViewStates.Visible : ViewStates.Gone;
        exportBar.Max = Math.Max(1, exportTotal);
        exportBar.Progress = exportDone;
        stopButton.Visibility = busy ? ViewStates.Visible : ViewStates.Gone;
        if (exportStatus is { } s)
        {
            exportText.Visibility = ViewStates.Visible;
            exportText.Text = s.Text;
            exportText.SetTextColor(s.Error ? p.Acc : s.Ok ? p.Ok : p.Ink);
        }
        else
        {
            exportText.Visibility = ViewStates.Gone;
        }
    }
}
