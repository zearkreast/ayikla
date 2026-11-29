using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Ayikla;

public partial class App : Application
{
    public static bool Dark { get; private set; }

    public static AppSettings Settings { get; private set; } = new();

    public static string TempDir { get; } = Path.Combine(Path.GetTempPath(), "Ayikla");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Usage: Ayikla.exe [file-or-folder ...]
        //        Ayikla.exe --shot <png> [--dark|--light] [--lang tr|en] [input]
        //          renders the window to a PNG off screen and exits, for checking the layout.
        var args = e.Args.ToList();
        string? shot = Take(args, "--shot");
        var lang = Take(args, "--lang");
        bool? forceDark = args.Remove("--dark") ? true : args.Remove("--light") ? false : null;

        Settings = shot == null ? AppSettings.Load() : new AppSettings();
        L.Init(lang ?? Settings.Language);
        Dark = forceDark ?? SystemPrefersDark();
        ApplyPalette();
        SystemParameters.StaticPropertyChanged += (_, ev) =>
        {
            if (ev.PropertyName == nameof(SystemParameters.HighContrast)) ApplyPalette();
        };

        DispatcherUnhandledException += (_, ex) =>
        {
            MessageBox.Show(ex.Exception.Message, L.T("UnexpectedTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };

        var window = new MainWindow(args, shot);
        MainWindow = window;
        window.Show();
    }

    static string? Take(List<string> args, string flag)
    {
        var i = args.IndexOf(flag);
        if (i < 0 || i + 1 >= args.Count) return null;
        var value = args[i + 1];
        args.RemoveRange(i, 2);
        return value;
    }

    // Loc strings are fixed when XAML loads, so a language change rebuilds the window.
    public void SwitchLanguage(MainWindow old, string code, IReadOnlyList<string> reopen)
    {
        Settings.Language = code;
        L.Init(code);
        var window = new MainWindow(reopen, null);
        MainWindow = window;
        window.Show();
        old.Close();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { if (Directory.Exists(TempDir)) Directory.Delete(TempDir, recursive: true); } catch { }
        base.OnExit(e);
    }

    static bool SystemPrefersDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    void ApplyPalette()
    {
        if (SystemParameters.HighContrast)
        {
            // Windows high contrast themes pick the colours; the app only maps its roles onto them.
            Set("Bg", SystemColors.WindowBrush); Set("Panel", SystemColors.WindowBrush); Set("Raised", SystemColors.WindowBrush);
            Set("Ink", SystemColors.WindowTextBrush); Set("Mute", SystemColors.WindowTextBrush); Set("Line", SystemColors.WindowTextBrush);
            Set("Hover", SystemColors.HighlightBrush); Set("Acc", SystemColors.HighlightBrush); Set("AccInk", SystemColors.HighlightTextBrush);
            Set("Ok", SystemColors.WindowTextBrush); Set("WarnBg", SystemColors.WindowBrush); Set("Tile", SystemColors.ControlBrush);
            return;
        }

        var p = Dark
            ? new Dictionary<string, string>
            {
                ["Bg"] = "#171513", ["Panel"] = "#201E1B", ["Raised"] = "#292623", ["Ink"] = "#EFEBE6", ["Mute"] = "#A9A29A",
                ["Line"] = "#3A3632", ["Hover"] = "#2E2B27", ["Acc"] = "#EF6A4F", ["AccInk"] = "#1A0E0B", ["Ok"] = "#6FC38C",
                ["WarnBg"] = "#3A2420", ["Tile"] = "#2E2B27",
            }
            : new Dictionary<string, string>
            {
                ["Bg"] = "#E7E4DF", ["Panel"] = "#FCFBF9", ["Raised"] = "#F3F1ED", ["Ink"] = "#141210", ["Mute"] = "#5D5852",
                ["Line"] = "#D4CFC8", ["Hover"] = "#EFECE7", ["Acc"] = "#C8371E", ["AccInk"] = "#FFFFFF", ["Ok"] = "#1F6B3A",
                ["WarnBg"] = "#FBEEE6", ["Tile"] = "#E4E0DA",
            };
        foreach (var (key, hex) in p)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            Resources[key] = brush;
        }
    }

    void Set(string key, Brush brush) => Resources[key] = brush;
}
