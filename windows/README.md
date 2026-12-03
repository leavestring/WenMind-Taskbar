# WenMind Daily for Windows 11

**English** · [简体中文](README.zh-CN.md)

WenMind fits a Chinese quote into the free space on your primary Windows 11 taskbar. Click the text or the WenMind tray icon to read the full quote, author, and source.

## Using WenMind

1. Download the portable package from the [latest release](https://github.com/leavestring/WenMind-Taskbar/releases/latest), extract it, and double-click `WenMind.Daily.exe`. The package includes the .NET runtime.
2. Look for the quotation mark icon in the system tray or its hidden icons menu. Right-click it to open settings, show or hide the taskbar text, toggle launch at sign-in, or quit.
3. In **设置…** (Settings), choose a daily quote or enter a fixed interval of 1–1440 minutes. The interval starts from the most recent quote change and carries over when you restart the app.
4. Click **换一句** (Next quote) in the detail card to update both the card and the taskbar. You can also copy the current quote and its source from the card.

Daily mode follows the local calendar date. If you change a quote manually, the new one stays for the rest of the day. WenMind requests literature and philosophy quotes from Hitokoto, falling back to a built-in Chinese collection when a request fails or returns a recent quote. It stores the quote cache and settings in `%LocalAppData%\WenMind\Daily`. [Hitokoto API documentation](https://developer.hitokoto.cn/sentence/)

The taskbar text appears in a transparent window over the primary display’s bottom taskbar. When Windows Quick Settings closes, WenMind checks the taskbar and restores the text. Windows may temporarily keep the taskbar in front of the quote. You can still open the card from the tray when the taskbar auto-hides, an app is in full screen, or space is limited.

## Building the portable app

Run these commands from the repository root with the .NET 10 SDK installed.

```powershell
dotnet build windows/WenMind.Daily.csproj
dotnet publish windows/WenMind.Daily.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -o windows/dist/WenMind-Daily-win-x64
```

Distribute the entire `windows/dist/WenMind-Daily-win-x64` directory. Launch at sign-in uses the executable’s current path. If you move the directory, re-enable the option from the system tray.
