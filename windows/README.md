# WenMind Daily for Windows 11

**English** · [简体中文](README.zh-CN.md)

WenMind fits a Chinese quote into the free space on your primary Windows 11 taskbar. Click the text or the WenMind tray icon to read the full quote, author, and source.

## Using WenMind

1. Download the portable package from the [latest release](https://github.com/leavestring/WenMind-Taskbar/releases/latest), extract it, and double-click `WenMind.Daily.exe`. The package includes the .NET runtime.
2. Look for the quotation mark icon in the system tray or its hidden icons menu. Right-click it to open settings, show or hide the taskbar text, toggle launch at sign-in, or quit.
3. In **设置…** (Settings), choose a daily quote or enter a fixed interval of 1–1440 minutes. The interval starts from the most recent quote change and carries over when you restart the app.
4. Click **换一句** (Next quote) in the detail card to update both the card and the taskbar. You can also copy the current quote and its source from the card.

### Library and preferences in v0.2.0

<img src="../docs/images/wenmind-library.png" width="46%" alt="Library"> <img src="../docs/images/wenmind-settings.png" width="43%" alt="Interval and offline settings">

- Use **收藏** to save a quote. Open **句库** or the tray to search favorites and the last 50 distinct quotes by text, author, or work. **设为当前** updates both the card and the taskbar. Removing a favorite preserves its history entry.
- Click the pin to pause automatic refresh across restarts. Unpinning or choosing another quote restarts the interval. Daily mode keeps that quote until the local date changes.
- WenMind requests literature and philosophy quotes from [Hitokoto](https://developer.hitokoto.cn/sentence/). It uses local quotes for requests less than two seconds apart, repeats of the last eight quotes, and for 30 seconds after a failed request. **仅使用本地句库** disables network requests and keeps the current quote until the next change.
- Turn off **复制时附带作者与出处** to copy just the quote. On the card, use `Ctrl+D` to toggle a favorite, `Ctrl+C` to copy, `→` for another quote and `Ctrl+L` to toggle the library. In the library, press `Ctrl+F` to search or `Esc` to return. Press `Esc` again to close.

The current quote, preferences, favorites, and history live in `daily.json`, `settings.json`, `favorites.json`, and `history.json` under `%LocalAppData%\WenMind\Daily`. Quit the previous version from the tray before launching an upgrade. Existing quotes and refresh settings carry over.

The taskbar text appears in a transparent window over the primary display’s bottom taskbar. When Windows Quick Settings closes, WenMind checks the taskbar and restores the text. Windows may temporarily keep the taskbar in front of the quote. You can still open the card from the tray when the taskbar auto-hides, an app is in full screen, or space is limited.

## Building the portable app

Run `dotnet run --project tests/WenMind.Tests.csproj -c Release` for offline checks. Append `-- --desktop` for a separate desktop test after quitting other WenMind instances, or `-- --online` for a live Hitokoto check. Each run uses a temporary data directory.

Run these commands from the repository root with the .NET 10 SDK installed.

```powershell
dotnet build windows/WenMind.Daily.csproj
dotnet publish windows/WenMind.Daily.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -o windows/dist/WenMind-Daily-win-x64
```

Distribute the entire `windows/dist/WenMind-Daily-win-x64` directory. Launch at sign-in uses the executable’s current path. If you move the directory, re-enable the option from the system tray.
