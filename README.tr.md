<p align="center">
  <img src="src/Ayikla/app.png" width="96" alt="Uygulama simgesi: içinde fotoğraf olan bir takvim yaprağı">
</p>

<h1 align="center">Ayıkla</h1>

<p align="center">
  WhatsApp grup dışa aktarımından, seçtiğiniz günlerde gönderilmiş fotoğrafları ayıklar.<br>
  <sub><a href="README.md">English</a> · <b>Türkçe</b></sub>
</p>

<p align="center">
  <a href="https://github.com/zearkreast/ayikla/releases/latest"><img alt="Son sürüm" src="https://img.shields.io/github/v/release/zearkreast/ayikla?style=flat-square&color=C8371E"></a>
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=flat-square&logo=windows&logoColor=white">
  <img alt="Android 7+" src="https://img.shields.io/badge/Android-7%2B-3DDC84?style=flat-square&logo=android&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet&logoColor=white">
  <a href="LICENSE"><img alt="Lisans: GPL-3.0" src="https://img.shields.io/badge/lisans-GPL--3.0-F9A825?style=flat-square"></a>
</p>

<p align="center">
  <a href="https://github.com/zearkreast/ayikla/releases/latest/download/Ayikla_x64-standalone.exe"><img alt="İndir (her bilgisayarda çalışır)" src="https://img.shields.io/badge/%C4%B0ndir-Her%20bilgisayar-C8371E?style=for-the-badge&logo=windows&logoColor=white"></a>
  <a href="https://github.com/zearkreast/ayikla/releases/latest/download/Ayikla_x64.exe"><img alt="Küçük exe'yi indir (.NET 8 gerekir)" src="https://img.shields.io/badge/K%C3%BC%C3%A7%C3%BCk%20exe-.NET%208%20gerekir-5D5852?style=for-the-badge&logo=dotnet&logoColor=white"></a>
  <a href="https://github.com/zearkreast/ayikla/releases/latest/download/Ayikla_android.apk"><img alt="Android için indir" src="https://img.shields.io/badge/Android-APK-3DDC84?style=for-the-badge&logo=android&logoColor=white"></a>
</p>

<p align="center">
  <img src="docs/screens/main-tr.png" width="860" alt="Bir grubun çarşamba fotoğraflarını gün gün listeleyen ana pencere">
</p>

Bir yürüyüş grubu, bir aile ya da bir sınıf fotoğraflarını tek bir WhatsApp grubunda paylaşıyor ve siz yalnızca her hafta çarşamba yapılan buluşmanın fotoğraflarını istiyorsunuz. Grubu telefondan dışa aktarın, ZIP'i bu uygulamaya bırakın, çarşambayı seçin ve kaydedin. Fotoğraflar her tarih için ayrı bir klasöre, gönderildikleri ana göre sıralı olarak iner.

Tarih sohbetin kendisinden okunur. Cuma günü indirdiğiniz bir fotoğraf, çarşamba gönderildiyse çarşambanın fotoğrafı sayılır.

## Özellikler

- **İstediğiniz günler ve aralık:** Bir ya da birkaç gün ve bir tarih aralığı seçin, ya da tek tıkla sohbetin son 30 gününe, 3 ayına, 1 yılına veya tümüne geçin.
- **Gerçek gönderilme zamanı:** Tarihler dosya tarihlerinden değil mesajlardan okunur. Android, iPhone, Türkçe, İngilizce ve ABD tarih biçimleri (12 saatlik saatler dahil) tanınır. Gün ile ay ayırt edilemediğinde fotoğrafların kendi dosya adları karar verir.
- **Klasöre kaydetme:** Fotoğraflar `Çarşamba fotoğrafları\2026-11-25\18-06_IMG-….jpg` düzeninde kopyalanır ve her dosyanın tarihi gönderildiği an olur; hangi galeriyle açarsanız açın sırası doğru çıkar. Aynı klasöre yeniden kaydettiğinizde zaten orada olanlar atlanır.
- **Ya da ZIP olarak:** Aynı düzen tek bir dosyada, başkasına göndermeye hazır.
- **Kaydetmeden önce görün:** Her gün küçük resimlere açılır; birine tıklayınca her zamanki görüntüleyicinizde açılır.
- **Videolar isteğe bağlı:** Dışarıda bırakın ya da *Videoları da dahil et* kutusunu işaretleyin.
- **Eksik medya gösterilir:** WhatsApp büyük dışa aktarımlarda eski medyayı bazen koymuyor. Fotoğrafları dışa aktarmaya girmemiş günler işaretlenir; sohbette nereye bakacağınızı bilirsiniz.
- **Çıkartmalar sayılmaz:** Sticker'lar fotoğraf sayılmaz.
- **Elinizde ne varsa:** ZIP'in kendisi, açıldığı klasör ya da sohbet `.txt` dosyası ile fotoğrafları. Sürükle bırak, düğmeler ve *Birlikte aç* hepsi çalışır.
- **Türkçe ve İngilizce:** Windows'un görüntüleme dilini izler; köşedeki tek tıkla dil değişir.
- **Açık, koyu ve yüksek karşıtlık:** Windows temanızı izler.
- **Gizlilik temelden:** Hiçbir internet bağlantısı, hesap ya da kullanım verisi yok. Ayrıntılar [gizlilik politikasında](PRIVACY.tr.md).

Kısayollar: `Ctrl+O` ZIP seç · `Ctrl+S` klasöre kaydet · `Ctrl+Shift+S` ZIP olarak kaydet · `F1` dışa aktarma talimatı · `Esc` sonuçlara dön.

## WhatsApp'tan dışa aktarma

<p align="center">
  <img src="docs/screens/help-tr.png" width="720" alt="Android ve iPhone için uygulama içindeki dışa aktarma talimatı">
</p>

| Android | iPhone |
|---|---|
| 1. Grubu açın, sağ üstteki ⋮ simgesine dokunun. | 1. Grubu açın, en üstteki grup adına dokunun. |
| 2. **Diğer → Sohbeti dışa aktar → Medya dahil.** | 2. **Sohbeti Dışa Aktar → Medya Ekle.** |
| 3. Drive'a kaydedin ya da kendinize e-postayla gönderin. | 3. Dosyalar'a ya da iCloud Drive'a kaydedin. |

Sonra ZIP'i bilgisayara alın (USB kablo, Drive, iCloud ya da e-posta) ve pencereye bırakın. Çok büyük gruplar WhatsApp'ın kendi dışa aktarma sınırlarına takılabilir; uygulama hangi günlerin medyasının eksik olduğunu söyler.

## Kurulum

Gereksinim: 64 bit Windows 10 ya da 11.

- **`Ayikla_x64-standalone.exe`** her bilgisayarda çalışır. Kendi .NET'ini taşıdığı için daha büyüktür.
- **`Ayikla_x64.exe`** birkaç yüz kilobayttır ama [.NET 8 Masaüstü Çalışma Zamanı](https://dotnet.microsoft.com/download/dotnet/8.0) gerekir. Yoksa uygulamayı açtığınızda Windows indirmeyi önerir.

İkisi de tek dosyadır, kurulum gerektirmez. Exe kod imzalı olmadığı için SmartScreen ilk açılışta uyarabilir; *Ek bilgi → Yine de çalıştır* seçin. Her sürümde SHA-256 özetleri `SHA256SUMS.txt` dosyasındadır.

Ayarlar (seçili günler, video seçeneği, son kaydetme klasörü, dil ve pencere boyutu) `%APPDATA%\Ayikla\settings.json` dosyasında tutulur. Uygulamayı kaldırmak için exe'yi ve bu klasörü silin.

## Android

**`Ayikla_android.apk`**, Android 7 ve üstü telefonlar için aynı uygulamadır. Telefondan indirip açın; Android bir kereliğine tarayıcınızdan ya da dosya yöneticinizden yüklemeye izin vermenizi ister. Güncellemek için yeni APK'yı eskisinin üstüne yükleyin.

Telefonda bilgisayara gerek yoktur: WhatsApp'ta **Sohbeti dışa aktar → Medya dahil** seçin ve paylaşım listesinden **Ayıkla**'yı seçin. Telefonda zaten duran bir ZIP *ZIP seç* ile açılır.

- **Galeriye kaydet**, fotoğrafları tek bir albüme, `Pictures/Ayıkla/Çarşamba fotoğrafları` içine `2026-11-25_18-06_IMG-….jpg` adlarıyla koyar; her birinin tarihi gönderildiği an olur. Aynı günleri yeniden kaydettiğinizde zaten orada olanlar atlanır.
- **ZIP olarak kaydet**, Windows'takiyle aynı tarih klasörlerini seçtiğiniz yere yazar.
- Bir küçük resme dokununca fotoğraf tam ekran açılır. Videolar listelenir ama önizlenmez.
- Uygulamanın **internet izni yoktur**; bağlanmasını Android'in kendisi engeller. Bunu Ayarlar'da uygulama bilgisinden görebilirsiniz. Ayarlar uygulamanın kendi depolamasında durur ve uygulamayı kaldırınca silinir.

## Derleme

.NET 8 SDK gerekir.

```powershell
dotnet run --project tests/Ayikla.Tests
dotnet publish src/Ayikla -c Release -o dist
```

İlk satır testleri çalıştırır, ikincisi küçük exe'yi `dist\` klasörüne yazar. Bağımsız sürüm için `--self-contained true -p:EnableCompressionInSingleFile=true` ekleyin.

Android uygulaması için .NET 10 SDK, Android iş yükü (`dotnet workload install android`) ve JDK 17 ya da üstü gerekir:

```powershell
dotnet publish src/Ayikla.Android -c Release -o dist-android
```

Bu, kendi telefonunuzda denemeye yetecek, hata ayıklama anahtarıyla imzalı bir `*-Signed.apk` yazar.

Düzen:

- `src/Ayikla.Core`: Sohbet ayrıştırma, ZIP ve klasör okuma, kaydetme. Arayüz yok.
- `src/Ayikla`: WPF uygulaması. Tüm arayüz metni iki dilde `L.cs` dosyasında.
- `src/Ayikla.Android`: Aynı Core üzerindeki Android uygulaması. Arayüz metni iki dilde `S.cs` dosyasında.
- `tests/Ayikla.Tests`: Konsol test çalıştırıcısı. `--fixture <zip>` uygulamayı denemek için üretilmiş fotoğraflarla uydurma bir grup dışa aktarımı yazar; `--icon <ico>` simgeyi çizer.

`Ayikla.exe --shot cikti.png [--light|--dark] [--lang en|tr] [disa-aktarim.zip]` pencereyi ekrana getirmeden PNG olarak çizer ve kapanır; yukarıdaki görüntüler uydurma dışa aktarımdan bu yolla alındı.

### Sürüm çıkarma

`src/Ayikla/Ayikla.csproj` içindeki `<Version>` değerini yükseltin, `docs/releases/<sürüm>.md` dosyasını ekleyin (Türkçe liste, sonra `## English` ve İngilizce liste), `main`'e gönderin, ardından `v<sürüm>` etiketini gönderin. Release iş akışı testleri çalıştırır, iki exe'yi ve (aynı sürüm numarasıyla) APK'yı derler ve sürümü özetleriyle yayımlar. İş akışını elle çalıştırmak yayımlamadan derler.

Deneme derlemeleri için Actions sekmesinden herhangi bir dalda **Build Windows** ya da **Build Android** iş akışını çalıştırın; dosyalar iş akışı çıktısı (artifact) olarak gelir.

APK, depo sırlarında (`ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`) tutulan bir sürüm anahtarıyla imzalanır. Her sürüm aynı anahtarı kullanmalıdır, yoksa telefonlar güncellemeyi reddeder; anahtar dosyasının yedeğini saklayın. Sırlar yoksa Build Android geçici bir hata ayıklama anahtarıyla imzalar, Release ise yayımlamayı reddeder.

## Gizlilik

Uygulamada ağ kodu yoktur: güncelleme denetimi, kullanım verisi ya da hesap yok. Yalnızca seçtiğiniz dışa aktarımı okur ve yalnızca söylediğiniz yere yazar. Bir grup dışa aktarımının başkalarının mesajlarını ve fotoğraflarını içerdiğini unutmayın; özenle saklayın. Ayrıntılar: [PRIVACY.tr.md](PRIVACY.tr.md). Güvenlik bildirimleri: [SECURITY.tr.md](SECURITY.tr.md).

## Lisans

[GPL-3.0](LICENSE). WhatsApp ya da Meta ile bir bağı yoktur.
