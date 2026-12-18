# Shop Assistant Sticker Utility

A standalone Windows program that prints oil change reminders, parts stickers (Return, Core, Warranty, with store labels), fold-over key tags and review stickers with a QR code to your Google review page on a label printer such as a DYMO. It works offline and needs no installer.

ShopAssistant can open it ready to print through `tpfsticker://` links (`oil`, `keytag`, `review`, `shop`); a second link reuses the open window. `tpfsticker://review?print=1` and `tpfsticker://keytag?ro=…&print=1` (1.3.0) print one review sticker or key tag without showing the window. `tpfsticker://setup?from=…&shop=…&key=…` (1.4.0) downloads the shop's shared sticker setup from ShopAssistant (its own sites only) and imports it after asking.

## Download

Get `ShopAssistantStickerSetup.exe` from the [latest release](https://github.com/TPFDave/UniOilChangeSticker/releases/latest) and double-click it. It installs the program for the current Windows user (no administrator password), registers the `tpfsticker://` link ShopAssistant uses, adds **Sticker Utility** to the Start menu and an uninstaller under Settings → Apps. See `GettingStarted.txt` for setup and printing steps.

`ShopAssistantStickerUtility.exe` on its own (in the release and at the top of this repo) still runs without installing; ShopAssistant's buttons only open it after the installer, or the older `SetUpStickerPrinter.cmd`, has run.

Settings → **Same stickers on every PC** (1.4.0) exports the saved settings as a `.tpfsticker` setup file (the same XML as `settings.xml`) and imports one. The installer registers the extension, so double-clicking a setup file imports it too. Importing keeps this PC's printer wherever the file's printer isn't installed, and saves the old settings as `settings-before-import.xml`.

Settings are saved separately for each Windows user in `%LOCALAPPDATA%\ShopAssistantStickerUtility\settings.xml`.

## Source code

The program's C# source is in `source/` (Windows Forms, .NET Framework 4.8, which every Windows 10 and 11 PC already has). It was recovered from the released program in December 2026 and now carries ShopAssistant's look: the dark green header with the Shop Assistant mark, green buttons and white cards.

To build it, install the .NET SDK and run this in `source/`:

```
dotnet build -c Release
```

The program appears in `source/bin/Release/net48/`.

GitHub Actions (`.github/workflows/build.yml`) builds the program and the installer (`installer/ShopAssistantStickerSetup.iss`, Inno Setup) on every push. On `main` it publishes them as release `v<version>`, using the version in `source/Properties/AssemblyInfo.cs`. To release a new version, bump the three version lines there and `app.manifest`, and copy the built program to the top of the repo for older ShopAssistant versions that download it from `main`.

The program carries publisher and version details (TPF Auto Services) and is built from this source in the open, which makes antivirus less likely to flag it. It isn't code-signed yet; until it is, a new version can still be flagged, and a flagged file can be reported to Microsoft as a false alarm at https://www.microsoft.com/wdsi/filesubmission (choose Software developer).
