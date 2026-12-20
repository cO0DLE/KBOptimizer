using System.IO;
using System.Configuration;
using System.Windows.Media;

namespace KBOptimizer.Services;

public static class AppSettings
{
    private const string AccentKey = "AccentColor";
    private const string LanguageKey = "Language";
    private const string RiskKey = "RiskMode";
    private const string SysMainKey = "DisableSysMain";
    private const string ThemeKey = "Theme";

    public static Color Accent { get; set; } = Color.FromRgb(0x00, 0x78, 0xD4);
    public static string Language { get; set; } = "uk";
    public static bool Aggressive { get; set; }
    public static bool DisableSysMain { get; set; }
    public static bool Light { get; set; }

    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    public static void Load()
    {
        Accent = ParseColor(ConfigurationManager.AppSettings[AccentKey], Accent);
        Language = ConfigurationManager.AppSettings[LanguageKey] == "en" ? "en" : "uk";
        Aggressive = ConfigurationManager.AppSettings[RiskKey] == "Aggressive";
        DisableSysMain = ConfigurationManager.AppSettings[SysMainKey] == "true";
        Light = ConfigurationManager.AppSettings[ThemeKey] == "Light";
    }

    public static void Save()
    {
        try
        {
            var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            Write(config, AccentKey, ToHex(Accent));
            Write(config, LanguageKey, Language);
            Write(config, RiskKey, Aggressive ? "Aggressive" : "Safe");
            Write(config, SysMainKey, DisableSysMain ? "true" : "false");
            Write(config, ThemeKey, Light ? "Light" : "Dark");
            config.Save(ConfigurationSaveMode.Modified);
            ConfigurationManager.RefreshSection("appSettings");
        }
        catch (Exception ex) when (ex is ConfigurationErrorsException or UnauthorizedAccessException or IOException)
        {
        }
    }

    private static void Write(Configuration config, string key, string value)
    {
        var entry = config.AppSettings.Settings[key];
        if (entry is null)
            config.AppSettings.Settings.Add(key, value);
        else
            entry.Value = value;
    }

    private static Color ParseColor(string? text, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        try
        {
            return (Color)ColorConverter.ConvertFromString(text);
        }
        catch (FormatException)
        {
            return fallback;
        }
    }
}
