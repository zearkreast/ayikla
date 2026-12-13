# Güvenlik politikası

[English](SECURITY.md)

## Desteklenen sürümler

Düzeltmeler yalnızca son sürüme gelir. Eski sürümler yamalanmaz; en yeni exe'yi ya da APK'yı indirerek güncelleyin.

## Güvenlik açığı bildirmek

Güvenlik sorunlarını lütfen GitHub üzerinden gizli olarak bildirin: deponun **Security** sekmesini açın ve **Report a vulnerability** seçin. Ayrıntıları herkese açık bir konuya yazmayın. Gizli bildirim kullanılamıyorsa, ayrıntı vermeden yalnızca iletişim isteyen bir konu açın.

İşe yarar bir bildirim hangi sürümü kullandığınızı, ne yaptığınızı ve ne olduğunu anlatır; mümkünse sorunu gösteren küçük, uydurma bir dışa aktarım ekleyin. Asla gerçek bir sohbet dışa aktarımı eklemeyin: başkalarının mesajlarını ve fotoğraflarını içerir.

İlk yanıt bir hafta içinde gelir. İsminizin geçmesini istemediğinizi söylemezseniz düzeltilen sorunlar sürüm notlarında size atfedilir.

## Uygulamanın güvenlik önlemleri

Uygulama başkasının telefonundan gelen dosyaları açar, bu yüzden her dışa aktarıma güvenilmez gözüyle bakar:

- **Ağ kodu yok.** Araya girilecek bir bağlantı, ele geçirilecek bir güncelleme kanalı ya da sızacak bir veri yoktur.
- **Yollar asla dışa aktarımdan alınmaz.** Kaydedilen dosyaların adlarını uygulama, mesaj tarihinden ve yalnızca harf, rakam, `_`, `-` ve `.` içerebilen bir medya dosyası adından kendisi kurar. ZIP içindeki klasör adları yok sayılır; `..\..\Windows\dosya` gibi bir girdi seçtiğiniz klasörün dışına yazamaz.
- **Yalnızca medya türleri açılır.** Bir küçük resme tıklamak, bir fotoğrafın ya da videonun (`jpg`, `png`, `webp`, `heic`, `gif`, `mp4`, `mov` ve benzerleri) kopyasını varsayılan görüntüleyicinizle açar. Bir dışa aktarımdaki hiçbir şey çalıştırılmaz.
- **Sınırlı bellek kullanımı.** Küçük resimler küçük boyutta ve aynı anda üçer üçer çözülür; 64 MB'tan büyük dosyalara küçük resim çizilmez.
- **Yarım dosya bırakmayan kayıt.** Dosyalar ve ZIP'ler geçici bir `.part` adıyla yazılır ve tamamlanınca yeniden adlandırılır; durdurulan ya da başarısız olan bir kayıt gerçek adla yarım dosya bırakmaz.
- **Dışa aktarımınıza yalnızca okuma.** Uygulama okuduğu dosyaları asla değiştirmez, taşımaz ya da silmez.

Resimler, Windows'un kendisinin de kullandığı Windows Imaging Component kodlayıcılarıyla çözülür; Windows'u güncel tutun.

Android'de aynı kurallar şu farklarla geçerlidir:

- **İnternet izni yok.** APK bu izni istemez, dolayısıyla her bağlantıyı Android engeller; izin bir gün eklenirse sürüm iş akışı başarısız olur.
- **Galeri adları aynı yolla kurulur.** Fotoğraflar `<tarih>_<saat>_<medya adı>` adıyla, adı uygulamanın kendi metni olan bir albüme kaydedilir; örneğin `Pictures/Ayıkla/Çarşamba fotoğrafları`.
- **Yarım dosya kalmaz.** Galeriye yazılan dosya tamamlanana kadar gizli kalır, kayıt durur ya da başarısız olursa silinir; durdurulan ya da başarısız olan bir ZIP silinir.
- **Başka uygulamaya hiçbir şey verilmez.** Bir küçük resme dokunmak fotoğrafı uygulamanın içinde gösterir. Resimler Android'in kendi kodlayıcılarıyla çözülür; Android'i güncel tutun.

## İndirilen dosyayı doğrulamak

Her sürümde `SHA256SUMS.txt` bulunur. İndirdiğiniz dosyayı şöyle denetleyin:

```powershell
Get-FileHash .\Ayikla_x64-standalone.exe -Algorithm SHA256
```

Exe kod imzalı değildir; SmartScreen ilk açılışta uyarabilir. Her APK aynı sürüm anahtarıyla imzalanır; Android başka bir anahtarla imzalanmış güncellemeyi yüklemez, `apksigner verify --print-certs Ayikla_android.apk` sertifikayı gösterir. Yalnızca bu deponun Releases sayfasından indirin.
