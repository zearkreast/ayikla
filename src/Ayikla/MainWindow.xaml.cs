using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ayikla.Core;
using Microsoft.Win32;

namespace Ayikla;

public sealed record Step(string Number, string Text);

public partial class MainWindow : Window
{
    static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    readonly AppSettings settings = App.Settings;
    readonly HashSet<DayOfWeek> days;
    readonly ObservableCollection<DateGroup> groups = [];
    readonly bool shotMode;

    MediaSource? source;
    ParsedChat? parsed;
    IReadOnlyList<string> sourcePaths = [];
    List<MediaItem> current = [];
    CancellationTokenSource thumbsCts = new();
    CancellationTokenSource? exportCts;
    string? revealTarget;
    bool revealSelects;
    bool loading;
    bool quiet;

    public MainWindow(IReadOnlyList<string> paths, string? shotPath)
    {
        InitializeComponent();
        // DatePicker formats with the system culture unless its own Language is set.
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag);
        FromDate.Language = Language;
        ToDate.Language = Language;
        shotMode = shotPath != null;

        days = settings.Days.Where(d => d is >= 0 and <= 6).Select(d => (DayOfWeek)d).ToHashSet();
        if (days.Count == 0) days.Add(DayOfWeek.Wednesday);
        foreach (var day in WeekOrder)
        {
            var chip = new ToggleButton
            {
                Content = L.ShortDayName(day),
                Tag = day,
                ToolTip = L.DayName(day),
                IsChecked = days.Contains(day),
                Style = (Style)FindResource("Chip"),
            };
            chip.Checked += Day_Toggled;
            chip.Unchecked += Day_Toggled;
            AutomationProperties.SetName(chip, L.DayName(day));
            DayPanel.Children.Add(chip);
        }

        AndroidSteps.ItemsSource = new[] { new Step("1", L.T("A1")), new Step("2", L.T("A2")), new Step("3", L.T("A3")) };
        IPhoneSteps.ItemsSource = new[] { new Step("1", L.T("I1")), new Step("2", L.T("I2")), new Step("3", L.T("I3")) };
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionText.Text = L.F("Version", version is null ? "?" : $"{version.Major}.{version.Minor}.{version.Build}");

        quiet = true;
        ToDate.SelectedDate = DateTime.Today;
        FromDate.SelectedDate = DateTime.Today.AddDays(-90);
        VideoBox.IsChecked = settings.Video;
        quiet = false;

        GroupList.ItemsSource = groups;
        SourceInitialized += (_, _) => Native.UseDarkTitleBar(this, App.Dark);
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += OnClosing;
        Render();

        if (shotMode)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = -30000;
            Height = 1040;
            ShowActivated = false;
            ShowInTaskbar = false;
        }
        else
        {
            RestoreSize();
        }

        Loaded += async (_, _) =>
        {
            if (paths.Count > 0) await LoadAsync(paths);
            if (shotPath != null) await TakeShot(shotPath);
        };
    }

    void RestoreSize()
    {
        var area = SystemParameters.WorkArea;
        if (settings.Width >= MinWidth && settings.Height >= MinHeight)
        {
            Width = Math.Min(settings.Width, area.Width);
            Height = Math.Min(settings.Height, area.Height);
        }
        if (settings.Maximized) WindowState = WindowState.Maximized;
    }

    bool Files => VideoBox.IsChecked == true;

    // ── Loading ─────────────────────────────────────────────

    async Task LoadAsync(IReadOnlyList<string> paths)
    {
        if (loading || exportCts != null) return;
        loading = true;
        SetPickEnabled(false);
        SourceName.Text = paths.Count == 1 ? Path.GetFileName(paths[0].TrimEnd('\\', '/')) : L.F("ItemsChosen", paths.Count);
        ShowLoadStatus(L.T("ReadingChat"), "Mute");
        DropText.Text = L.T("Reading");
        Cursor = Cursors.AppStarting;
        try
        {
            var (src, chat) = await Task.Run(() =>
            {
                var s = MediaSource.Load(paths);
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
            sourcePaths = paths;
            SourceName.Text = src.Title;
            SourceName.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
            SourceName.FontWeight = FontWeights.SemiBold;
            SourceName.ToolTip = string.Join("\n", paths);
            Title = $"{src.Title} — {L.T("AppName")}";
            ShowLoadStatus(L.F("Loaded", L.N(chat.MessageCount), L.N(chat.Items.Count)), "Ok");

            quiet = true;
            if (chat.FirstDate is { } first) FromDate.SelectedDate = first.ToDateTime(TimeOnly.MinValue);
            if (chat.LastDate is { } last) ToDate.SelectedDate = last.ToDateTime(TimeOnly.MinValue);
            quiet = false;
            ExportPanel.Visibility = Visibility.Collapsed;
            HelpView.Visibility = Visibility.Collapsed;
            Render();
        }
        catch (UserFacingException ex)
        {
            ShowLoadStatus(L.Error(ex), "Acc");
        }
        catch (Exception ex)
        {
            ShowLoadStatus(L.F("ReadFailed", ex.Message), "Acc");
        }
        finally
        {
            loading = false;
            Cursor = null;
            SetPickEnabled(true);
            DropText.Text = L.T(parsed == null ? "DropHere" : "DropAnother");
            bool done = parsed != null;
            Step1Badge.Style = (Style)FindResource(done ? "StepDone" : "StepNum");
            Step1Num.Visibility = done ? Visibility.Collapsed : Visibility.Visible;
            Step1Tick.Visibility = done ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    void SetPickEnabled(bool on)
    {
        PickZipButton.IsEnabled = on;
        PickFolderButton.IsEnabled = on;
    }

    void ShowLoadStatus(string text, string brush)
    {
        LoadStatus.Text = text;
        LoadStatus.Visibility = Visibility.Visible;
        LoadStatus.SetResourceReference(TextBlock.ForegroundProperty, brush);
        LoadStatus.FontWeight = brush == "Acc" ? FontWeights.SemiBold : FontWeights.Normal;
    }

    void PickZip_Click(object sender, RoutedEventArgs e) => PickZip();

    void PickZip()
    {
        if (loading || exportCts != null) return;
        var dlg = new OpenFileDialog { Title = L.T("PickExportTitle"), Filter = L.T("ExportFilter"), Multiselect = true };
        if (dlg.ShowDialog(this) == true) _ = LoadAsync(dlg.FileNames);
    }

    void PickFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = L.T("PickFolderTitle") };
        if (dlg.ShowDialog(this) == true) _ = LoadAsync([dlg.FolderName]);
    }

    void OnDragOver(object sender, DragEventArgs e)
    {
        var accept = e.Data.GetDataPresent(DataFormats.FileDrop) && !loading && exportCts == null;
        e.Effects = accept ? DragDropEffects.Copy : DragDropEffects.None;
        DropBorder.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, accept ? "Acc" : "Line");
        e.Handled = true;
    }

    void OnDragLeave(object sender, DragEventArgs e) =>
        DropBorder.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Line");

    void OnDrop(object sender, DragEventArgs e)
    {
        DropBorder.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Line");
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths) _ = LoadAsync(paths);
    }

    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (ctrl && e.Key == Key.O) { PickZip(); e.Handled = true; }
        else if (ctrl && e.Key == Key.S && FolderButton.IsEnabled)
        {
            if (shift) SaveZip_Click(this, e); else SaveFolder_Click(this, e);
            e.Handled = true;
        }
        else if (e.Key == Key.F1) { ShowHelp(); e.Handled = true; }
        else if (e.Key == Key.Escape && parsed != null && HelpView.Visibility == Visibility.Visible) { HideHelp(); e.Handled = true; }
    }

    // ── Help ────────────────────────────────────────────────

    void Help_Click(object sender, RoutedEventArgs e) => ShowHelp();

    void HelpBack_Click(object sender, RoutedEventArgs e) => HideHelp();

    void ShowHelp()
    {
        HelpView.Visibility = Visibility.Visible;
        HelpBack.Visibility = parsed != null ? Visibility.Visible : Visibility.Collapsed;
        HelpView.ScrollToTop();
    }

    void HideHelp()
    {
        if (parsed == null) return;
        HelpView.Visibility = Visibility.Collapsed;
    }

    void Language_Click(object sender, RoutedEventArgs e)
    {
        if (exportCts != null || loading) return;
        ((App)Application.Current).SwitchLanguage(this, L.T("OtherLanguageCode"), sourcePaths);
    }

    // ── Filters ─────────────────────────────────────────────

    void Day_Toggled(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton { Tag: DayOfWeek day } chip) return;
        if (chip.IsChecked == true) days.Add(day); else days.Remove(day);
        Render();
    }

    void Date_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!quiet) Render();
    }

    void Option_Changed(object sender, RoutedEventArgs e)
    {
        if (!quiet) Render();
    }

    // "The chat's last N days" counts back from its last message, since an export is a snapshot.
    void Range_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag }) return;
        var end = parsed?.LastDate?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        quiet = true;
        ToDate.SelectedDate = end;
        FromDate.SelectedDate = tag == "all"
            ? parsed?.FirstDate?.ToDateTime(TimeOnly.MinValue) ?? end.AddYears(-1)
            : end.AddDays(-int.Parse(tag) + 1);
        quiet = false;
        Render();
    }

    // ── Results ─────────────────────────────────────────────

    void Render()
    {
        if (!IsInitialized) return;
        thumbsCts.Cancel();
        thumbsCts = new CancellationTokenSource();
        groups.Clear();
        current = [];
        WarnBox.Visibility = Visibility.Collapsed;

        if (parsed == null)
        {
            SetCount(L.T("ChooseChatFirst"), "", emphasize: false);
            EmptyText.Visibility = Visibility.Collapsed;
            UpdateButtons();
            return;
        }
        if (days.Count == 0)
        {
            ShowEmpty(L.T("PickDays"));
            return;
        }
        var from = DateOnly.FromDateTime(FromDate.SelectedDate ?? DateTime.MinValue);
        var to = DateOnly.FromDateTime(ToDate.SelectedDate ?? DateTime.MaxValue);
        if (from > to)
        {
            ShowEmpty(L.T("DatesReversed"));
            return;
        }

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

        foreach (var (date, g) in byDate)
            groups.Add(new DateGroup(date, g.Items, g.Missing, Files, thumbsCts.Token));

        var withItems = byDate.Count(kv => kv.Value.Items.Count > 0);
        DayOfWeek? single = days.Count == 1 ? days.First() : null;
        SetCount(L.Count(items.Count, Files), items.Count > 0 ? "  ·  " + L.DaySpan(withItems, single) : "", emphasize: true);

        if (omitted.Count > 0)
        {
            WarnTitle.Text = L.F("WarnTitle", L.N(omitted.Count));
            WarnBox.Visibility = Visibility.Visible;
        }

        var firstWithItems = groups.FirstOrDefault(g => !g.IsEmpty);
        if (firstWithItems != null) firstWithItems.IsExpanded = true;

        EmptyText.Text = L.T(Files ? "NoneFoundFiles" : "NoneFoundPhotos");
        EmptyText.Visibility = groups.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateButtons();
    }

    void ShowEmpty(string text)
    {
        EmptyText.Text = text;
        EmptyText.Visibility = Visibility.Visible;
        SetCount(L.Count(0, Files), "", emphasize: true);
        UpdateButtons();
    }

    void SetCount(string main, string sub, bool emphasize)
    {
        CountMain.Text = main;
        CountMain.FontSize = emphasize ? 26 : 16;
        CountMain.FontWeight = emphasize ? FontWeights.Bold : FontWeights.Normal;
        CountMain.SetResourceReference(TextElement.ForegroundProperty, emphasize ? "Ink" : "Mute");
        CountSub.Text = sub;
    }

    void UpdateButtons()
    {
        var can = current.Count > 0 && exportCts == null;
        ZipButton.IsEnabled = can;
        FolderButton.IsEnabled = can;
    }

    async void Thumb_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Thumb t) return;
        try
        {
            Directory.CreateDirectory(App.TempDir);
            var w = t.Item.When;
            var path = Path.Combine(App.TempDir, $"{w.Year:D4}-{w.Month:D2}-{w.Day:D2}_{w.Hour:D2}-{w.Minute:D2}_{t.Item.Name}");
            if (!File.Exists(path)) await Task.Run(() => t.Item.Entry.SaveTo(path));
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.F("OpenFailed", ex.Message), L.T("AppName"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ── Saving ──────────────────────────────────────────────

    string ExportName()
    {
        if (days.Count == 1) return L.F(Files ? "ExportOneV" : "ExportOne", L.DayName(days.First()));
        return L.T(Files ? "ExportManyV" : "ExportMany");
    }

    string StartFolder() =>
        settings.LastFolder is { } f && Directory.Exists(f) ? f : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

    async void SaveFolder_Click(object sender, RoutedEventArgs e)
    {
        if (current.Count == 0 || exportCts != null) return;
        var dlg = new OpenFolderDialog { Title = L.T("SaveWhereTitle"), InitialDirectory = StartFolder() };
        if (dlg.ShowDialog(this) != true) return;
        settings.LastFolder = dlg.FolderName;
        var target = Path.Combine(dlg.FolderName, ExportName());
        var items = current;

        await RunExport(items.Count, (progress, ct) =>
        {
            var r = Exporter.ToFolder(items, target, progress, ct);
            var msg = L.F("SavedFolder", L.N(r.Written), target);
            if (r.AlreadyThere > 0) msg += L.F("AlreadyThere", L.N(r.AlreadyThere));
            return msg;
        }, target, selects: false, cancelled: L.T("CancelledFolder"));
    }

    async void SaveZip_Click(object sender, RoutedEventArgs e)
    {
        if (current.Count == 0 || exportCts != null) return;
        var dlg = new SaveFileDialog
        {
            Title = L.T("SaveZipTitle"),
            Filter = L.T("ZipFilter"),
            FileName = ExportName() + ".zip",
            InitialDirectory = StartFolder(),
        };
        if (dlg.ShowDialog(this) != true) return;
        settings.LastFolder = Path.GetDirectoryName(dlg.FileName);
        var zipPath = dlg.FileName;
        var items = current;

        await RunExport(items.Count, (progress, ct) =>
        {
            Exporter.ToZip(items, zipPath, progress, ct);
            return L.F("SavedZip", L.N(items.Count), zipPath);
        }, zipPath, selects: true, cancelled: L.T("CancelledZip"));
    }

    async Task RunExport(int total, Func<IProgress<int>, CancellationToken, string> work, string reveal, bool selects, string cancelled)
    {
        exportCts = new CancellationTokenSource();
        UpdateButtons();
        SetPickEnabled(false);
        ExportPanel.Visibility = Visibility.Visible;
        ExportProgress.Visibility = Visibility.Visible;
        ExportProgress.Maximum = total;
        ExportProgress.Value = 0;
        CancelButton.Visibility = Visibility.Visible;
        RevealButton.Visibility = Visibility.Collapsed;
        ExportStatus.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        ExportStatus.Text = L.T("Saving");

        var progress = new Progress<int>(n =>
        {
            ExportProgress.Value = n;
            ExportStatus.Text = L.F("SavingN", L.N(n), L.N(total));
        });
        var token = exportCts.Token;
        try
        {
            var message = await Task.Run(() => work(progress, token), token);
            ExportStatus.SetResourceReference(TextBlock.ForegroundProperty, "Ok");
            ExportStatus.Text = message;
            revealTarget = reveal;
            revealSelects = selects;
            RevealButton.Content = L.T(selects ? "ShowFile" : "OpenFolder");
            RevealButton.Visibility = Visibility.Visible;
        }
        catch (OperationCanceledException)
        {
            ExportStatus.Text = cancelled;
        }
        catch (Exception ex)
        {
            ExportStatus.SetResourceReference(TextBlock.ForegroundProperty, "Acc");
            ExportStatus.Text = L.F("SaveFailed", ex is UserFacingException u ? L.Error(u) : ex.Message);
        }
        finally
        {
            exportCts.Dispose();
            exportCts = null;
            ExportProgress.Visibility = Visibility.Collapsed;
            CancelButton.Visibility = Visibility.Collapsed;
            SetPickEnabled(true);
            UpdateButtons();
        }
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => exportCts?.Cancel();

    void Reveal_Click(object sender, RoutedEventArgs e)
    {
        if (revealTarget == null) return;
        try
        {
            if (revealSelects) Process.Start("explorer.exe", $"/select,\"{revealTarget}\"");
            else Process.Start(new ProcessStartInfo(revealTarget) { UseShellExecute = true });
        }
        catch { }
    }

    void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        exportCts?.Cancel();
        thumbsCts.Cancel();
        source?.Dispose();
        if (shotMode) return;
        settings.Days = days.Select(d => (int)d).Order().ToArray();
        settings.Video = VideoBox.IsChecked == true;
        settings.Maximized = WindowState == WindowState.Maximized;
        settings.Width = RestoreBounds.Width;
        settings.Height = RestoreBounds.Height;
        settings.Save();
    }

    // ── Screenshot mode, for checking the layout without driving the screen ──

    async Task TakeShot(string path)
    {
        foreach (var g in groups.Where(g => g.IsExpanded)) await g.Loaded;
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        await Task.Delay(400);

        Root.SetResourceReference(Panel.BackgroundProperty, "Bg");
        Root.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(this);
        var bmp = new RenderTargetBitmap(
            (int)Math.Ceiling(Root.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(Root.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bmp.Render(Root);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using (var fs = File.Create(path)) enc.Save(fs);
        Close();
    }
}
