using System.Globalization;
using Ayikla.Core;

namespace Ayikla.Droid;

// Every piece of interface text on Android, in Turkish and English. Each key must exist in both tables.
// No Android types here: the test runner compiles this file to check the keys.
public static class S
{
    public static bool English { get; private set; }

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("tr-TR");

    public static void Init(string setting, string systemLanguage)
    {
        English = setting switch
        {
            "tr" => false,
            "en" => true,
            _ => systemLanguage != "tr",
        };
        Culture = CultureInfo.GetCultureInfo(English ? "en-GB" : "tr-TR");
    }

    public static string T(string key) => (English ? En : Tr).TryGetValue(key, out var s) ? s : key;

    public static string F(string key, params object[] args) => string.Format(Culture, T(key), args);

    public static string N(int n) => n.ToString("N0", Culture);

    public static string DayName(DayOfWeek d) => Culture.DateTimeFormat.GetDayName(d);

    public static string ShortDayName(DayOfWeek d) => T("Day" + (int)d);

    public static string DateTitle(DateOnly date) =>
        date.ToString(English ? "dddd, d MMMM yyyy" : "d MMMM yyyy, dddd", Culture);

    public static string ShortDate(DateOnly date) => date.ToString("d MMM yyyy", Culture);

    public static string Count(int n, bool files) =>
        English
            ? $"{N(n)} {(files ? (n == 1 ? "file" : "files") : (n == 1 ? "photo" : "photos"))}"
            : $"{N(n)} {(files ? "dosya" : "fotoğraf")}";

    public static string DaySpan(int n, DayOfWeek? single)
    {
        if (English)
        {
            var what = single is { } d ? DayName(d) + (n == 1 ? "" : "s") : n == 1 ? "day" : "days";
            return $"on {N(n)} {what}";
        }
        return single is { } t ? $"{N(n)} {DayName(t).ToLower(Culture)}" : $"{N(n)} gün";
    }

    public static string Error(UserFacingException e) => e.Error switch
    {
        UserError.NoChatText => T("ErrNoChat"),
        UserError.NotAZip => F("ErrNotZip", e.Detail ?? ""),
        UserError.DamagedEntry => T("ErrDamaged"),
        UserError.NoDatedMessages => T("ErrNoDated"),
        _ => e.Message,
    };

    static readonly Dictionary<string, string> Tr = new()
    {
        ["AppName"] = "Ayıkla",
        ["Lead"] = "WhatsApp'ta bir gruptan dışa aktardığınız sohbetten, seçtiğiniz günlerde gönderilmiş fotoğrafları ayıklar. Tarih, fotoğrafın telefona indiği gün değil, mesajın gönderildiği gündür.",
        ["Step1"] = "Sohbeti seçin",
        ["PickZip"] = "ZIP seç",
        ["ShareHint"] = "Ya da WhatsApp'ta sohbeti dışa aktarırken paylaşım listesinden Ayıkla'yı seçin.",
        ["NoFile"] = "Henüz dosya seçilmedi.",
        ["HowTo"] = "WhatsApp'tan nasıl dışa aktarılır?",
        ["Step2"] = "Hangi günler?",
        ["From"] = "Başlangıç",
        ["To"] = "Bitiş",
        ["LastOf"] = "Sohbetin son…",
        ["R30"] = "30 günü",
        ["R3m"] = "3 ayı",
        ["R1y"] = "1 yılı",
        ["RAll"] = "Tümü",
        ["Videos"] = "Videoları da dahil et",
        ["PrivacyBold"] = "Dosyalarınız bu telefondan çıkmaz.",
        ["PrivacyRest"] = " Uygulamanın internet izni yok; her şey bu telefonda yapılır.",
        ["Version"] = "Sürüm {0}",
        ["OtherLanguage"] = "English",
        ["OtherLanguageCode"] = "en",
        ["Results"] = "Sonuç",
        ["SaveGallery"] = "Galeriye kaydet",
        ["SaveZip"] = "ZIP olarak kaydet",
        ["ChooseChatFirst"] = "Önce sohbeti seçin",
        ["Stop"] = "Durdur",
        ["WarnTitle"] = "{0} medya dışa aktarmaya dahil edilmemiş.",
        ["WarnBody"] = " WhatsApp büyük sohbetlerde eski medyayı dışa aktarmaya koymayabiliyor. Aşağıda “eksik” yazan günlerde, WhatsApp'ta o tarihe gidip bu fotoğrafları elle kaydedin.",
        ["EmptyDay"] = "Bu günün medyası dışa aktarmada yok.",
        ["Missing"] = " · {0} eksik",
        ["ReadingChat"] = "Sohbet okunuyor…",
        ["Loaded"] = "{0} mesaj ve {1} medya dosyası okundu.",
        ["ReadFailed"] = "Dosya okunamadı: {0}",
        ["ItemsChosen"] = "{0} dosya seçildi",
        ["PickDays"] = "En az bir gün seçin.",
        ["DatesReversed"] = "Başlangıç tarihi bitişten sonra. Tarihleri düzeltin.",
        ["NoneFoundPhotos"] = "Bu günlerde ve bu tarih aralığında gönderilmiş fotoğraf yok.",
        ["NoneFoundFiles"] = "Bu günlerde ve bu tarih aralığında gönderilmiş fotoğraf ya da video yok.",
        ["ExportOne"] = "{0} fotoğrafları",
        ["ExportOneV"] = "{0} fotoğraf ve videoları",
        ["ExportMany"] = "WhatsApp fotoğrafları",
        ["ExportManyV"] = "WhatsApp fotoğraf ve videoları",
        ["Saving"] = "Kaydediliyor…",
        ["SavingN"] = "Kaydediliyor… {0} / {1}",
        ["SavedGallery"] = "{0} dosya galeriye kaydedildi, “{1}” albümünde.",
        ["AlreadyThere"] = " ({0} tanesi zaten oradaydı)",
        ["SavedZip"] = "{0} dosya ZIP'e kaydedildi.",
        ["CancelledGallery"] = "Kaydetme durduruldu. O ana kadar kaydedilenler galeride duruyor.",
        ["CancelledZip"] = "ZIP oluşturma durduruldu.",
        ["SaveFailed"] = "Kaydedilemedi: {0}",
        ["NeedStorage"] = "Fotoğrafları galeriye kaydetmek için depolama izni gerekiyor.",
        ["Busy"] = "Önce süren işin bitmesini bekleyin.",
        ["HelpTitle"] = "Önce sohbeti WhatsApp'tan dışa aktarın",
        ["HelpIntro"] = "Uygulama, WhatsApp'ın kendi dışa aktarma dosyasını okur. Yeni fotoğraflar için dışa aktarmayı tekrarlayın.",
        ["A1"] = "WhatsApp'ta grubu açın, sağ üstteki üç noktaya dokunun.",
        ["A2"] = "Diğer → Sohbeti dışa aktar → Medya dahil.",
        ["A3"] = "Paylaşım listesinden Ayıkla'yı seçin.",
        ["HelpOther"] = "ZIP dosyası telefonunuzda duruyorsa (örneğin İndirilenler'de ya da Drive'da), “ZIP seç” ile açın. iPhone'dan gelen ZIP de olur.",
        ["Close"] = "Kapat",
        ["VideoTile"] = "Video",
        ["ErrNoChat"] = "Sohbet metni (.txt) bulunamadı. WhatsApp'tan dışa aktarılan ZIP dosyasını seçin.",
        ["ErrNotZip"] = "\"{0}\" geçerli bir ZIP dosyası değil.",
        ["ErrDamaged"] = "ZIP içindeki bir dosya açılamadı (şifreli ya da bozuk olabilir).",
        ["ErrNoDated"] = "Sohbet dosyasında tarihli mesaj bulunamadı. Tarih biçimi tanınmamış olabilir.",
        ["ErrNoShared"] = "Paylaşılan dosya alınamadı. WhatsApp'ta “Medya dahil” seçeneğiyle yeniden deneyin.",
        ["Day0"] = "Paz", ["Day1"] = "Pzt", ["Day2"] = "Sal", ["Day3"] = "Çar", ["Day4"] = "Per", ["Day5"] = "Cum", ["Day6"] = "Cmt",
    };

    static readonly Dictionary<string, string> En = new()
    {
        ["AppName"] = "Ayıkla",
        ["Lead"] = "Pulls the photos sent on the days you choose out of a WhatsApp group chat you exported. The date is the day the message was sent, not the day the photo reached your phone.",
        ["Step1"] = "Choose the chat",
        ["PickZip"] = "Choose ZIP",
        ["ShareHint"] = "Or, when you export the chat in WhatsApp, pick Ayıkla from the share list.",
        ["NoFile"] = "No file chosen yet.",
        ["HowTo"] = "How do I export from WhatsApp?",
        ["Step2"] = "Which days?",
        ["From"] = "From",
        ["To"] = "To",
        ["LastOf"] = "The chat's last…",
        ["R30"] = "30 days",
        ["R3m"] = "3 months",
        ["R1y"] = "year",
        ["RAll"] = "All",
        ["Videos"] = "Include videos",
        ["PrivacyBold"] = "Your files never leave this phone.",
        ["PrivacyRest"] = " The app has no internet permission; everything happens on this phone.",
        ["Version"] = "Version {0}",
        ["OtherLanguage"] = "Türkçe",
        ["OtherLanguageCode"] = "tr",
        ["Results"] = "Results",
        ["SaveGallery"] = "Save to gallery",
        ["SaveZip"] = "Save as ZIP",
        ["ChooseChatFirst"] = "Choose a chat first",
        ["Stop"] = "Stop",
        ["WarnTitle"] = "{0} media files were left out of the export.",
        ["WarnBody"] = " WhatsApp sometimes leaves older media out of large exports. On days marked “missing” below, go to that date in WhatsApp and save those photos by hand.",
        ["EmptyDay"] = "This day's media isn't in the export.",
        ["Missing"] = " · {0} missing",
        ["ReadingChat"] = "Reading the chat…",
        ["Loaded"] = "Read {0} messages and {1} media files.",
        ["ReadFailed"] = "Couldn't read the file: {0}",
        ["ItemsChosen"] = "{0} files chosen",
        ["PickDays"] = "Choose at least one day.",
        ["DatesReversed"] = "The start date is after the end date. Fix the dates.",
        ["NoneFoundPhotos"] = "No photos were sent on these days in this date range.",
        ["NoneFoundFiles"] = "No photos or videos were sent on these days in this date range.",
        ["ExportOne"] = "{0} photos",
        ["ExportOneV"] = "{0} photos and videos",
        ["ExportMany"] = "WhatsApp photos",
        ["ExportManyV"] = "WhatsApp photos and videos",
        ["Saving"] = "Saving…",
        ["SavingN"] = "Saving… {0} of {1}",
        ["SavedGallery"] = "Saved {0} files to the gallery, in the “{1}” album.",
        ["AlreadyThere"] = " ({0} were already there)",
        ["SavedZip"] = "Saved {0} files into the ZIP.",
        ["CancelledGallery"] = "Saving stopped. What was saved so far stays in the gallery.",
        ["CancelledZip"] = "Stopped making the ZIP.",
        ["SaveFailed"] = "Couldn't save: {0}",
        ["NeedStorage"] = "Saving photos to the gallery needs the storage permission.",
        ["Busy"] = "Wait for the current task to finish first.",
        ["HelpTitle"] = "First, export the chat from WhatsApp",
        ["HelpIntro"] = "The app reads WhatsApp's own export file. Export again to pick up newer photos.",
        ["A1"] = "Open the group in WhatsApp and tap the three dots at the top right.",
        ["A2"] = "More → Export chat → Include media.",
        ["A3"] = "Pick Ayıkla from the share list.",
        ["HelpOther"] = "If the ZIP is already on your phone (in Downloads or Drive, say), open it with “Choose ZIP”. A ZIP from an iPhone works too.",
        ["Close"] = "Close",
        ["VideoTile"] = "Video",
        ["ErrNoChat"] = "No chat text (.txt) found. Choose the ZIP exported from WhatsApp.",
        ["ErrNotZip"] = "\"{0}\" isn't a valid ZIP file.",
        ["ErrDamaged"] = "A file inside the ZIP couldn't be opened (it may be encrypted or damaged).",
        ["ErrNoDated"] = "No dated messages were found in the chat file. Its date format may not be recognised.",
        ["ErrNoShared"] = "The shared file couldn't be received. Try again in WhatsApp with “Include media”.",
        ["Day0"] = "Sun", ["Day1"] = "Mon", ["Day2"] = "Tue", ["Day3"] = "Wed", ["Day4"] = "Thu", ["Day5"] = "Fri", ["Day6"] = "Sat",
    };

    public static IEnumerable<string> MissingKeys() =>
        Tr.Keys.Except(En.Keys).Concat(En.Keys.Except(Tr.Keys));
}
