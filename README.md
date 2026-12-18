# Shop Assistant Sticker Utility

A standalone Windows program that prints oil change reminders, parts stickers (Return, Core, Warranty, with store labels), fold-over key tags and review stickers with a QR code to your Google review page on a label printer such as a DYMO. It works offline and needs no installer.

ShopAssistant can open it ready to print through `tpfsticker://` links (`oil`, `keytag`, `review`, `shop`); a second link reuses the open window. `tpfsticker://review?print=1` and `tpfsticker://keytag?ro=…&print=1` (1.3.0) print one review sticker or key tag without showing the window.

## Download

Download `ShopAssistantStickerUtility.exe` and double-click it to run. See `GettingStarted.txt` for setup and printing steps.

Settings are saved separately for each Windows user in `%LOCALAPPDATA%\ShopAssistantStickerUtility\settings.xml`.

## Source code

The program's C# source is in `source/` (Windows Forms, .NET Framework 4.8, which every Windows 10 and 11 PC already has). It was recovered from the released program in December 2026 and now carries ShopAssistant's look: the dark green header with the Shop Assistant mark, green buttons and white cards.

To build it, install the .NET SDK and run this in `source/`:

```
dotnet build -c Release
```

The program appears in `source/bin/Release/net48/`. Copy it to the top of the repo to publish it; ShopAssistant's **Tools → Download** takes it from the `main` branch.
