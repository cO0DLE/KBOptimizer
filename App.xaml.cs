using System.Windows;
using System.Windows.Media;
using KBOptimizer.Services;

namespace KBOptimizer;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        AppSettings.Load();
        ThemeService.Apply(AppSettings.Light);
        ApplyAccent(AppSettings.Accent);
        base.OnStartup(e);
    }

    public static void ApplyAccent(Color color) => ThemeService.ApplyAccent(color);
}
