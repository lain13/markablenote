using System.Windows;
using System.Windows.Media;

namespace MarkableNote.Services;

internal static class ThemeManager
{
    private static readonly IReadOnlyDictionary<string, string> Dark =
        new Dictionary<string, string>
        {
            ["Brush.Window"] = "#17191A",
            ["Brush.Background"] = "#1D2022",
            ["Brush.Sidebar"] = "#20272B",
            ["Brush.Panel"] = "#25292C",
            ["Brush.PanelAlt"] = "#2B3033",
            ["Brush.Toolbar"] = "#222628",
            ["Brush.Border"] = "#363C3F",
            ["Brush.TextPrimary"] = "#F4F5F6",
            ["Brush.TextSecondary"] = "#C7CDD1",
            ["Brush.TextMuted"] = "#899297",
            ["Brush.Accent"] = "#D98B3A",
            ["Brush.AccentMuted"] = "#594127",
            ["Brush.Selection"] = "#394146",
            ["Brush.Hover"] = "#30363A",
            ["Brush.TagBackground"] = "#343A3E"
        };

    private static readonly IReadOnlyDictionary<string, string> Light =
        new Dictionary<string, string>
        {
            ["Brush.Window"] = "#E9ECEE",
            ["Brush.Background"] = "#FFFFFF",
            ["Brush.Sidebar"] = "#263238",
            ["Brush.Panel"] = "#F8F9FA",
            ["Brush.PanelAlt"] = "#EFF1F2",
            ["Brush.Toolbar"] = "#FAFAFA",
            ["Brush.Border"] = "#D8DCDF",
            ["Brush.TextPrimary"] = "#202428",
            ["Brush.TextSecondary"] = "#535B61",
            ["Brush.TextMuted"] = "#858D92",
            ["Brush.Accent"] = "#C97828",
            ["Brush.AccentMuted"] = "#F3DFC9",
            ["Brush.Selection"] = "#E5E8EA",
            ["Brush.Hover"] = "#EEF0F1",
            ["Brush.TagBackground"] = "#E6E9EB"
        };

    public static void Apply(string? theme)
    {
        var palette = theme?.Equals("light", StringComparison.OrdinalIgnoreCase) == true
            ? Light
            : Dark;

        foreach (var (key, value) in palette)
        {
            var color = (System.Windows.Media.Color)
                System.Windows.Media.ColorConverter.ConvertFromString(value);

            // Brushes loaded from a ResourceDictionary may be frozen by WPF.
            // Replacing the DynamicResource value updates every consumer and
            // also makes repeated light/dark switches safe.
            Application.Current.Resources[key] = new SolidColorBrush(color);
        }
    }
}
