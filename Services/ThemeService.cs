using System.Windows;
using System.Windows.Media;

namespace KBOptimizer.Services;

public static class ThemeService
{
    private static readonly Dictionary<string, string> Dark = new()
    {
        ["T_Bg"] = "#101216", ["T_Card"] = "#1A1E25", ["T_CardHover"] = "#20252E", ["T_Faint"] = "#5A6270",
        ["T_Line"] = "#262B34", ["T_LineHover"] = "#36404D", ["T_Muted"] = "#8A93A3", ["T_Side"] = "#14171C",
        ["T_Soft"] = "#252A33", ["T_SoftHover"] = "#2F3540", ["T_Text"] = "#ECEEF2", ["T_Text2"] = "#C4CAD4"
    };

    private static readonly Dictionary<string, string> Light = new()
    {
        ["T_Bg"] = "#F3F5F8", ["T_Card"] = "#FFFFFF", ["T_CardHover"] = "#F0F3F8", ["T_Faint"] = "#8C94A3",
        ["T_Line"] = "#E1E5EB", ["T_LineHover"] = "#C9D0DB", ["T_Muted"] = "#5F6877", ["T_Side"] = "#FFFFFF",
        ["T_Soft"] = "#E8ECF2", ["T_SoftHover"] = "#DDE3EC", ["T_Text"] = "#14171C", ["T_Text2"] = "#3A414D"
    };

    public static void Apply(bool light)
    {
        foreach (var (key, hex) in light ? Light : Dark)
            Application.Current.Resources[key] = Brush(hex);
    }

    public static void ApplyAccent(Color color) =>
        Application.Current.Resources["Accent"] = new SolidColorBrush(color);

    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
}
