using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WenMind.Daily;
using Rectangle = System.Drawing.Rectangle;

internal static class Program
{
    private static int checks;
    private static string? previews;

    [STAThread]
    private static void Main(string[] args)
    {
        var folder = Directory.CreateTempSubdirectory("WenMind-tests-");
        try
        {
            if (args.Contains("--desktop"))
            {
                TestDesktop(new LocalState(folder.FullName));
                return;
            }
            if (args.Contains("--online"))
            {
                using var service = new QuoteService(new LocalState(folder.FullName));
                Quote quote = service.FetchNextAsync(false, false, default).GetAwaiter().GetResult();
                Console.WriteLine($"Quote provider: {quote.Provider}");
                Check(Quote.IsValid(quote) && quote.Provider == "一言 Hitokoto", "online provider");
                return;
            }
            previews = args.FirstOrDefault();
            if (previews != null)
                Directory.CreateDirectory(previews);
            TestLibrary(folder.FullName);
            TestService(Path.Combine(folder.FullName, "cache"));
            TestRequests(Path.Combine(folder.FullName, "network"));
            TestTaskbar();
            TestWindows(Path.Combine(folder.FullName, "ui"));
            Console.WriteLine($"Passed {checks} checks.");
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    // Opt-in only. Uses the actual Windows desktop, notification area and single-instance lock.
    private static void TestDesktop(LocalState state)
    {
        Check(state.Write("settings.json", new AppSettings(OfflineOnly: true)), "prepare offline mode");
        var app = new App(state);
        app.InitializeComponent();
        bool finished = false;
        app.Startup += async (_, _) =>
        {
            await Task.Delay(2500);
            try
            {
                var strip = app.Windows.OfType<QuoteStrip>().Single();
                Console.WriteLine($"Taskbar strip visible: {strip.IsVisible}");
                var first = strip.Excerpt.Text;
                Check(first.Length > 0, "initial offline pick");
                Click(strip.QuoteButton);
                var card = app.Windows.OfType<QuoteCard>().Single();
                Click(card.FavoriteButton);
                Click(card.NextButton);
                Check(strip.Excerpt.Text != first && strip.Excerpt.Text == card.FullText.Text.Replace("\n", ""), "synchronized next");
                Click(card.LibraryButton);
                card.UpdateLayout();
                Click(Descendants<Button>(card.Results).Single(b => b.Content as string == "设为当前"));
                Check(strip.Excerpt.Text == first && first == card.FullText.Text.Replace("\n", ""), "synchronized restore");
                Click(card.PinButton);
                Check(state.Read<DailyQuote>("daily.json") is { Pinned: true }, "pin persisted");
                Click(card.SettingsButton);
                var settings = app.Windows.OfType<RefreshSettingsWindow>().Single();
                Check(settings.OfflineOnly.IsChecked == true, "load settings");
                Click(settings.SaveButton);
                finished = true;
            }
            finally
            {
                app.Shutdown();
            }
        };
        app.Run();
        Check(finished, "desktop test did not finish. Exit other WenMind instances first.");
        Console.WriteLine($"Passed {checks} desktop checks.");
    }

    private static void Check(bool condition, string name)
    {
        if (!condition)
            throw new Exception($"Failed: {name}");
        checks++;
    }

    private static readonly Quote First = new("长风破浪会有时，直挂云帆济沧海。", "李白", "《行路难》", "本地句库");
    private static readonly Quote Second = new("竹杖芒鞋轻胜马，谁怕？一蓑烟雨任平生。", "苏轼", "《定风波》", "本地句库");
    private static readonly Quote Third = new("海内存知己，天涯若比邻。", "王勃", "《送杜少府之任蜀州》", "本地句库");

    private static void TestLibrary(string directory)
    {
        var state = new LocalState(directory);
        var library = new QuoteLibrary(state);
        Check(library.ToggleFavorite(First), "save favorite");
        Check(library.ToggleFavorite(Second), "save second");
        for (int i = 0; i < 55; i++)
            library.Remember(First with { Text = i.ToString() });
        library.Remember(Second);
        library.Remember(Third);
        library.Remember(Second);
        library = new QuoteLibrary(state);
        Check(library.Favorites.SequenceEqual([Second, First]), "persistent favorites");
        Check(library.History.Count == 50 && library.History.DistinctBy(q => q.Text).Count() == 50 &&
            library.History[0] == Second && !library.History.Contains(First), "recent deduplication and eviction");
        Check(library.Search(true, " 李白 ").Single() == First, "author search");
        Check(library.Search(false, "少府").Single() == Third, "work search");
        Check(library.Search(true, "谁怕").Single() == Second, "text search");
        Check(library.ToggleFavorite(Second) && !new QuoteLibrary(state).IsFavorite(Second) &&
            library.History.Contains(Second), "remove favorite without touching history");
        string path = Path.Combine(directory, "favorites.json");
        File.WriteAllText(path, "bad");
        library = new QuoteLibrary(state);
        Check(!library.ToggleFavorite(Third) && File.ReadAllText(path) == "bad", "protect unreadable file");
        var blocked = new QuoteLibrary(new LocalState(path));
        Check(!blocked.ToggleFavorite(First) && !blocked.IsFavorite(First), "no phantom favorites");
    }

    private static void TestService(string directory)
    {
        var state = new LocalState(directory);
        var now = DateTimeOffset.Now;
        var daily = new DailyQuote(DateOnly.FromDateTime(now.DateTime), First, now);
        Check(!daily.NeedsRefresh(now, null) && daily.NeedsRefresh(now.AddDays(1), null), "daily change");
        Check(!daily.NeedsRefresh(now.AddMinutes(14), 15) && daily.NeedsRefresh(now.AddMinutes(15), 15), "interval boundary");
        Check(First.CopyText(true) == First.Text && First.CopyText(false).EndsWith(First.Attribution), "copy modes");
        Check((First with { Work = "", Author = "" }).CopyText(false) == First.Text, "no empty credit");
        state.Write("settings.json", new { ShowStrip = false, RefreshMinutes = 45 });
        Check(state.Read<AppSettings>("settings.json") == new AppSettings(false, 45), "old settings");
        state.Write("daily.json", daily with { RefreshedAt = null });
        using var service = new QuoteService(state);
        Check(service.ReadCache(now) == daily && service.Library.History.Single() == First, "old cache migration");
        for (int i = 0; i < 32; i++)
        {
            var next = service.FetchNextAsync(i % 2 == 0, true, default).GetAwaiter().GetResult();
            Check(next.Provider == "本地句库" && !service.Library.History.Take(8).Contains(next), $"offline pick {i}");
            Check(service.Save(daily with { Quote = next }), $"cache {i}");
        }
        using var restarted = new QuoteService(state);
        Check(restarted.ReadCache(now)?.Quote == service.Library.History[0] &&
            restarted.Library.History.SequenceEqual(service.Library.History), "restart");
        var pinned = daily.TogglePin(now);
        Check(restarted.Save(pinned) && restarted.ReadCache(now.AddDays(1)) == pinned, "pin survives restart");
        Check(!pinned.NeedsRefresh(now.AddDays(1), null) && !pinned.NeedsRefresh(now.AddDays(1), 1), "pause refresh");
        var resumed = pinned.TogglePin(now.AddDays(1));
        Check(!resumed.NeedsRefresh(now.AddDays(1), 1) && resumed.NeedsRefresh(now.AddDays(1).AddMinutes(1), 1),
            "unpin resets interval");
    }

    private static void TestTaskbar()
    {
        foreach (var dpi in new[] { 96, 120, 144, 192 })
        {
            var bar = new Rectangle(0, 1000, 1920, 80);
            var snapshot = new TaskbarSnapshot(0, bar, new Rectangle(0, 0, 1920, 1080), dpi);
            List<Rectangle> occupied = [new(0, 1000, 700, 80), new(1600, 1000, 320, 80)];
            var slot = TaskbarLayout.Evaluate(snapshot, occupied, true, null).Slot;
            Check(slot is { } area && bar.Contains(area) && area.Width == snapshot.Pixels(286)
                && !occupied.Any(area.IntersectsWith), $"free space at {dpi} dpi");
            occupied.Add(new(700, 1000, 900, 80));
            Check(TaskbarLayout.Evaluate(snapshot, occupied, false, slot).PreviousSlotOccupied,
                $"partial scan at {dpi} dpi");
            Check(TaskbarLayout.Evaluate(snapshot, occupied, true, slot).Slot is null, $"full bar at {dpi} dpi");
        }
    }

    private sealed class FakeApi(bool fail) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests++;
            if (fail)
                throw new HttpRequestException("Offline");
            return Task.FromResult(new HttpResponseMessage
            {
                Content = new StringContent("""{"hitokoto":" 示例名言 ","from_who":"作者","from":"作品"}"""),
            });
        }
    }

    private static void TestRequests(string directory)
    {
        var state = new LocalState(directory);
        var ok = new FakeApi(false);
        using var service = new QuoteService(state, ok);
        Check(Pick(service, true).Provider == "本地句库" && ok.Requests == 0, "offline skips HTTP");
        Check(Pick(service) == new Quote("示例名言", "作者", "作品", "一言 Hitokoto"), "parse API response");
        Check(Pick(service).Provider == "本地句库" && ok.Requests == 1, "rapid next uses local collection");
        var failed = new FakeApi(true);
        using var disconnected = new QuoteService(state, failed);
        Check(Pick(disconnected).Provider == "本地句库", "network fallback");
        Check(Pick(disconnected).Provider == "本地句库" && failed.Requests == 1, "skip repeated request after failure");

        static Quote Pick(QuoteService source, bool offline = false) =>
            source.FetchNextAsync(false, offline, default).GetAwaiter().GetResult();
    }

    private static void TestWindows(string directory)
    {
        var app = new App();
        app.InitializeComponent();
        Palette.Apply(app.Resources, false, false);
        var library = new QuoteLibrary(new LocalState(directory));
        foreach (var q in new[] { Third, Second, First })
            library.Remember(q);
        library.ToggleFavorite(Second);
        Quote? selected = null;
        int next = 0;
        int pins = 0;
        var card = new QuoteCard(library, () => next++, q => selected = q, () => { }, () => pins++);
        var daily = new DailyQuote(DateOnly.FromDateTime(DateTime.Today), First);
        card.SetQuote(daily, new());
        ShowHidden(card);
        Render(card, "reader");
        Click(card.NextButton);
        Check(next == 1, "manual change");
        Click(card.FavoriteButton);
        Check(library.IsFavorite(First), "card favorite");
        Palette.Apply(app.Resources, true, false);
        Click(card.PinButton);
        Check(pins == 1, "pin click");
        card.SetQuote(daily with { Quote = Second, Pinned = true }, new(RefreshMinutes: 30));
        Check(card.FullText.Text.Contains('\n') && card.FullText.Text.Replace("\n", "") == Second.Text, "balance couplet");
        Render(card, "reader-dark");
        card.ShowLibrary(false);
        Render(card, "library-dark");
        Check(card.Results.Items.Count == 3, "history tab");
        card.FavoritesTab.IsChecked = true;
        card.SearchBox.Text = "李白";
        Check(card.Results.Items.Count == 1, "search in favorites");
        Click(card.ClearButton);
        Check(card.Results.Items.Count == 2, "clear search");
        Palette.Apply(app.Resources, false, false);
        card.HistoryTab.IsChecked = true;
        Render(card, "library");
        Click(Descendants<Button>(card.Results).First(b => b.Content as string == "设为当前"));
        Check(selected == First && card.Reader.IsVisible, "reuse a quote");
        for (int i = 0; i < 50; i++)
            library.Remember(First with { Text = $"测试名言 {i}" });
        card.ShowLibrary(false);
        card.UpdateLayout();
        var scroll = Descendants<ScrollViewer>(card.Results).First();
        Check(scroll.ScrollableHeight > 0 && card.Results.ItemContainerGenerator.ContainerFromIndex(49) == null,
            "render only visible rows");
        scroll.ScrollToBottom();
        card.UpdateLayout();
        Check(card.Results.ItemContainerGenerator.ContainerFromIndex(49) != null, "scroll to oldest quote");
        card.SearchBox.Text = "测试名言 49";
        card.UpdateLayout();
        Check(scroll.VerticalOffset == 0 && card.Results.Items.Count == 1, "search resets scroll");
        Click(card.BackButton);
        card.SetQuote(daily with { Quote = First with { Text = new string('山', 500) } }, new());
        Render(card, "long");
        Check(card.ReadingArea.ScrollableHeight > 0 && card.NextButton.IsVisible, "long quote scrolls");
        Palette.Apply(app.Resources, false, true);
        Render(card, "contrast");
        card.Close();

        var strip = new QuoteStrip(() => { });
        strip.SetQuote(Third);
        ShowHidden(strip);
        Render(strip, "strip");
        Check(strip.QuoteButton.ToolTip is TextBlock tip && tip.Text == Third.CopyText(false), "strip preview");
        strip.Close();

        Palette.Apply(app.Resources, false, false);
        AppSettings? saved = null;
        var settings = new RefreshSettingsWindow(new(), value => { saved = value; return true; });
        ShowHidden(settings);
        Render(settings, "settings");
        settings.IntervalMode.IsChecked = true;
        settings.MinutesInput.Text = "1441";
        Click(settings.SaveButton);
        Check(settings.Message.IsVisible && saved == null, "invalid interval");
        Click(Descendants<Button>(settings).Single(b => b.CommandParameter as string == "15"));
        settings.OfflineOnly.IsChecked = true;
        settings.IncludeSource.IsChecked = false;
        Render(settings, "interval");
        Palette.Apply(app.Resources, true, false);
        Render(settings, "settings-dark");
        Click(settings.SaveButton);
        Check(saved == new AppSettings(true, 15, true, true), "save preferences");
    }

    private static void ShowHidden(Window window)
    {
        window.ShowActivated = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -10000;
        window.Top = -10000;
        window.Show();
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static IEnumerable<T> Descendants<T>(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T item)
                yield return item;
            foreach (var descendant in Descendants<T>(child))
                yield return descendant;
        }
    }

    private static void Render(Window window, string name)
    {
        window.UpdateLayout();
        if (previews == null)
            return;
        var content = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth * 2),
            (int)Math.Ceiling(content.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        bitmap.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(previews, name + ".png"));
        encoder.Save(file);
    }
}
