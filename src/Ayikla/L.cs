using System.Globalization;
using System.Windows.Markup;
using Ayikla.Core;

namespace Ayikla;

// Every piece of interface text, in Turkish and English. Each key must exist in both tables.
public static class L
{
    public static bool English { get; private set; }

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("tr-TR");

    public static void Init(string setting)
    {
        English = setting switch
        {
            "tr" => false,
            "en" => true,
            _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr",
        };
        Culture = English
            ? CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "en" ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo("en-US")
            : CultureInfo.GetCultureInfo("tr-TR");
    }

    public static string T(string key) => (English ? En : Tr).TryGetValue(key, out var s) ? s : key;

    public static string F(string key, params object[] args) => string.Format(Culture, T(key), args);

    public static string N(int n) => n.ToString("N0", Culture);

    public static string DayName(DayOfWeek d) => Culture.DateTimeFormat.GetDayName(d);

    public static string ShortDayName(DayOfWeek d) => T("Day" + (int)d);

    public static string DateTitle(DateOnly date) =>
        date.ToString(English ? "dddd, d MMMM yyyy" : "d MMMM yyyy, dddd", Culture);

    // "62 fotoğraf" / "62 photos", "1 photo"
    public static string Count(int n, bool files) =>
        English
            ? $"{N(n)} {(files ? (n == 1 ? "file" : "files") : (n == 1 ? "photo" : "photos"))}"
            : $"{N(n)} {(files ? "dosya" : "fotoğraf")}";

    // "17 çarşamba" / "on 17 Wednesdays", "on 17 days"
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
        ["DropHere"] = "ZIP dosyasını buraya bırakın",
        ["DropAnother"] = "Başka bir sohbet için buraya bırakın",
        ["Reading"] = "Okunuyor…",
        ["PickZip"] = "ZIP seç",
        ["PickFolder"] = "Klasör seç",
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
        ["RangeTip"] = "Sohbetin son mesajından geriye doğru sayar",
        ["Videos"] = "Videoları da dahil et",
        ["PrivacyBold"] = "Dosyalarınız bu bilgisayardan çıkmaz.",
        ["PrivacyRest"] = " Uygulama internete hiç bağlanmaz; her şey bu bilgisayarda yapılır.",
        ["Version"] = "Sürüm {0}",
        ["OtherLanguage"] = "English",
        ["OtherLanguageCode"] = "en",
        ["Results"] = "Sonuç",
        ["SaveZip"] = "ZIP olarak kaydet",
        ["SaveFolder"] = "Klasöre kaydet",
        ["ChooseChatFirst"] = "Önce sohbeti seçin",
        ["Stop"] = "Durdur",
        ["OpenFolder"] = "Klasörü aç",
        ["ShowFile"] = "Dosyayı göster",
        ["WarnTitle"] = "{0} medya dışa aktarmaya dahil edilmemiş.",
        ["WarnBody"] = " WhatsApp büyük sohbetlerde eski medyayı dışa aktarmaya koymayabiliyor. Aşağıda “eksik” yazan günlerde, WhatsApp'ta o tarihe gidip bu fotoğrafları elle kaydedin.",
        ["EmptyDay"] = "Bu günün medyası dışa aktarmada yok.",
        ["Missing"] = " · {0} eksik",
        ["ReadingChat"] = "Sohbet okunuyor…",
        ["Loaded"] = "{0} mesaj ve {1} medya dosyası okundu.",
        ["ReadFailed"] = "Dosya okunamadı: {0}",
        ["ItemsChosen"] = "{0} öğe seçildi",
        ["PickDays"] = "En az bir gün seçin.",
        ["DatesReversed"] = "Başlangıç tarihi bitişten sonra. Tarihleri düzeltin.",
        ["NoneFoundPhotos"] = "Bu günlerde ve bu tarih aralığında gönderilmiş fotoğraf yok.",
        ["NoneFoundFiles"] = "Bu günlerde ve bu tarih aralığında gönderilmiş fotoğraf ya da video yok.",
        ["ThumbTip"] = "{0}\nAçmak için tıklayın",
        ["OpenFailed"] = "Dosya açılamadı: {0}",
        ["PickExportTitle"] = "WhatsApp dışa aktarımını seçin",
        ["ExportFilter"] = "WhatsApp dışa aktarımı (*.zip;*.txt)|*.zip;*.txt|Tüm dosyalar|*.*",
        ["PickFolderTitle"] = "Dışa aktarımın açıldığı klasörü seçin",
        ["SaveWhereTitle"] = "Fotoğrafların kaydedileceği yeri seçin",
        ["SaveZipTitle"] = "ZIP dosyasını kaydedin",
        ["ZipFilter"] = "ZIP dosyası (*.zip)|*.zip",
        ["ExportOne"] = "{0} fotoğrafları",
        ["ExportOneV"] = "{0} fotoğraf ve videoları",
        ["ExportMany"] = "WhatsApp fotoğrafları",
        ["ExportManyV"] = "WhatsApp fotoğraf ve videoları",
        ["Saving"] = "Kaydediliyor…",
        ["SavingN"] = "Kaydediliyor… {0} / {1}",
        ["SavedFolder"] = "{0} dosya kaydedildi: {1}",
        ["AlreadyThere"] = " ({0} tanesi zaten oradaydı)",
        ["SavedZip"] = "{0} dosya ZIP'e kaydedildi: {1}",
        ["CancelledFolder"] = "Kaydetme durduruldu. O ana kadar kaydedilenler klasörde duruyor.",
        ["CancelledZip"] = "ZIP oluşturma durduruldu.",
        ["SaveFailed"] = "Kaydedilemedi: {0}",
        ["UnexpectedTitle"] = "Beklenmeyen hata",
        ["HelpTitle"] = "Önce sohbeti telefondan dışa aktarın",
        ["HelpIntro"] = "Uygulama, WhatsApp'ın kendi dışa aktarma dosyasını okur. Yeni fotoğraflar için dışa aktarmayı tekrarlayın.",
        ["Android"] = "Android",
        ["A1"] = "Grubu açın, sağ üstteki üç noktaya dokunun.",
        ["A2"] = "Diğer → Sohbeti dışa aktar → Medya dahil.",
        ["A3"] = "Drive'a kaydedin ya da kendinize e-postayla gönderin.",
        ["iPhone"] = "iPhone",
        ["I1"] = "Grubu açın, en üstteki grup adına dokunun.",
        ["I2"] = "Sohbeti Dışa Aktar → Medya Ekle.",
        ["I3"] = "Dosyalar'a ya da iCloud Drive'a kaydedin.",
        ["HelpThen"] = "Sonra ZIP dosyasını bu bilgisayara alın ve soldaki kutuya bırakın. ZIP'i açtıysanız klasörü seçmeniz de yeterli.",
        ["HelpBack"] = "Sonuçlara dön",
        ["ErrNoChat"] = "Sohbet metni (.txt) bulunamadı. WhatsApp'tan dışa aktarılan ZIP dosyasını ya da onun açıldığı klasörü seçin.",
        ["ErrNotZip"] = "\"{0}\" geçerli bir ZIP dosyası değil.",
        ["ErrDamaged"] = "ZIP içindeki bir dosya açılamadı (şifreli ya da bozuk olabilir).",
        ["ErrNoDated"] = "Sohbet dosyasında tarihli mesaj bulunamadı. Tarih biçimi tanınmamış olabilir.",
        ["Day0"] = "Paz", ["Day1"] = "Pzt", ["Day2"] = "Sal", ["Day3"] = "Çar", ["Day4"] = "Per", ["Day5"] = "Cum", ["Day6"] = "Cmt",
    };

    static readonly Dictionary<string, string> En = new()
    {
        ["AppName"] = "Ayıkla",
        ["Lead"] = "Pulls the photos sent on the days you choose out of a WhatsApp group chat you exported. The date is the day the message was sent, not the day the photo reached your phone.",
        ["Step1"] = "Choose the chat",
        ["DropHere"] = "Drop the ZIP file here",
        ["DropAnother"] = "Drop another chat here",
        ["Reading"] = "Reading…",
        ["PickZip"] = "Choose ZIP",
        ["PickFolder"] = "Choose folder",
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
        ["RangeTip"] = "Counts back from the chat's last message",
        ["Videos"] = "Include videos",
        ["PrivacyBold"] = "Your files never leave this PC.",
        ["PrivacyRest"] = " The app never connects to the internet; everything happens on this computer.",
        ["Version"] = "Version {0}",
        ["OtherLanguage"] = "Türkçe",
        ["OtherLanguageCode"] = "tr",
        ["Results"] = "Results",
        ["SaveZip"] = "Save as ZIP",
        ["SaveFolder"] = "Save to folder",
        ["ChooseChatFirst"] = "Choose a chat first",
        ["Stop"] = "Stop",
        ["OpenFolder"] = "Open folder",
        ["ShowFile"] = "Show file",
        ["WarnTitle"] = "{0} media files were left out of the export.",
        ["WarnBody"] = " WhatsApp sometimes leaves older media out of large exports. On days marked “missing” below, go to that date in WhatsApp and save those photos by hand.",
        ["EmptyDay"] = "This day's media isn't in the export.",
        ["Missing"] = " · {0} missing",
        ["ReadingChat"] = "Reading the chat…",
        ["Loaded"] = "Read {0} messages and {1} media files.",
        ["ReadFailed"] = "Couldn't read the file: {0}",
        ["ItemsChosen"] = "{0} items chosen",
        ["PickDays"] = "Choose at least one day.",
        ["DatesReversed"] = "The start date is after the end date. Fix the dates.",
        ["NoneFoundPhotos"] = "No photos were sent on these days in this date range.",
        ["NoneFoundFiles"] = "No photos or videos were sent on these days in this date range.",
        ["ThumbTip"] = "{0}\nClick to open",
        ["OpenFailed"] = "Couldn't open the file: {0}",
        ["PickExportTitle"] = "Choose the WhatsApp export",
        ["ExportFilter"] = "WhatsApp export (*.zip;*.txt)|*.zip;*.txt|All files|*.*",
        ["PickFolderTitle"] = "Choose the folder the export was unpacked into",
        ["SaveWhereTitle"] = "Choose where to save the photos",
        ["SaveZipTitle"] = "Save the ZIP file",
        ["ZipFilter"] = "ZIP file (*.zip)|*.zip",
        ["ExportOne"] = "{0} photos",
        ["ExportOneV"] = "{0} photos and videos",
        ["ExportMany"] = "WhatsApp photos",
        ["ExportManyV"] = "WhatsApp photos and videos",
        ["Saving"] = "Saving…",
        ["SavingN"] = "Saving… {0} of {1}",
        ["SavedFolder"] = "Saved {0} files to {1}",
        ["AlreadyThere"] = " ({0} were already there)",
        ["SavedZip"] = "Saved {0} files into {1}",
        ["CancelledFolder"] = "Saving stopped. What was saved so far stays in the folder.",
        ["CancelledZip"] = "Stopped making the ZIP.",
        ["SaveFailed"] = "Couldn't save: {0}",
        ["UnexpectedTitle"] = "Unexpected error",
        ["HelpTitle"] = "First, export the chat from your phone",
        ["HelpIntro"] = "The app reads WhatsApp's own export file. Export again to pick up newer photos.",
        ["Android"] = "Android",
        ["A1"] = "Open the group and tap the three dots at the top right.",
        ["A2"] = "More → Export chat → Include media.",
        ["A3"] = "Save it to Drive or email it to yourself.",
        ["iPhone"] = "iPhone",
        ["I1"] = "Open the group and tap its name at the top.",
        ["I2"] = "Export Chat → Attach Media.",
        ["I3"] = "Save it to Files or iCloud Drive.",
        ["HelpThen"] = "Then get the ZIP onto this PC and drop it in the box on the left. If you unpacked it, choosing the folder works too.",
        ["HelpBack"] = "Back to results",
        ["ErrNoChat"] = "No chat text (.txt) found. Choose the ZIP exported from WhatsApp, or the folder it was unpacked into.",
        ["ErrNotZip"] = "\"{0}\" isn't a valid ZIP file.",
        ["ErrDamaged"] = "A file inside the ZIP couldn't be opened (it may be encrypted or damaged).",
        ["ErrNoDated"] = "No dated messages were found in the chat file. Its date format may not be recognised.",
        ["Day0"] = "Sun", ["Day1"] = "Mon", ["Day2"] = "Tue", ["Day3"] = "Wed", ["Day4"] = "Thu", ["Day5"] = "Fri", ["Day6"] = "Sat",
    };

    public static IEnumerable<string> MissingKeys() =>
        Tr.Keys.Except(En.Keys).Concat(En.Keys.Except(Tr.Keys));
}

// {local:Loc Key} in XAML
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Key);
}
