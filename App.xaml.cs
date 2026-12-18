using System.Windows;
using System.Windows.Media;
using KBOptimizer.Services;

namespace KBOptimizer;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "KB OPTIMIZING", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        AppSettings.Load();
        ApplyAccent(AppSettings.Accent);
        new MainWindow().Show();
    }

    public static void ApplyAccent(Color color)
    {
        var luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
        Current.Resources["AccentBrush"] = new SolidColorBrush(color);
        Current.Resources["AccentContrastBrush"] = luminance > 0.6 ? Brushes.Black : Brushes.White;
    }
}
