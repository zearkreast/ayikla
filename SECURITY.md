# Security policy

[Türkçe](SECURITY.tr.md)

## Supported versions

Only the latest release gets fixes. Older versions are not patched; update by downloading the newest exe.

## Reporting a vulnerability

Please report security problems privately through GitHub: open the repository's **Security** tab and choose **Report a vulnerability**. Don't put details in a public issue. If private reporting isn't available, open an issue that only asks for a contact, without the details.

A useful report says which version you used, what you did, and what happened, ideally with a small made-up export that shows it. Never attach a real chat export: it holds other people's messages and photos.

You can expect a first answer within a week. Fixed issues are credited in the release notes unless you'd rather not be named.

## What the app does to stay safe

The app opens files that come from someone else's phone, so it treats every export as untrusted:

- **No network code.** There is nothing to intercept, no update channel to hijack, and no data to leak.
- **Paths are never taken from the export.** Saved files get names the app builds itself from the message date and a media file name that may contain only letters, digits, `_`, `-` and `.`. Folder names inside a ZIP are ignored, so an entry like `..\..\Windows\file` can't write outside the folder you chose.
- **Only media file types are opened.** Clicking a thumbnail opens a copy of a photo or video (`jpg`, `png`, `webp`, `heic`, `gif`, `mp4`, `mov` and similar) with your default viewer. Nothing in an export is ever run.
- **Limited memory use.** Thumbnails are decoded at a small size, three at a time, and files over 64 MB get no thumbnail.
- **Atomic saves.** Files and ZIPs are written under a temporary `.part` name and renamed when complete, so a stopped or failed save never leaves a half-written file under the real name.
- **Read-only on your export.** The app never modifies, moves or deletes the files it reads.

Images are decoded by the Windows Imaging Component, the same codecs Windows itself uses; keep Windows updated.

## Verifying a download

Each release includes `SHA256SUMS.txt`. Check a download with:

```powershell
Get-FileHash .\Ayikla_x64-standalone.exe -Algorithm SHA256
```

The exe isn't code-signed, so SmartScreen may warn the first time you run it. Only download it from this repository's Releases page.
