using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using KBOptimizer.Models;
using KBOptimizer.Services;

namespace KBOptimizer;

public partial class MainWindow : Window
{
    private const int MaxLogLines = 1500;

    private static readonly string[] SwatchColors =
    {
        "#FFB900", "#F7630C", "#DA3B01", "#E74856", "#E81123", "#EA005E", "#E3008C", "#C239B3",
        "#8764B8", "#8E8CD8", "#0078D4", "#0099BC", "#00B7C3", "#00B294", "#10893E", "#7A7574"
    };

    private readonly ObservableCollection<LogEntry> _log = new();
    private bool _syncing;

    public MainWindow()
    {
        InitializeComponent();

        LogList.ItemsSource = _log;
        _log.CollectionChanged += (_, _) =>
            LogPlaceholder.Visibility = _log.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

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

    private void ClearLog_Click(object sender, RoutedEventArgs e) => _log.Clear();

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
            AddLog(LogLevel.Header, Loc.T("log_restore_header"));
            var failed = await OptimizerActions.CreateRestorePointAsync("KB Restore", AddLog);
            SetStatus(failed == 0 ? "restore_ok" : "restore_fail");
        });
    }

    private async void Optimize_Click(object sender, RoutedEventArgs e)
    {
        var steps = OptimizationPlan.Build();

        await RunBusy("optimize_running", async () =>
        {
            AddLog(LogLevel.Header, Loc.T("log_optimize_header"));

            Progress.IsIndeterminate = false;
            Progress.Maximum = steps.Count;

            var outcome = await OptimizerActions.RunOptimizationAsync(
                steps,
                AddLog,
                confirm: step => Confirm(Describe(step)),
                onStep: (index, total, step) =>
                {
                    Progress.Value = index;
                    SetStatus("optimize_step", Loc.T(step.TitleKey), index + 1, total);
                });

            Progress.Value = steps.Count;
            SetStatus("optimize_done", outcome.Applied, outcome.Failed);
        });
    }

    private async void CleanJunk_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("confirm_action"))) return;

        await RunBusy("junk_running", async () =>
        {
            AddLog(LogLevel.Header, Loc.T("log_junk_header"));
            var result = await OptimizerActions.CleanJunkAsync(AddLog);
            SetStatus("junk_done", Fmt.Size(result.Bytes));
        });
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        await RunBusy("scan_running", async () =>
        {
            AddLog(LogLevel.Header, Loc.T("log_scan_header"));
            var code = await OptimizerActions.ScanAsync(AddLog);
            SetStatus(code switch { 0 => "scan_clean", 2 => "scan_threats", _ => "scan_fail" });
        });
    }

    private async void Ultra_Click(object sender, RoutedEventArgs e)
    {
        var provider = DnsBox.SelectedItem as DnsProvider ?? NetworkBoost.Providers[1];
        if (!Confirm(string.Format(Loc.T("ultra_confirm"), provider.Name))) return;

        var plan = new List<(string TitleKey, Func<Task<int>> Run)>
        {
            ("ultra_step_restore", () => OptimizerActions.CreateRestorePointAsync("KB Ultra Restore", AddLog)),
            ("ultra_step_junk", async () =>
            {
                await OptimizerActions.CleanJunkAsync(AddLog);
                return 0;
            }),
            ("ultra_step_visual", () => RunPlanAsync(new[] { OptimizationPlan.VisualEffectsStep() })),
            ("ultra_step_background", () => RunPlanAsync(OptimizationPlan.BuildBackground())),
            ("ultra_step_network", () => OptimizerActions.RunNetworkAsync(NetworkBoost.BuildOptimizeSteps(provider), AddLog)),
            ("ultra_step_scan", async () =>
            {
                var code = await OptimizerActions.ScanAsync(AddLog);
                return code is 0 or 2 ? 0 : 1;
            })
        };

        await RunBusy("ultra_running", async () =>
        {
            var clock = Stopwatch.StartNew();
            var failed = 0;

            Progress.IsIndeterminate = false;
            Progress.Maximum = plan.Count;

            for (var i = 0; i < plan.Count; i++)
            {
                Progress.Value = i;

                var title = string.Format(Loc.T("ultra_step"), i + 1, plan.Count, Loc.T(plan[i].TitleKey));
                SetStatus("optimize_step", Loc.T(plan[i].TitleKey), i + 1, plan.Count);
                AddLog(LogLevel.Header, title);

                var stepFailed = 0;
                try
                {
                    stepFailed = await plan[i].Run();
                }
                catch (Exception ex) when (ex is IOException or Win32Exception
                                              or InvalidOperationException or UnauthorizedAccessException)
                {
                    stepFailed = 1;
                    AddLog(LogLevel.Error, string.Format(Loc.T("log_step_failed"), ex.Message));
                }

                failed += stepFailed;

                if (i == 0 && stepFailed > 0 && !Confirm(Loc.T("ultra_no_restore")))
                {
                    AddLog(LogLevel.Warning, Loc.T("ultra_aborted"));
                    SetStatus("ultra_aborted");
                    return;
                }
            }

            clock.Stop();
            Progress.Value = plan.Count;

            var elapsed = Fmt.Duration(clock.Elapsed);
            AddLog(failed == 0 ? LogLevel.Success : LogLevel.Warning,
                string.Format(Loc.T("ultra_done"), elapsed, failed));
            AddLog(LogLevel.Info, Loc.T("ultra_restart"));
            SetStatus("ultra_done", elapsed, failed);
        });
    }

    private async Task<int> RunPlanAsync(IReadOnlyList<OptimizationStep> steps) =>
        (await OptimizerActions.RunOptimizationAsync(steps, AddLog)).Failed;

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
            AddLog(LogLevel.Header, Loc.T("log_uninstall_header"));

            foreach (var app in selected)
            {
                if (!Confirm(string.Format(Loc.T("uninstall_confirm"), app.Name))) continue;
                try
                {
                    await UninstallService.UninstallAsync(app);
                    AddLog(LogLevel.Success, string.Format(Loc.T("log_uninstall_done"), app.Name));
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
            AddLog(LogLevel.Header, Loc.T("log_bloat_header"));
            try
            {
                var (code, output) = await UninstallService.RemoveBuiltInAppsAsync();
                if (code == 0)
                {
                    AddLog(LogLevel.Success, Loc.T("log_bloat_done"));
                    SetStatus("bloat_done");
                }
                else
                {
                    ShowError("bloat_fail", output);
                }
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

        var steps = new List<NetStep>
        {
            new("net_step_winsock", NetworkBoost.ResetWinsockAsync),
            new("net_step_ipv4", NetworkBoost.ResetIpv4Async),
            new("net_step_registry", NetworkBoost.ApplyRegistryTweaksAsync)
        };

        if (DnsBox.SelectedItem is DnsProvider provider)
            steps.Add(new NetStep("net_step_dns", () => NetworkBoost.SetDnsAsync(provider)));

        steps.Add(new NetStep("net_step_mtu", () => NetworkBoost.SetMtuAsync(mtu)));

        await RunNetworkAsync(steps, "net_done");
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

        var steps = new List<NetStep>
        {
            new("net_step_dns", () => NetworkBoost.SetDnsAsync(provider))
        };
        await RunNetworkAsync(steps, "net_dns_done");
    }

    private async void RegistryTweaks_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var steps = new List<NetStep>
        {
            new("net_step_registry", NetworkBoost.ApplyRegistryTweaksAsync)
        };
        await RunNetworkAsync(steps, "net_done");
    }

    private async void ResetStack_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var steps = new List<NetStep>
        {
            new("net_step_winsock", NetworkBoost.ResetWinsockAsync),
            new("net_step_ipv4", NetworkBoost.ResetIpv4Async)
        };
        await RunNetworkAsync(steps, "net_done");
    }

    private async void ApplyMtu_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm(Loc.T("net_confirm"))) return;

        var mtu = SelectedMtu();
        if (mtu > 1500 && !Confirm(Loc.T("net_mtu_warn"))) return;

        var steps = new List<NetStep>
        {
            new("net_step_mtu", () => NetworkBoost.SetMtuAsync(mtu))
        };
        await RunNetworkAsync(steps, "net_mtu_done");
    }

    private void Mtu_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        MtuWarning.Visibility = MtuJumbo.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private int SelectedMtu() => MtuJumbo.IsChecked == true ? 9000 : 1500;

    private async Task RunNetworkAsync(IReadOnlyList<NetStep> steps, string doneKey)
    {
        Tabs.SelectedItem = HomeTab;

        await RunBusy("net_running", async () =>
        {
            AddLog(LogLevel.Header, Loc.T("log_net_header"));

            Progress.IsIndeterminate = false;
            Progress.Maximum = steps.Count;

            var errors = await OptimizerActions.RunNetworkAsync(steps, AddLog, (index, total, titleKey) =>
            {
                Progress.Value = index;
                SetStatus("optimize_step", Loc.T(titleKey), index + 1, total);
            });

            Progress.Value = steps.Count;
            if (errors == 0)
                SetStatus(doneKey);
            else
                SetStatus("net_done_errors", errors);
        });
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
        LeftPanel.IsEnabled = !busy;
        RightPanel.IsEnabled = !busy;
        AppsTab.IsEnabled = !busy;
        NetTab.IsEnabled = !busy;
        SettingsTab.IsEnabled = !busy;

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

    private void AddLog(LogLevel level, string text)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(() => AddLog(level, text));
            return;
        }

        _log.Add(new LogEntry(DateTime.Now, level, text));
        while (_log.Count > MaxLogLines)
            _log.RemoveAt(0);

        Dispatcher.InvokeAsync(LogScroll.ScrollToEnd, DispatcherPriority.Background);
    }

    private bool Confirm(string message) =>
        MessageBox.Show(this, message, Loc.T("confirm_title"), MessageBoxButton.YesNo, MessageBoxImage.Warning)
        == MessageBoxResult.Yes;

    private void ShowError(string key, string details)
    {
        SetStatus(key);
        AddLog(LogLevel.Error, Loc.T(key));
        AddLog(LogLevel.Detail, string.Format(Loc.T("log_error_detail"), details));
        MessageBox.Show(this, $"{Loc.T(key)}\n\n{details}", Loc.T("error_title"),
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private static string Describe(OptimizationStep step) =>
        step.WarningKey is null
            ? $"{Loc.T(step.TitleKey)}\n\n{Loc.T("confirm_action")}"
            : $"{Loc.T(step.TitleKey)}\n\n{Loc.T(step.WarningKey)}\n\n{Loc.T("confirm_action")}";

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
