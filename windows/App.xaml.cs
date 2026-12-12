using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace WenMind.Daily;

public partial class App : Application
{
    private const string SettingsName = "settings.json";
    private static readonly TimeSpan PlacementGracePeriod = TimeSpan.FromSeconds(2.5);
    private static readonly TimeSpan QuickSettingsRetryPeriod = TimeSpan.FromSeconds(2);
    private readonly LocalState state;
    private readonly CancellationTokenSource shutdown = new();
    private readonly DispatcherTimer timer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(900),
    };
    private readonly DispatcherTimer placementRetry = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(100),
    };
    private QuoteService service = null!;
    private QuoteStrip strip = null!;
    private QuoteCard? card;
    private RefreshSettingsWindow? settingsWindow;
    private Forms.NotifyIcon? tray;
    private Forms.ToolStripMenuItem visibilityItem = null!;
    private Forms.ToolStripMenuItem startupItem = null!;
    private Icon? icon;
    private Mutex? instance;
    private DailyQuote? daily;
    private Rectangle? slot;
    private TaskbarSnapshot? placedOn;
    private long lastPlacement;
    private Native.WinEventCallback? foregroundCallback;
    private nint foregroundHook;
    private Native.WinEventCallback? quickSettingsCallback;
    private nint quickSettingsHook;
    private nint quickSettingsWindow;
    private long quickSettingsClosedAt;
    private AppSettings settings = new();
    private bool checkingPlacement;
    private CancellationTokenSource? pendingQuote;

    public App() : this(new LocalState()) { }

    internal App(LocalState state) => this.state = state;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instance = new Mutex(initiallyOwned: false, @"Local\WenMind.Daily", out bool first);
        if (!first)
        {
            Shutdown();
            return;
        }

        Palette.Apply(Resources);
        settings = state.Read<AppSettings>(SettingsName) ?? new AppSettings();
        if (settings.RefreshMinutes is < AppSettings.MinimumMinutes or > AppSettings.MaximumMinutes)
            settings = settings with { RefreshMinutes = null };
        service = new QuoteService(state);
        strip = new QuoteStrip(OpenDetails);
        CreateTray();
        daily = service.ReadCache(DateTimeOffset.Now);
        if (daily is not null)
            ShowCurrentQuote(daily.Quote);
        SystemEvents.UserPreferenceChanged += ThemeChanged;
        foregroundCallback = (_, _, _, _, _, _, _) => RequestPlacement();
        quickSettingsCallback = (_, _, window, objectId, childId, _, _) =>
        {
            if (window == quickSettingsWindow && objectId == 0 && childId == 0)
                RequestPlacement(quickSettingsClosed: true);
        };
        foregroundHook = Native.WatchForeground(foregroundCallback);
        timer.Tick += (_, _) => Refresh();
        placementRetry.Tick += (_, _) => RetryPlacement();
        timer.Start();
        Refresh();
    }

    private void CreateTray()
    {
        using var resource = GetResourceStream(new Uri("/WenMind.Daily;component/wenmind.ico", UriKind.Relative)).Stream;
        using var original = new Icon(resource);
        icon = (Icon)original.Clone();
        var openItem = new Forms.ToolStripMenuItem("查看名言", null, (_, _) => OpenDetails());
        var nextItem = new Forms.ToolStripMenuItem("换一句", null, (_, _) => _ = RefreshQuoteAsync(manual: true));
        var favoritesItem = new Forms.ToolStripMenuItem("我的收藏", null, (_, _) => OpenLibrary(true));
        var recentItem = new Forms.ToolStripMenuItem("最近看过", null, (_, _) => OpenLibrary(false));
        visibilityItem = new Forms.ToolStripMenuItem(VisibilityLabel, null, (_, _) => ToggleStrip());
        var settingsItem = new Forms.ToolStripMenuItem("设置…", null, (_, _) => OpenSettings());
        startupItem = new Forms.ToolStripMenuItem("登录时启动", null, (_, _) => ToggleLoginStartup())
        {
            Checked = LocalState.StartupEnabled(),
        };
        var exitItem = new Forms.ToolStripMenuItem("退出", null, (_, _) => Shutdown());
        var menu = new Forms.ContextMenuStrip();
        menu.Items.AddRange([openItem, nextItem, favoritesItem, recentItem, new Forms.ToolStripSeparator(),
            visibilityItem, settingsItem, startupItem, new Forms.ToolStripSeparator(), exitItem]);
        menu.Opening += (_, _) =>
        {
            startupItem.Checked = LocalState.StartupEnabled();
            nextItem.Enabled = pendingQuote is null;
        };
        tray = new Forms.NotifyIcon
        {
            Icon = icon,
            Text = "WenMind 每日一言",
            ContextMenuStrip = menu,
            Visible = true,
        };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                OpenDetails();
        };
    }

    private string VisibilityLabel => settings.ShowStrip ? "隐藏任务栏文字" : "显示任务栏文字";

    private void ToggleStrip()
    {
        settings = settings with { ShowStrip = !settings.ShowStrip };
        if (!state.Write(SettingsName, settings))
            tray?.ShowBalloonTip(2500, "WenMind", "本次已切换，设置未能保存。", Forms.ToolTipIcon.Info);
        visibilityItem.Text = VisibilityLabel;
        Refresh();
    }

    private void OpenSettings()
    {
        card?.Close();
        if (settingsWindow is not null)
        {
            settingsWindow.Activate();
            return;
        }

        settingsWindow = new RefreshSettingsWindow(settings, SaveSettings);
        settingsWindow.Closed += (_, _) => settingsWindow = null;
        settingsWindow.Show();
        settingsWindow.Activate();
    }

    private bool SaveSettings(AppSettings preferences)
    {
        // The tray can toggle visibility while the settings window is open.
        AppSettings updated = preferences with { ShowStrip = settings.ShowStrip };
        if (!state.Write(SettingsName, updated))
            return false;

        if (settings.OfflineOnly != updated.OfflineOnly)
            CancelPendingQuote();
        settings = updated;
        UpdateCard();
        Refresh();
        return true;
    }

    private void ToggleLoginStartup()
    {
        if (LocalState.SetStartup(!LocalState.StartupEnabled()))
            startupItem.Checked = LocalState.StartupEnabled();
        else
            tray?.ShowBalloonTip(2500, "WenMind", "登录启动设置未能保存。", Forms.ToolTipIcon.Info);
    }

    private void Refresh()
    {
        _ = RefreshQuoteAsync();
        _ = RefreshPlacementAsync();
    }

    private async Task RefreshQuoteAsync(bool manual = false)
    {
        if (pendingQuote is not null || (!manual && daily?.NeedsRefresh(DateTimeOffset.Now, settings.RefreshMinutes) == false))
            return;

        using var request = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token);
        pendingQuote = request;
        card?.SetRefreshing(true);
        try
        {
            Quote next = await service.FetchNextAsync(!manual && settings.RefreshMinutes is null,
                settings.OfflineOnly, request.Token);
            var now = DateTimeOffset.Now;
            if (request.IsCancellationRequested || (!manual && daily?.NeedsRefresh(now, settings.RefreshMinutes) == false))
                return;

            UseQuote(next);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
        }
        finally
        {
            if (pendingQuote == request)
            {
                pendingQuote = null;
                card?.SetRefreshing(false);
            }
        }
    }

    private void CancelPendingQuote()
    {
        pendingQuote?.Cancel();
        pendingQuote = null;
        card?.SetRefreshing(false);
    }

    private void UseQuote(Quote quote)
    {
        var now = DateTimeOffset.Now;
        SetCurrent(new DailyQuote(DateOnly.FromDateTime(now.DateTime), quote, now));
    }

    private void TogglePin()
    {
        if (daily is null)
            return;
        CancelPendingQuote();
        SetCurrent(daily.TogglePin(DateTimeOffset.Now));
    }

    private void SetCurrent(DailyQuote current)
    {
        daily = current;
        if (!service.Save(daily))
            tray?.ShowBalloonTip(2500, "WenMind", "当前名言或最近记录未能保存，重启后可能丢失。", Forms.ToolTipIcon.Info);
        ShowCurrentQuote(current.Quote);
    }

    private void ShowCurrentQuote(Quote quote)
    {
        strip.SetQuote(quote);
        UpdateCard();

        string text = quote.Text.ReplaceLineEndings(" ");
        if (text.Length > 58)
        {
            int cutoff = Array.FindLast(StringInfo.ParseCombiningCharacters(text), index => index <= 56);
            text = text[..cutoff] + "…";
        }
        if (tray is not null)
            tray.Text = text;
    }

    private async Task RefreshPlacementAsync(bool raiseExisting = false)
    {
        TaskbarSnapshot? snapshot = settings.ShowStrip && daily is not null ? TaskbarLayout.Capture() : null;
        WatchQuickSettings(snapshot is null ? 0 : Native.FindQuickSettings());
        if (!CanKeepPlacement(snapshot))
        {
            HideStrip();
        }
        else if (raiseExisting && slot is { } current && !strip.ShowAt(current))
        {
            HideStrip();
        }

        if (snapshot is null || checkingPlacement)
            return;

        checkingPlacement = true;
        Rectangle? previous = slot;
        try
        {
            TaskbarScan scan = await Task.Run(() => TaskbarLayout.FindSlot(snapshot, previous));
            if (shutdown.IsCancellationRequested)
                return;

            if (!settings.ShowStrip || TaskbarLayout.Capture() != snapshot)
            {
                HideStrip();
                return;
            }

            if (!scan.Complete)
            {
                if (scan.PreviousSlotOccupied || !CanKeepPlacement(snapshot))
                    HideStrip();
                return;
            }

            if (scan.Slot is not { } bounds || !strip.ShowAt(bounds))
            {
                HideStrip();
                return;
            }

            slot = bounds;
            placedOn = snapshot;
            lastPlacement = Stopwatch.GetTimestamp();
        }
        finally
        {
            checkingPlacement = false;
        }
    }

    private void RequestPlacement(bool quickSettingsClosed = false) => _ = Dispatcher.InvokeAsync(() =>
    {
        if (shutdown.IsCancellationRequested)
            return;

        _ = RefreshPlacementAsync(raiseExisting: true);
        if (quickSettingsClosed)
        {
            quickSettingsClosedAt = Stopwatch.GetTimestamp();
            RetryPlacement();
        }
    });

    private void RetryPlacement()
    {
        if (Stopwatch.GetElapsedTime(quickSettingsClosedAt) >= QuickSettingsRetryPeriod ||
            !settings.ShowStrip || (quickSettingsWindow != 0 && Native.IsWindowVisible(quickSettingsWindow)))
        {
            placementRetry.Stop();
            return;
        }

        // Reuse the validated slot. The regular timer still scans the layout independently.
        if (slot is { } bounds && CanKeepPlacement(TaskbarLayout.Capture()) &&
            strip.ShowAt(bounds) && strip.IsExposedAt(bounds))
        {
            placementRetry.Stop();
            return;
        }

        placementRetry.Start();
    }

    private void WatchQuickSettings(nint window)
    {
        if (window == quickSettingsWindow)
            return;

        if (quickSettingsHook != 0)
            Native.UnhookWinEvent(quickSettingsHook);

        quickSettingsWindow = window;
        quickSettingsHook = window != 0 && quickSettingsCallback is { } callback
            ? Native.WatchWindowHide(window, callback)
            : 0;
    }

    private bool CanKeepPlacement(TaskbarSnapshot? snapshot) =>
        snapshot is not null && placedOn == snapshot && slot is not null &&
        Stopwatch.GetElapsedTime(lastPlacement) <= PlacementGracePeriod;

    private void HideStrip()
    {
        if (strip.IsVisible)
            strip.Hide();
        slot = null;
        placedOn = null;
    }

    private void OpenDetails()
    {
        if (card is null)
        {
            card = new QuoteCard(service.Library, () => _ = RefreshQuoteAsync(manual: true),
                quote =>
                {
                    CancelPendingQuote();
                    UseQuote(quote);
                }, OpenSettings, TogglePin);
            card.Closed += (_, _) => card = null;
        }

        UpdateCard();
        card.SetRefreshing(pendingQuote is not null);
        card.OpenNear(slot);
    }

    private void OpenLibrary(bool favorites)
    {
        OpenDetails();
        card?.ShowLibrary(favorites);
    }

    private void UpdateCard() => card?.SetQuote(daily, settings);

    private void ThemeChanged(object sender, UserPreferenceChangedEventArgs e) =>
        _ = Dispatcher.InvokeAsync(() => Palette.Apply(Resources));

    protected override void OnExit(ExitEventArgs e)
    {
        timer.Stop();
        placementRetry.Stop();
        if (foregroundHook != 0)
            Native.UnhookWinEvent(foregroundHook);
        WatchQuickSettings(0);
        SystemEvents.UserPreferenceChanged -= ThemeChanged;
        shutdown.Cancel();
        if (tray is not null)
        {
            tray.Visible = false;
            tray.ContextMenuStrip?.Dispose();
            tray.Dispose();
        }

        icon?.Dispose();
        service?.Dispose();
        instance?.Dispose();
        shutdown.Dispose();
        base.OnExit(e);
    }
}
