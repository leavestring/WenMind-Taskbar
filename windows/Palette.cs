using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace WenMind.Daily;

internal static class Palette
{
    public static void Apply(ResourceDictionary resources) => Apply(resources, Equals(Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
        "SystemUsesLightTheme", 1), 0), SystemParameters.HighContrast);

    internal static void Apply(ResourceDictionary resources, bool dark, bool highContrast)
    {
        if (highContrast)
        {
            resources["Card"] = resources["Input"] = SystemColors.WindowBrush;
            resources["Text"] = resources["Secondary"] = resources["Divider"] = SystemColors.WindowTextBrush;
            resources["Accent"] = SystemColors.HighlightBrush;
            resources["OnAccent"] = SystemColors.HighlightTextBrush;
            resources["Action"] = resources["Hover"] = SystemColors.ControlBrush;
            resources["Scenery"] = Visibility.Collapsed;
            return;
        }

        resources["Scenery"] = Visibility.Visible;
        resources["Card"] = Brush(dark ? "#162822" : "#F9FBF8");
        resources["Input"] = Brush(dark ? "#11201E" : "#FFFFFF");
        resources["Text"] = Brush(dark ? "#F0F7EF" : "#162F28");
        resources["Secondary"] = Brush(dark ? "#B0C8BE" : "#4B675E");
        resources["Accent"] = Brush(dark ? "#9FE0C2" : "#1E604C");
        resources["OnAccent"] = Brush(dark ? "#103B30" : "#FFFFFF");
        resources["Action"] = Brush(dark ? "#29493D" : "#DDEEE4");
        resources["Divider"] = Brush(dark ? "#385349" : "#D5E2DB");
        resources["Hover"] = Brush(dark ? "#30413F" : "#E6EDE9");
        resources["Ink"] = Brush(dark ? "#79BCA7" : "#287365");
        resources["Sun"] = Brush(dark ? "#F6C28C" : "#EF9566");
    }

    private static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
