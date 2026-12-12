<p align="center">
  <img src="docs/images/wenmind-logo.png" width="64" height="64" alt="WenMind quotation mark logo">
</p>

<h1 align="center">WenMind</h1>

<p align="center"><strong>English</strong> · <a href="README.zh-CN.md" lang="zh-CN">简体中文</a></p>

<p align="center">A daily Chinese quote on your Windows 11 taskbar.</p>

<p align="center">
  <a href="https://github.com/leavestring/WenMind-Taskbar/releases/latest">Download for Windows x64</a> ·
  <a href="#development-and-build">Run v0.2.0 from source</a> ·
  <a href="windows/README.md">Windows guide</a>
</p>

![WenMind showing a Chinese quote just left of the Windows 11 system tray](docs/images/wenmind-taskbar-demo.png)

WenMind puts a line of Chinese literature or philosophy in the free space on your primary taskbar. Hover to read the full quote and attribution, or click to open the card. The app interface is in Simplified Chinese.

## A closer look at v0.2.0

The screenshots below show the current source version. For the portable app, check the version on the [Releases page](https://github.com/leavestring/WenMind-Taskbar/releases).

### Read, save, and pin

<p align="center">
  <img src="docs/images/wenmind-reader.png" width="48%" alt="Light quote card with a line by Li Bai and controls to save, copy, or change it">
  <img src="docs/images/wenmind-reader-dark.png" width="48%" alt="Dark quote card showing a pinned favorite by Su Shi">
</p>

Use the heart to save a quote or the pin to keep it on the taskbar across restarts. Unpin it or choose **换一句** (Next quote) to resume automatic updates. The card follows the Windows light or dark theme.

### Find a quote again

<p align="center">
  <img src="docs/images/wenmind-library.png" width="48%" alt="Quote library with favorites, recent quotes, search, and actions to restore a quote">
  <img src="docs/images/wenmind-settings.png" width="44%" alt="Settings with a 15-minute refresh interval, offline mode, and copy preferences">
</p>

- **Library.** Open **句库** from the card or use the tray menu. Search favorites or the last 50 distinct quotes by text, author, or work. Choose **设为当前** to put a quote back on the taskbar.
- **Refresh.** Get a new quote each day or every 1–1440 minutes. Picking a quote manually restarts the interval.
- **Offline mode.** WenMind falls back to its built-in quotes when Hitokoto is unavailable. Enable **仅使用本地句库** to skip network requests entirely.
- **Copy.** Copy the quote with its attribution, or switch off **复制时附带作者与出处** for the text alone.

## Getting started

1. Download the Windows x64 ZIP from the [latest release](https://github.com/leavestring/WenMind-Taskbar/releases/latest) and extract the entire archive. If upgrading, quit the previous instance from the tray first.
2. Double-click `WenMind.Daily.exe`. The portable package includes the .NET runtime.
3. Right-click the quotation mark icon in the system tray to change settings, hide the taskbar text, launch at sign-in, or quit. If the icon is hidden, click the tray’s `^` arrow.

The current quote, preferences, favorites, and history stay on your device in `%LocalAppData%\WenMind\Daily`. See the [Windows guide](windows/README.md) for keyboard shortcuts and data files.

### Taskbar support

WenMind supports the **bottom taskbar on the primary Windows 11 display**. Open the quote from the tray when the taskbar is set to auto-hide, an app is in full screen, or there is too little free space. Windows Quick Settings can temporarily cover the quote. In local testing, the quote reappeared more reliably when Quick Settings was dismissed with `Esc` or `Win+A` than when the tray button was clicked again.

## Quote source and credits

WenMind uses the Hitokoto API at `https://v1.hitokoto.cn/`. It requests the literature (`c=d`) and philosophy (`c=k`) categories and reads the quote, author, and source from the JSON response. [Hitokoto API documentation](https://developer.hitokoto.cn/sentence/)

Thanks to the 萌创 team for running Hitokoto as a public service and to everyone who submits and maintains quotes. [Hitokoto](https://hitokoto.cn/)

## Development and build

WenMind uses C#, .NET 10, and WPF. With the .NET 10 SDK installed, run the app from the repository root.

```powershell
dotnet run --project windows/WenMind.Daily.csproj
```

To build a self-contained Windows x64 package, run the following command.

```powershell
dotnet publish windows/WenMind.Daily.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -o windows/dist/WenMind-Taskbar-win-x64
```

See the [Windows guide](windows/README.md) for usage and packaging details. The source code is in [windows/](windows/).

## License

MIT License © 2026 WenMind Studio
