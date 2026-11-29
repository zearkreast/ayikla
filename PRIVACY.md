# Privacy policy

Effective date: 29 November 2026 · Applies to Ayıkla 1.0.0 and later

[Türkçe](PRIVACY.tr.md)

## In short

Ayıkla collects nothing. It has no internet connection of any kind: no telemetry, analytics, crash reporting, update checks, ads or accounts. Everything it reads and writes stays on your PC.

## What the app reads

Only what you give it: the WhatsApp export ZIP, the folder it was unpacked into, or the files you drop on the window. The chat text is read to find which photo was sent when; the photos are read to draw thumbnails and to copy the ones you save. Message text is held in memory while the window is open and is never written anywhere.

The app never changes, moves or deletes anything in your export.

## What the app writes

- **Your saved photos:** only into the folder or ZIP file you choose, and only after you click Save.
- **Settings:** `%APPDATA%\Ayikla\settings.json` holds the days you picked, whether videos are included, the last folder you saved to, the language and the window size. No message text, names or photos go into it.
- **Opened photos:** when you click a thumbnail, that one file is copied to `%TEMP%\Ayikla` so your usual photo viewer can open it. The folder is deleted when the app closes.

## Network connections

None. The app contains no network code. Links in this policy and in the README are opened by your browser, not by the app.

## Other people's data

A group export contains other members' names, phone numbers, messages and photos. The app only reads it on your PC, but the export and anything you save from it are yours to look after: store them safely and think about the group members before sharing them on.

## Third parties

None. Nothing is shared with the developer, WhatsApp, Meta or anyone else.

## Deleting your data

Delete the exe and the `%APPDATA%\Ayikla` folder. Your exports and the photos you saved are never touched.

## Children

The app doesn't collect personal data from anyone, including children.

## Changes

Changes to this policy ship with new releases and appear in this file's history on GitHub. The effective date at the top changes when the text does.

## Contact

Questions or concerns: open an issue at <https://github.com/zearkreast/ayikla/issues>.
