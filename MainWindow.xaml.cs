using System.IO;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KBOptimizer.Models;
using KBOptimizer.Services;

namespace KBOptimizer;

public partial class MainWindow : Window
{
    private static readonly string[] SwatchColors =
    {
        "#FFB900", "#F7630C", "#DA3B01", "#E74856", "#E81123", "#EA005E", "#E3008C", "#C239B3",
        "#8764B8", "#8E8CD8", "#0078D4", "#0099BC", "#00B7C3", "#00B294", "#10893E", "#7A7574"
    };

    private bool _syncing;

    public MainWindow()
    {
        InitializeComponent();
        BuildSwatches();
        SyncSettingsControls();
        Localize(this);
        SetStatus("ready");
    }

    protected override void OnClosed(EventArgs e)
    {
        AppSettings.Save();
        base.OnClosed(e);
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void OpenApps_Click(object sender, RoutedEventArgs e) => Tabs.SelectedItem = AppsTab;

    private void OpenNet_Click(object sender, RoutedEventArgs e) => Tabs.SelectedItem = NetTab;

    private async void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || !ReferenceEquals(e.OriginalSource, Tabs)) return;

        AppSettings.Save();
        if (ReferenceEquals(Tabs.SelectedItem, AppsTab) && AppList.ItemsSource is null)
            await RunBusy("loading", LoadAppsAsync);
    }

    private async void RefreshApps_Click(object sender, RoutedEventArgs e) =>
        await RunBusy("loading", LoadAppsAsync);

    private async Task LoadAppsAsync() =>
        AppList.ItemsSource = await Task.Run(UninstallService.Load);

    private async void CreateRestore_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("confirm_action"))) return;

        await RunBusy("restore_running", async () =>
        {
            try
            {
                await RestorePointService.CreateAsync("KB Restore");
                SetStatus("restore_ok");
            }
            catch (Exception ex) when (ex is System.Management.ManagementException or InvalidOperationException
                                          or UnauthorizedAccessException or COMException)
            {
                ShowError("restore_fail", ex.Message);
            }
        });
    }

    private async void Optimize_Click(object sender, RoutedEventArgs e)
    {
        var steps = OptimizationPlan.Build();

        await RunBusy("optimize_running", async () =>
        {
            var errors = new List<string>();
            var applied = 0;

            Progress.IsIndeterminate = false;
            Progress.Maximum = steps.Count;

            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                Progress.Value = i;

                if (!Confirm(Describe(step))) continue;

                SetStatus("optimize_step", Loc.T(step.TitleKey), i + 1, steps.Count);
                try
                {
                    var (code, output) = await PowerShellRunner.RunAsync(step.Script);
                    if (code == 0)
                        applied++;
                    else
                        errors.Add($"{Loc.T(step.TitleKey)}: {output}");
                }
                catch (Win32Exception ex)
                {
                    errors.Add($"{Loc.T(step.TitleKey)}: {ex.Message}");
                }
            }

            Progress.Value = steps.Count;
            SetStatus("optimize_done", applied, errors.Count);
            if (errors.Count > 0)
                ShowError("optimize_errors", string.Join(Environment.NewLine, errors));
        });
    }

    private async void CleanJunk_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("confirm_action"))) return;

        await RunBusy("junk_running", async () =>
        {
            var freed = await JunkCleaner.CleanAsync();
            SetStatus("junk_done", FormatSize(freed));
        });
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        var finished = false;

        await RunBusy("scan_running", async () =>
        {
            try
            {
                var code = await DefenderScanner.QuickScanAsync();
                finished = true;
                SetStatus(code switch { 0 => "scan_clean", 2 => "scan_threats", _ => "scan_fail" });
            }
            catch (Exception ex) when (ex is FileNotFoundException or Win32Exception or InvalidOperationException)
            {
                ShowError("scan_fail", ex.Message);
            }
        });

        if (finished) Progress.Value = Progress.Maximum;
    }

    private async void UninstallSelected_Click(object sender, RoutedEventArgs e)
    {
        var selected = AppList.SelectedItems.OfType<InstalledApp>().ToList();
        if (selected.Count == 0)
        {
            SetStatus("uninstall_none");
            return;
        }

        await RunBusy("uninstall_running", async () =>
        {
            foreach (var app in selected)
            {
                if (!Confirm(string.Format(Loc.T("uninstall_confirm"), app.Name))) continue;
                try
                {
                    await UninstallService.UninstallAsync(app);
                }
                catch (Win32Exception ex)
                {
                    ShowError("uninstall_fail", $"{app.Name}: {ex.Message}");
                }
            }

            await LoadAppsAsync();
        });
    }

    private async void RemoveBuiltIn_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm($"{Loc.T("bloat_confirm")}\n\n{Loc.T("confirm_action")}")) return;

        await RunBusy("bloat_running", async () =>
        {
            try
            {
                var (code, output) = await UninstallService.RemoveBuiltInAppsAsync();
                if (code == 0)
                    SetStatus("bloat_done");
                else
                    ShowError("bloat_fail", output);
            }
            catch (Win32Exception ex)
            {
                ShowError("bloat_fail", ex.Message);
            }
        });
    }

    private async void UltraBoost_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var mtu = SelectedMtu();
        if (mtu > 1500 && !Confirm(Loc.T("net_mtu_warn"))) return;

        var steps = new List<(string Key, Func<Task> Run)>
        {
            ("net_step_winsock", NetworkBoost.ResetWinsockAsync),
            ("net_step_ipv4", NetworkBoost.ResetIpv4Async),
            ("net_step_registry", NetworkBoost.ApplyRegistryTweaksAsync)
        };

        if (DnsBox.SelectedItem is DnsProvider provider)
            steps.Add(("net_step_dns", () => NetworkBoost.SetDnsAsync(provider)));

        steps.Add(("net_step_mtu", () => NetworkBoost.SetMtuAsync(mtu)));

        await RunBusy("net_running", () => RunSteps(steps, "net_done"));
    }

    private async void DnsBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || DnsBox.SelectedItem is not DnsProvider provider) return;

        if (!Confirm(Loc.T("net_confirm")))
        {
            _syncing = true;
            DnsBox.SelectedIndex = -1;
            _syncing = false;
            return;
        }

        var steps = new List<(string Key, Func<Task> Run)>
        {
            ("net_step_dns", () => NetworkBoost.SetDnsAsync(provider))
        };
        await RunBusy("net_running", () => RunSteps(steps, "net_dns_done"));
    }

    private async void RegistryTweaks_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var steps = new List<(string Key, Func<Task> Run)>
        {
            ("net_step_registry", NetworkBoost.ApplyRegistryTweaksAsync)
        };
        await RunBusy("net_running", () => RunSteps(steps, "net_done"));
    }

    private async void ResetStack_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var steps = new List<(string Key, Func<Task> Run)>
        {
            ("net_step_winsock", NetworkBoost.ResetWinsockAsync),
            ("net_step_ipv4", NetworkBoost.ResetIpv4Async)
        };
        await RunBusy("net_running", () => RunSteps(steps, "net_done"));
    }

    private async void ApplyMtu_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var mtu = SelectedMtu();
        if (mtu > 1500 && !Confirm(Loc.T("net_mtu_warn"))) return;

        var steps = new List<(string Key, Func<Task> Run)>
        {
            ("net_step_mtu", () => NetworkBoost.SetMtuAsync(mtu))
        };
        await RunBusy("net_running", () => RunSteps(steps, "net_mtu_done"));
    }

    private void Mtu_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        MtuWarning.Visibility = MtuJumbo.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private int SelectedMtu() => MtuJumbo.IsChecked == true ? 9000 : 1500;

    private async Task RunSteps(IReadOnlyList<(string Key, Func<Task> Run)> steps, string doneKey)
    {
        var errors = new List<string>();

        Progress.IsIndeterminate = false;
        Progress.Maximum = steps.Count;

        for (var i = 0; i < steps.Count; i++)
        {
            Progress.Value = i;
            SetStatus("optimize_step", Loc.T(steps[i].Key), i + 1, steps.Count);

            var error = await Attempt(steps[i].Run);
            if (error is not null)
                errors.Add($"{Loc.T(steps[i].Key)}: {error}");
        }

        Progress.Value = steps.Count;
        if (errors.Count == 0)
        {
            SetStatus(doneKey);
            return;
        }

        SetStatus("net_done_errors", errors.Count);
        ShowError("net_errors", string.Join(Environment.NewLine, errors));
    }

    private static async Task<string?> Attempt(Func<Task> step)
    {
        try
        {
            await step();
            return null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            return ex.Message;
        }
    }

    private void BuildSwatches()
    {
        var style = (Style)FindResource("SwatchButton");
        foreach (var hex in SwatchColors)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var swatch = new Button
            {
                Style = style,
                Background = new SolidColorBrush(color),
                Tag = color,
                ToolTip = hex
            };
            swatch.Click += Swatch_Click;
            Swatches.Children.Add(swatch);
        }
    }

    private void SyncSettingsControls()
    {
        _syncing = true;
        (AppSettings.Aggressive ? RiskAggressive : RiskSafe).IsChecked = true;
        RiskWarning.Visibility = AppSettings.Aggressive ? Visibility.Visible : Visibility.Collapsed;
        SysMainCheck.IsChecked = AppSettings.DisableSysMain;
        (AppSettings.Language == "en" ? LangEn : LangUk).IsChecked = true;
        MtuStandard.IsChecked = true;
        DnsBox.ItemsSource = NetworkBoost.Providers;
        _syncing = false;

        SetAccent(AppSettings.Accent);
    }

    private void SetAccent(Color color)
    {
        _syncing = true;
        SliderR.Value = color.R;
        SliderG.Value = color.G;
        SliderB.Value = color.B;
        HexBox.Text = AppSettings.ToHex(color);
        PreviewBox.Background = new SolidColorBrush(color);
        _syncing = false;

        AppSettings.Accent = color;
        App.ApplyAccent(color);
    }

    private void Swatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Color color }) SetAccent(color);
    }

    private void Slider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing) return;
        SetAccent(Color.FromRgb((byte)SliderR.Value, (byte)SliderG.Value, (byte)SliderB.Value));
    }

    private void HexBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        CommitHex();
        e.Handled = true;
    }

    private void HexBox_LostFocus(object sender, RoutedEventArgs e) => CommitHex();

    private void CommitHex()
    {
        var text = HexBox.Text.Trim();
        if (!text.StartsWith('#')) text = "#" + text;

        try
        {
            SetAccent((Color)ColorConverter.ConvertFromString(text));
        }
        catch (FormatException)
        {
            HexBox.Text = AppSettings.ToHex(AppSettings.Accent);
        }
    }

    private void Risk_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;

        var aggressive = ReferenceEquals(sender, RiskAggressive);
        if (aggressive && !Confirm(Loc.T("aggr_confirm")))
        {
            _syncing = true;
            RiskSafe.IsChecked = true;
            _syncing = false;
            return;
        }

        AppSettings.Aggressive = aggressive;
        RiskWarning.Visibility = aggressive ? Visibility.Visible : Visibility.Collapsed;
        AppSettings.Save();
    }

    private void SysMain_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        AppSettings.DisableSysMain = SysMainCheck.IsChecked == true;
        AppSettings.Save();
    }

    private void Language_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        AppSettings.Language = ReferenceEquals(sender, LangEn) ? "en" : "uk";
        AppSettings.Save();
        Localize(this);
        SetStatus("ready");
    }

    private async Task RunBusy(string statusKey, Func<Task> work)
    {
        SetBusy(true);
        SetStatus(statusKey);
        try
        {
            await work();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        Tabs.IsEnabled = !busy;
        Progress.IsIndeterminate = busy;
        if (!busy)
        {
            Progress.Maximum = 100;
            Progress.Value = 0;
        }
        Mouse.OverrideCursor = busy ? Cursors.Wait : null;
    }

    private void SetStatus(string key, params object[] args) =>
        StatusText.Text = args.Length == 0 ? Loc.T(key) : string.Format(Loc.T(key), args);

    private bool Confirm(string message) =>
        MessageBox.Show(this, message, Loc.T("confirm_title"), MessageBoxButton.YesNo, MessageBoxImage.Warning)
        == MessageBoxResult.Yes;

    private void ShowError(string key, string details)
    {
        SetStatus(key);
        MessageBox.Show(this, $"{Loc.T(key)}\n\n{details}", Loc.T("error_title"),
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private static string Describe(OptimizationStep step) =>
        step.WarningKey is null
            ? $"{Loc.T(step.TitleKey)}\n\n{Loc.T("confirm_action")}"
            : $"{Loc.T(step.TitleKey)}\n\n{Loc.T(step.WarningKey)}\n\n{Loc.T("confirm_action")}";

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:0.#} {units[unit]}";
    }

    private static void Localize(DependencyObject node)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is not DependencyObject element) continue;

            if (element is FrameworkElement { Tag: string key })
            {
                var text = Loc.T(key);
                switch (element)
                {
                    case TextBlock block:
                        block.Text = text;
                        break;
                    case HeaderedContentControl tab:
                        tab.Header = text;
                        break;
                    case ContentControl control:
                        control.Content = text;
                        break;
                }
            }

            Localize(element);
        }
    }
}
