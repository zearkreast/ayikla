<p align="center">
  <img src="src/Ayikla/app.png" width="96" alt="App icon: a calendar page holding a photo">
</p>

<h1 align="center">Ayıkla</h1>

<p align="center">
  Pull the photos sent on the days you choose out of a WhatsApp group chat export.<br>
  <sub><b>English</b> · <a href="README.tr.md">Türkçe</a></sub>
</p>

<p align="center">
  <a href="https://github.com/zearkreast/ayikla/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/zearkreast/ayikla?style=flat-square&color=C8371E"></a>
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=flat-square&logo=windows&logoColor=white">
  <img alt="Android 7+" src="https://img.shields.io/badge/Android-7%2B-3DDC84?style=flat-square&logo=android&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet&logoColor=white">
  <a href="LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/badge/license-GPL--3.0-F9A825?style=flat-square"></a>
</p>

<p align="center">
  <a href="https://github.com/zearkreast/ayikla/releases/latest/download/Ayikla_x64-standalone.exe"><img alt="Download (works on any PC)" src="https://img.shields.io/badge/Download-Any%20PC-C8371E?style=for-the-badge&logo=windows&logoColor=white"></a>
  <a href="https://github.com/zearkreast/ayikla/releases/latest/download/Ayikla_x64.exe"><img alt="Download the small exe (needs .NET 8)" src="https://img.shields.io/badge/Small%20exe-needs%20.NET%208-5D5852?style=for-the-badge&logo=dotnet&logoColor=white"></a>
  <a href="https://github.com/zearkreast/ayikla/releases/latest/download/Ayikla_android.apk"><img alt="Download for Android" src="https://img.shields.io/badge/Android-APK-3DDC84?style=for-the-badge&logo=android&logoColor=white"></a>
</p>

<p align="center">
  <img src="docs/screens/main-en.png" width="860" alt="The main window listing a group's Wednesday photos day by day">
</p>

A walking club, a family or a class shares photos in one WhatsApp group, and you want only the ones from the weekly Wednesday meet-up. Export the group from your phone, drop the ZIP on this app, pick Wednesday, and save. The photos land in one folder per date, sorted by the moment they were sent.

The date comes from the chat itself, so a photo you downloaded on Friday still counts as Wednesday's if it was sent on Wednesday.

## Features

- **Any days, any range:** pick one or more weekdays and a date range, or jump to the chat's last 30 days, 3 months, year or all of it.
- **The real send time:** dates are read from the messages, not from file dates. Android, iPhone, Turkish, English and US date formats (including 12-hour clocks) are recognised; when the day and month can't be told apart, the photos' own file names settle it.
- **Save to a folder:** photos are copied as `Wednesday photos\2026-11-25\18-06_IMG-….jpg`, and each file's date is set to the moment it was sent, so any gallery shows them in order. Saving into the same folder again skips what is already there.
- **Or save as a ZIP:** the same layout in one file, ready to send on.
- **See before you save:** each day opens into thumbnails; click one to open it in your usual viewer.
- **Videos optional:** leave them out, or tick *Include videos*.
- **Missing media flagged:** WhatsApp sometimes leaves older media out of large exports. Days with photos that didn't make it into the export are marked, so you know where to look in the chat.
- **Stickers ignored:** stickers never count as photos.
- **Works with what you have:** the ZIP, the folder it was unpacked into, or the chat `.txt` plus its photos. Drag and drop, the buttons, or *Open with* all work.
- **English and Turkish:** follows the Windows display language; one click in the corner switches.
- **Light, dark and high contrast:** follows your Windows theme.
- **Private by design:** no internet connection at all, no accounts, no telemetry. See the [privacy policy](PRIVACY.md).

Shortcuts: `Ctrl+O` choose a ZIP · `Ctrl+S` save to a folder · `Ctrl+Shift+S` save as ZIP · `F1` export instructions · `Esc` back to the results.

## Getting the export from WhatsApp

<p align="center">
  <img src="docs/screens/help-en.png" width="720" alt="The in-app instructions for exporting a chat on Android and iPhone">
</p>

| Android | iPhone |
|---|---|
| 1. Open the group, tap ⋮ at the top right. | 1. Open the group, tap its name at the top. |
| 2. **More → Export chat → Include media.** | 2. **Export Chat → Attach Media.** |
| 3. Save it to Drive or email it to yourself. | 3. Save it to Files or iCloud Drive. |

Then get the ZIP onto your PC (USB cable, Drive, iCloud or email) and drop it on the window. Very large groups may hit WhatsApp's own export limits; the app tells you which days have media missing.

## Install

Requirements: Windows 10 or 11, 64-bit.

- **`Ayikla_x64-standalone.exe`** works on any PC. It's larger because it carries its own .NET.
- **`Ayikla_x64.exe`** is a few hundred kilobytes but needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0). If it's missing, Windows offers the download when you start the app.

Both are single files with nothing to install. The exe isn't code-signed, so SmartScreen may warn the first time; choose *More info → Run anyway*. Each release lists SHA-256 checksums in `SHA256SUMS.txt`.

Settings (chosen days, the video option, the last save folder, language and window size) are kept in `%APPDATA%\Ayikla\settings.json`. To remove the app, delete the exe and that folder.

## Android

**`Ayikla_android.apk`** is the same app for phones with Android 7 or later. Download it on the phone and open it; Android asks once to allow installs from your browser or file manager. To update, install the newer APK over the old one.

On the phone there's no need for a computer: in WhatsApp choose **Export chat → Include media** and pick **Ayıkla** from the share list. A ZIP that's already on the phone opens with *Choose ZIP*.

- **Save to gallery** puts the photos in one album, `Pictures/Ayıkla/Wednesday photos`, named `2026-11-25_18-06_IMG-….jpg` and dated to the moment each was sent. Saving the same days again skips what's already there.
- **Save as ZIP** writes the same date folders as on Windows to a place you pick.
- Tap a thumbnail to see the photo full screen. Videos are listed but not previewed.
- The app has **no internet permission**, so Android itself stops it from connecting; you can check this under the app's info in Settings. Settings live in the app's own storage and go away when you uninstall it.

## Building

You need the .NET 8 SDK.

```powershell
dotnet run --project tests/Ayikla.Tests
dotnet publish src/Ayikla -c Release -o dist
```

The first line runs the tests; the second writes the small exe to `dist\`. For the standalone build add `--self-contained true -p:EnableCompressionInSingleFile=true`.

The Android app needs the .NET 10 SDK, the Android workload (`dotnet workload install android`) and a JDK 17 or later:

```powershell
dotnet publish src/Ayikla.Android -c Release -o dist-android
```

That writes a debug-signed `*-Signed.apk`, fine for trying on your own phone.

Layout:

- `src/Ayikla.Core`: chat parsing, reading ZIPs and folders, saving. No UI.
- `src/Ayikla`: the WPF app. All interface text lives in `L.cs`, in both languages.
- `src/Ayikla.Android`: the Android app, on the same Core. Its interface text is in `S.cs`, in both languages.
- `tests/Ayikla.Tests`: a console test runner. `--fixture <zip>` writes a made-up group export with generated photos for trying the app; `--icon <ico>` draws the icon.

`Ayikla.exe --shot out.png [--light|--dark] [--lang en|tr] [export.zip]` draws the window to a PNG off screen and exits; the screenshots above were made this way from the fixture.

### Releases

Raise `<Version>` in `src/Ayikla/Ayikla.csproj`, add `docs/releases/<version>.md` (Turkish list, then `## English` and the English list), push to `main`, then push the tag `v<version>`. The Release workflow runs the tests, builds both exes and the APK (with the same version) and publishes the release with checksums. Running the workflow by hand builds without publishing.

For test builds, run **Build Windows** or **Build Android** from the Actions tab on any branch; the files come back as workflow artifacts.

The APK is signed with a release key kept in the repository secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` and `ANDROID_KEY_PASSWORD`. Every release must use the same key, or phones refuse the update; keep a backup of the keystore. Without the secrets, Build Android signs with a throwaway debug key and Release refuses to publish.

## Privacy

The app has no network code: no update checks, telemetry or accounts. It reads only the export you choose and writes only where you tell it to. Remember that a group export holds other people's messages and photos; treat it with care. Details: [PRIVACY.md](PRIVACY.md). Security reports: [SECURITY.md](SECURITY.md).

## License

[GPL-3.0](LICENSE). Not affiliated with WhatsApp or Meta.
