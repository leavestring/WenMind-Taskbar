<p align="center">
  <img src="docs/images/wenmind-logo.png" width="64" height="64" alt="WenMind quotation mark logo">
</p>

<h1 align="center">WenMind</h1>

<p align="center"><strong>English</strong> · <a href="README.zh-CN.md" lang="zh-CN">简体中文</a></p>

<p align="center">A daily Chinese quote on your Windows 11 taskbar.</p>

<p align="center">
  <a href="https://github.com/leavestring/WenMind-Taskbar/releases/latest">Download the portable Windows x64 app</a>
</p>

![WenMind taskbar quote and detail card on a misty mountain desktop](docs/images/wenmind-banner.png)

WenMind runs in the background and displays a Chinese quote in the free space on your primary taskbar. Click the quote to read it in full.

## On the taskbar

![Windows 11 screenshot showing a WenMind quote just to the left of the system tray](docs/images/wenmind-taskbar-demo.png)

The taskbar shows a single line and truncates longer quotes. Click it to open a card with the full text, author, and source. From there you can copy the quote or pick another one.

## Features

- **Choose how often the quote changes.** The default is once per day, based on your local date. You can also set an interval of 1–1440 minutes.
- **Get another quote at any time.** Click **换一句** (Next quote) to update both the card and the taskbar. In interval mode, this also restarts the timer.
- **Read quotes offline.** WenMind requests literature and philosophy quotes from Hitokoto. If the request fails or returns a quote you have seen recently, the app picks one from its built-in collection.
- **Control WenMind from the system tray.** Show or hide the taskbar text, change the refresh interval, enable launch at sign-in, or quit.

## Getting started

1. Download the Windows x64 ZIP from the [latest release](https://github.com/leavestring/WenMind-Taskbar/releases/latest) and extract the entire archive.
2. Double-click `WenMind.Daily.exe`. The portable package includes the .NET runtime.
3. Right-click the WenMind quotation mark icon in the system tray and select **设置…** (Settings) to adjust the refresh interval. If the icon is hidden, click the tray’s **^** arrow.

Choose **隐藏任务栏文字** (Hide taskbar text) to keep reading quotes from the tray, or **退出** (Quit) to close the app. WenMind saves the current quote and settings in `%LocalAppData%\WenMind\Daily` and restores them on restart.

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
