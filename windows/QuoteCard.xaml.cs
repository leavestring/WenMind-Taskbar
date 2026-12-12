using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Forms = System.Windows.Forms;
using Rectangle = System.Drawing.Rectangle;

namespace WenMind.Daily;

internal partial class QuoteCard : Window
{
    private sealed record Row(Quote Quote, bool Favorite, bool CanUse)
    {
        public string Action => CanUse ? "设为当前" : "当前";
        public string Heart => Favorite ? "\uEB52" : "\uEB51";
        public string FavoriteLabel => Favorite ? "取消收藏" : "收藏";
    }

    private readonly QuoteLibrary library;
    private readonly Action<Quote> useQuote;
    private Quote? shown;
    private bool plainCopy;
    private Rectangle work;
    private System.Drawing.Point anchor;

    public QuoteCard(QuoteLibrary library, Action refresh, Action<Quote> useQuote, Action openSettings, Action togglePin)
    {
        this.library = library;
        this.useQuote = useQuote;
        InitializeComponent();
        CloseButton.Click += (_, _) => Close();
        SettingsButton.Click += (_, _) => openSettings();
        PinButton.Click += (_, _) => togglePin();
        NextButton.Click += (_, _) => refresh();
        CopyButton.Click += (_, _) => Copy(shown);
        FavoriteButton.Click += (_, _) => ToggleFavorite(shown);
        LibraryButton.Click += (_, _) => ShowLibrary(true);
        BackButton.Click += (_, _) => ShowReader();
        SearchBox.TextChanged += (_, _) => RefreshList(reset: true);
        ClearButton.Click += (_, _) => { SearchBox.Clear(); SearchBox.Focus(); };
        FavoritesTab.Checked += (_, _) => RefreshList(reset: true);
        HistoryTab.Checked += (_, _) => RefreshList(reset: true);
        SizeChanged += (_, _) => Position();
        PreviewKeyDown += OnShortcut;
    }

    private bool InLibrary => LibraryPanel.Visibility == Visibility.Visible;

    private void OnShortcut(object sender, KeyEventArgs args)
    {
        switch (Keyboard.Modifiers, args.Key)
        {
            case (ModifierKeys.None, Key.Escape):
                if (InLibrary)
                    ShowReader();
                else
                    Close();
                break;
            case (ModifierKeys.Control, Key.L):
                if (InLibrary)
                    ShowReader();
                else
                    ShowLibrary(true);
                break;
            case (ModifierKeys.Control, Key.F) when InLibrary:
                SearchBox.Focus();
                SearchBox.SelectAll();
                break;
            case (ModifierKeys.Control, Key.D) when !InLibrary:
                if (!args.IsRepeat)
                    ToggleFavorite(shown);
                break;
            case (ModifierKeys.Control, Key.C) when !InLibrary:
                Copy(shown);
                break;
            case (ModifierKeys.None, Key.Right) when !InLibrary && NextButton.IsEnabled:
                if (!args.IsRepeat)
                    NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                break;
            default:
                return;
        }
        args.Handled = true;
    }

    public void SetQuote(DailyQuote? daily, AppSettings settings)
    {
        shown = daily?.Quote;
        plainCopy = settings.PlainCopy;
        FullText.Text = shown is null ? "正在准备名言…" : BreakAtPause(shown.Text);
        ReadingArea.ScrollToTop();
        Attribution.Text = shown?.Attribution is { Length: > 0 } byline ? $"—— {byline}" : "";
        Attribution.Visibility = Attribution.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        string schedule = settings.RefreshMinutes is { } interval ? $"每 {interval} 分钟更新" : "每日更新";
        bool pinned = daily?.Pinned == true;
        if (pinned)
            schedule = "已固定，暂停自动更新";
        PinButton.Tag = pinned ? "\uE77A" : "\uE718";
        PinButton.ToolTip = pinned ? "取消固定，从现在重新计时" : "固定当前名言，直到手动换句或取消固定";
        AutomationProperties.SetName(PinButton, pinned ? "取消固定" : "固定当前名言");
        PinButton.SetResourceReference(BackgroundProperty, pinned ? "Action" : "Card");
        SourceInfo.Text = shown is null ? "" : $"{shown.Provider}    ·    {schedule}";
        PinButton.IsEnabled = CopyButton.IsEnabled = FavoriteButton.IsEnabled = shown is not null;
        CopyButton.Content = "复制";
        UpdateFavorite();
        if (InLibrary)
            RefreshList();
    }

    // The reading column fits 17 full-width characters. Balance short couplets
    // at a natural pause without modifying the quote we store or copy.
    private static string BreakAtPause(string text)
    {
        const int columns = 17;
        if (text.Length <= columns || text.Length > columns * 2 || text.Any(c => c < 0x3000))
            return text;

        int split = Enumerable.Range(text.Length - columns, 2 * columns - text.Length + 1)
            .Where(i => "，。？！；：".Contains(text[i - 1]))
            .OrderBy(i => Math.Abs(i * 2 - text.Length)).FirstOrDefault();
        return split == 0 ? text : text.Insert(split, "\n");
    }

    private void UpdateFavorite()
    {
        bool saved = shown is not null && library.IsFavorite(shown);
        FavoriteButton.Tag = saved ? "\uEB52" : "\uEB51";
        FavoriteButton.Content = saved ? "已收藏" : "收藏";
        FavoriteButton.SetResourceReference(ForegroundProperty, saved ? "Accent" : "Secondary");
    }

    private void ToggleFavorite(Quote? quote)
    {
        if (quote is null)
            return;
        if (!library.ToggleFavorite(quote))
        {
            ShowMessage(library.FavoritesUnreadable
                ? "收藏文件读取失败，已保留原文件。请检查 favorites.json 后重启。"
                : "收藏未能保存，请检查本地目录的写入权限。");
            return;
        }

        UpdateFavorite();
        RefreshList();
    }

    public void ShowLibrary(bool favorites)
    {
        PinButton.Visibility = Brand.Visibility = Reader.Visibility = LibraryButton.Visibility = Visibility.Collapsed;
        LibraryTitle.Visibility = LibraryPanel.Visibility = Visibility.Visible;
        SearchBox.Clear();
        (favorites ? FavoritesTab : HistoryTab).IsChecked = true;
        RefreshList(reset: true);
        SearchBox.Focus();
    }

    private void ShowReader()
    {
        Message.Visibility = LibraryTitle.Visibility = LibraryPanel.Visibility = Visibility.Collapsed;
        PinButton.Visibility = Brand.Visibility = Reader.Visibility = LibraryButton.Visibility = Visibility.Visible;
        Focus();
    }

    private void RefreshList(bool reset = false)
    {
        Message.Visibility = Visibility.Collapsed;
        if (!InLibrary)
            return;

        FavoritesTab.Content = $"我的收藏  {library.Favorites.Count}";
        HistoryTab.Content = $"最近看过  {library.History.Count}";
        bool favorites = FavoritesTab.IsChecked == true;
        bool empty = SearchBox.Text.Length == 0;
        Hint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        ClearButton.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        Row[] rows = library.Search(favorites, SearchBox.Text)
            .Select(q => new Row(q, library.IsFavorite(q), q.Text != shown?.Text)).ToArray();
        Results.ItemsSource = rows;
        EmptyMessage.Text = rows.Length > 0 ? "" :
            !string.IsNullOrWhiteSpace(SearchBox.Text) ? "没有找到匹配的句子，试试其他关键词。" :
            favorites ? "还没有收藏\n在名言下方点「收藏」，就能在这里找到它。" : "还没有最近记录";
        if (favorites && library.FavoritesUnreadable)
            ShowMessage("收藏文件读取失败，已保留原文件。请检查 favorites.json 后重启。");
        if (reset && Results.Template.FindName("ResultsScroll", Results) is ScrollViewer scroll)
            scroll.ScrollToTop();
    }

    private void UseFromLibrary(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row })
        {
            ShowReader();
            useQuote(row.Quote);
        }
    }

    private void FavoriteFromLibrary(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row })
            ToggleFavorite(row.Quote);
    }

    private void CopyFromLibrary(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row } button)
            Copy(row.Quote, button);
    }

    public void SetRefreshing(bool refreshing)
    {
        NextButton.IsEnabled = !refreshing;
        NextButton.Content = refreshing ? "更新中…" : "换一句";
    }

    public void OpenNear(Rectangle? strip)
    {
        ShowReader();
        anchor = strip is { } bounds
            ? new System.Drawing.Point(bounds.Left + bounds.Width / 2, bounds.Top)
            : Forms.Cursor.Position;
        work = Forms.Screen.FromPoint(anchor).WorkingArea;
        nint handle = new WindowInteropHelper(this).EnsureHandle();
        var origin = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice
            .Transform(new Point(work.Left, work.Top));
        if (!IsVisible && origin is { } point)
        {
            Left = point.X;
            Top = point.Y;
            UpdateLayout();
        }

        // Move onto the intended monitor before it becomes visible so its DPI is applied.
        Position(handle);
        if (!IsVisible)
            Show();
        Position();
        Activate();
        Focus();
    }

    private void Position(nint handle = 0)
    {
        handle = handle == 0 ? new WindowInteropHelper(this).Handle : handle;
        if (handle == 0 || work.IsEmpty || !Native.GetWindowRect(handle, out var current))
            return;

        Rectangle window = current.Rectangle;
        if (window.Width <= 0 || window.Height <= 0)
            return;

        int gap = Math.Max(6, Native.GetDpiForWindow(handle) / 12);
        int left = Math.Clamp(anchor.X - window.Width / 2, work.Left + gap,
            Math.Max(work.Left + gap, work.Right - window.Width - gap));
        int top = Math.Max(work.Top + gap, work.Bottom - window.Height - gap);
        if (window.Left != left || window.Top != top)
            Native.PlaceWithoutActivating(handle, new Rectangle(left, top, window.Width, window.Height));
    }

    private void ShowMessage(string text)
    {
        Message.Text = text;
        Message.Visibility = Visibility.Visible;
    }

    private void Copy(Quote? quote, Button? source = null)
    {
        if (quote is null)
            return;

        try
        {
            Clipboard.SetText(quote.CopyText(plainCopy));
            if (source is null)
                CopyButton.Content = "已复制";
            else
                source.Tag = "\uE73E";
        }
        catch (ExternalException)
        {
            ShowMessage("剪贴板正忙，请重试复制。");
        }
    }
}
