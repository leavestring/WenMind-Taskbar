using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WenMind.Daily;

internal partial class RefreshSettingsWindow : Window
{
    public RefreshSettingsWindow(AppSettings settings, Func<AppSettings, bool> save)
    {
        InitializeComponent();
        int? minutes = settings.RefreshMinutes;
        OfflineOnly.IsChecked = settings.OfflineOnly;
        IncludeSource.IsChecked = !settings.PlainCopy;
        MinutesInput.Text = (minutes ?? 30).ToString(CultureInfo.InvariantCulture);
        DailyMode.Checked += (_, _) => UpdateMode();
        IntervalMode.Checked += (_, _) => UpdateMode();
        DailyMode.IsChecked = minutes is null;
        IntervalMode.IsChecked = minutes is not null;
        MinutesInput.TextChanged += (_, _) => ClearMessage();
        CancelButton.Click += (_, _) => Close();
        SaveButton.Click += (_, _) => Save(settings, save);
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape)
                return;
            args.Handled = true;
            Close();
        };
    }

    private void UpdateMode()
    {
        ClearMessage();
        bool interval = IntervalMode.IsChecked == true;
        IntervalEditor.Visibility = interval ? Visibility.Visible : Visibility.Collapsed;
        ScheduleHint.Text = interval ? "可设为 1–1440 分钟。手动换句后重新计时。" : "按本地日期更新，手动换句后当天保留新句。";
    }

    private void SetPreset(object sender, RoutedEventArgs e) =>
        MinutesInput.Text = (string)((Button)sender).CommandParameter;

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Discard(object sender, RoutedEventArgs e) => Close();

    private void Save(AppSettings settings, Func<AppSettings, bool> save)
    {
        int? minutes = null;
        if (IntervalMode.IsChecked == true)
        {
            if (!int.TryParse(MinutesInput.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ||
                value is < AppSettings.MinimumMinutes or > AppSettings.MaximumMinutes)
            {
                ShowMessage($"请输入 {AppSettings.MinimumMinutes} 到 {AppSettings.MaximumMinutes} 之间的整数。");
                MinutesInput.Focus();
                MinutesInput.SelectAll();
                return;
            }
            minutes = value;
        }

        if (save(settings with
            {
                RefreshMinutes = minutes,
                OfflineOnly = OfflineOnly.IsChecked == true,
                PlainCopy = IncludeSource.IsChecked != true,
            }))
            Close();
        else
            ShowMessage("设置未能保存，请重试。");
    }

    private void ShowMessage(string text)
    {
        Message.Text = text;
        Message.Visibility = Visibility.Visible;
    }

    private void ClearMessage() => Message.Visibility = Visibility.Collapsed;
}
