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
using KBOptimizer.ViewModels;

namespace KBOptimizer;

public partial class MainWindow : Window
{
    private const int MaxLogLines = 1500;

    // Page indexes = the Tag of the sidebar buttons in MainWindow.xaml
    private const int PageHomeIndex = 0;
    private const int PageAppsIndex = 1;
    private const int PageNetIndex = 2;
    private const int PageSettingsIndex = 3;
    private const int PageSystemIndex = 4;
    private const int PageGameIndex = 5;

    private static readonly string[] SwatchColors =
    {
        "#FFB900", "#F7630C", "#DA3B01", "#E74856", "#E81123", "#EA005E", "#E3008C", "#C239B3",
        "#8764B8", "#8E8CD8", "#0078D4", "#0099BC", "#00B7C3", "#00B294", "#10893E", "#7A7574"
    };

    private readonly ObservableCollection<LogEntry> _log = new();
    private readonly UiText _ui = new();
    private readonly Button[] _navButtons;
    private readonly FrameworkElement[] _pages;

    private bool _syncing;
    private bool _busy;
    private SystemSnapshot? _snapshot;
    private int _score;
    private DiskDetails? _diskDetails;

    public MainWindow()
    {
        InitializeComponent();

        DataContext = _ui;

        _navButtons = new[] { NavHome, NavApps, NavNet, NavSettings, NavSystem, NavGame };
        _pages = new FrameworkElement[] { PageHome, PageApps, PageNet, PageSettings, PageSystem, PageGame };

        LogList.ItemsSource = _log;
        _log.CollectionChanged += (_, _) =>
            LogPlaceholder.Visibility = _log.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var box in GameBoxes()) box.IsChecked = true;

        BuildSwatches();
        SyncSettingsControls();
        ShowPage(PageHomeIndex);
        UpdateThemeButton();
        UpdateGameUi();
        ShowChips(null);
        SetStatus("ready");

        Loaded += async (_, _) => await LoadSystemAsync();
    }

    protected override void OnClosed(EventArgs e)
    {
        AppSettings.Save();
        base.OnClosed(e);
    }

    // ───────────────────────── navigation ─────────────────────────

    private async void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !int.TryParse(tag, out var index)) return;

        ShowPage(index);

        if (index == PageAppsIndex && AppList.ItemsSource is null)
            await RunBusy("loading", LoadAppsAsync, showLog: false);
    }

    private void OpenGameBoost_Click(object sender, RoutedEventArgs e) => ShowPage(PageGameIndex);

    private void ShowPage(int index)
    {
        for (var i = 0; i < _pages.Length; i++)
            _pages[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;

        foreach (var button in _navButtons)
        {
            var active = button.Tag is string tag && tag == index.ToString();
            if (active)
            {
                button.SetResourceReference(BackgroundProperty, "Accent");
                button.Foreground = Brushes.White;
            }
            else
            {
                button.ClearValue(BackgroundProperty);
                button.ClearValue(ForegroundProperty);
            }
        }
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        AppSettings.Light = !AppSettings.Light;
        ThemeService.Apply(AppSettings.Light);
        AppSettings.Save();
        UpdateThemeButton();
    }

    private void UpdateThemeButton() =>
        ThemeButton.Content = Loc.T(AppSettings.Light ? "theme_dark" : "theme_light");

    // ───────────────────────── system page ─────────────────────────

    private async Task LoadSystemAsync()
    {
        var disks = await Task.Run(SystemInfoService.GetDisks);
        DiskBox.ItemsSource = disks;

        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\');
        DiskBox.SelectedItem =
            disks.FirstOrDefault(d => string.Equals(d.Name, systemRoot, StringComparison.OrdinalIgnoreCase))
            ?? disks.FirstOrDefault();

        _snapshot = await SystemInfoService.ReadAsync();
        _score = _snapshot.Score;
        ApplySnapshot();
    }

    private void ApplySnapshot()
    {
        if (_snapshot is not { } s) return;

        var uptime = $"{(int)s.Uptime.TotalDays} {Loc.T("unit_day")} {s.Uptime.Hours} {Loc.T("unit_hour")} {s.Uptime.Minutes} {Loc.T("unit_min")}";

        SpecList.ItemsSource = new[]
        {
            new SpecItem(Loc.T("spec_os"), s.Os),
            new SpecItem(Loc.T("spec_cpu"), s.Cpu),
            new SpecItem(Loc.T("spec_ram"), s.RamBytes > 0 ? Fmt.Size(s.RamBytes) : "—"),
            new SpecItem(Loc.T("spec_gpu"), s.Gpu),
            new SpecItem(Loc.T("spec_board"), s.Board),
            new SpecItem(Loc.T("spec_uptime"), uptime)
        };

        SetScore(_score);
    }

    private async Task RefreshScoreAsync()
    {
        if (_snapshot is null) return;
        _score = await SystemInfoService.ScoreAsync();
        SetScore(_score);
    }

    private void SetScore(int score)
    {
        ScoreText.Text = $"{score}%";
        ScoreArc.Data = BuildArc(score);
        ScoreLabel.Text = Loc.T(score >= 85 ? "score_great" : score >= 60 ? "score_good" : "score_poor");
    }

    /// <summary>Arc for the 130×130 ring (centre 65,65 · radius 60), starting at 12 o'clock.</summary>
    private static Geometry? BuildArc(int percent)
    {
        if (percent <= 0) return null;

        const double centre = 65, radius = 60;
        var angle = Math.Min(percent, 99.99) / 100 * 360;
        var radians = (angle - 90) * Math.PI / 180;
        var end = new Point(centre + radius * Math.Cos(radians), centre + radius * Math.Sin(radians));

        var figure = new PathFigure { StartPoint = new Point(centre, centre - radius), IsClosed = false };
        figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, angle > 180, SweepDirection.Clockwise, true));

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    private async void DiskBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DiskBox.SelectedItem is not DiskItem disk) return;

        ShowDisk(disk);
        var details = await Task.Run(() => SystemInfoService.DescribeDisk(disk.Name));
        if (!ReferenceEquals(DiskBox.SelectedItem, disk)) return;

        _diskDetails = details;
        ShowChips(details);
    }

    private void ShowDisk(DiskItem disk)
    {
        DiskUsed.Text = string.Format(Loc.T("disk_used"), Fmt.Size(disk.Used));
        DiskFree.Text = string.Format(Loc.T("disk_free"), Fmt.Size(disk.Free), Fmt.Size(disk.Total));
        DiskBar.Value = disk.Percent;
    }

    private void ShowChips(DiskDetails? details)
    {
        if (details is null)
        {
            OptChip.Visibility = Visibility.Collapsed;
            HealthChip.Visibility = Visibility.Collapsed;
            return;
        }

        SetChip(OptChip, OptText, string.Format(Loc.T("disk_type"), details.Media), Color.FromRgb(0x5B, 0x8C, 0xFF));

        var healthColor = details.Health switch
        {
            "ok" => Color.FromRgb(0x3F, 0xB9, 0x50),
            "warn" => Color.FromRgb(0xE5, 0xA2, 0x3A),
            "bad" => Color.FromRgb(0xF8, 0x51, 0x49),
            _ => Color.FromRgb(0x8A, 0x93, 0xA3)
        };
        SetChip(HealthChip, HealthText, string.Format(Loc.T("disk_health"), Loc.T("health_" + details.Health)), healthColor);
    }

    private static void SetChip(Border chip, TextBlock label, string text, Color color)
    {
        chip.Visibility = Visibility.Visible;
        chip.Background = new SolidColorBrush(Color.FromArgb(0x33, color.R, color.G, color.B));
        label.Foreground = new SolidColorBrush(color);
        label.Text = text;
    }

    // ───────────────────────── game boost ─────────────────────────

    private IEnumerable<CheckBox> GameBoxes() =>
        new[] { GmPower, GmBg, GmGpu, GmCpu, GmNet, GmRam, GmNotify, GmVisual };

    private void UpdateGameUi()
    {
        var active = GameBoost.IsActive;
        GameState.Text = Loc.T(active ? "game_on" : "game_off");
        GameButtonText.Text = Loc.T(active ? "game_stop" : "game_start");
        foreach (var box in GameBoxes()) box.IsEnabled = !active;
    }

    private async void GameBoost_Click(object sender, RoutedEventArgs e)
    {
        if (GameBoost.IsActive)
        {
            await RunBusy("game_restoring", async () =>
            {
                AddLog(LogLevel.Header, Loc.T("log_game_off_header"));
                var failed = await GameBoost.DisableAsync(AddLog);
                if (failed == 0)
                {
                    AddLog(LogLevel.Success, Loc.T("game_restored"));
                    SetStatus("game_restored");
                }
                else
                {
                    AddLog(LogLevel.Warning, string.Format(Loc.T("game_done_errors"), failed));
                    SetStatus("game_done_errors", failed);
                }
            }, showLog: false);

            UpdateGameUi();
            return;
        }

        var options = new GameOptions(
            GmPower.IsChecked == true, GmBg.IsChecked == true, GmGpu.IsChecked == true, GmCpu.IsChecked == true,
            GmNet.IsChecked == true, GmRam.IsChecked == true, GmNotify.IsChecked == true, GmVisual.IsChecked == true);

        if (!options.Any)
        {
            SetStatus("game_nothing");
            return;
        }

        if (!Confirm(Loc.T("confirm_action"))) return;

        await RunBusy("game_running", async () =>
        {
            AddLog(LogLevel.Header, Loc.T("log_game_header"));

            var failed = 0;
            try
            {
                failed = await GameBoost.EnableAsync(options, AddLog);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed = 1;
                AddLog(LogLevel.Error, string.Format(Loc.T("log_step_failed"), ex.Message));
            }

            if (failed == 0)
            {
                AddLog(LogLevel.Success, Loc.T("game_done"));
                SetStatus("game_done");
            }
            else
            {
                AddLog(LogLevel.Warning, string.Format(Loc.T("game_done_errors"), failed));
                SetStatus("game_done_errors", failed);
            }
        }, showLog: false);

        UpdateGameUi();
    }

    // ───────────────────────── home actions ─────────────────────────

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

        await RefreshScoreAsync();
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

        await RefreshScoreAsync();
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

        await RefreshScoreAsync();
    }

    private async Task<int> RunPlanAsync(IReadOnlyList<OptimizationStep> steps) =>
        (await OptimizerActions.RunOptimizationAsync(steps, AddLog)).Failed;

    private void ClearLog_Click(object sender, RoutedEventArgs e) => _log.Clear();

    // ───────────────────────── apps ─────────────────────────

    private async void RefreshApps_Click(object sender, RoutedEventArgs e) =>
        await RunBusy("loading", LoadAppsAsync, showLog: false);

    private async Task LoadAppsAsync() =>
        AppList.ItemsSource = await Task.Run(UninstallService.Load);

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
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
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

    // ───────────────────────── network ─────────────────────────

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

    private Task RunNetworkAsync(IReadOnlyList<NetStep> steps, string doneKey) =>
        RunBusy("net_running", async () =>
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

    // ───────────────────────── settings ─────────────────────────

    private void BuildSwatches()
    {
        var style = (Style)FindResource("Swatch");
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
        RefreshTexts();
    }

    /// <summary>Re-translates everything that is set from code (the rest updates through UiText bindings).</summary>
    private void RefreshTexts()
    {
        _ui.RaiseAll();
        UpdateThemeButton();
        UpdateGameUi();
        ApplySnapshot();

        if (DiskBox.SelectedItem is DiskItem disk) ShowDisk(disk);
        if (_diskDetails is not null) ShowChips(_diskDetails);

        if (!_busy) SetStatus("ready");
    }

    // ───────────────────────── shared helpers ─────────────────────────

    private async Task RunBusy(string statusKey, Func<Task> work, bool showLog = true)
    {
        if (_busy) return;

        _busy = true;
        SetBusy(true);
        SetStatus(statusKey);
        if (showLog) ShowPage(PageHomeIndex);

        try
        {
            await work();
        }
        finally
        {
            SetBusy(false);
            _busy = false;
        }
    }

    private void SetBusy(bool busy)
    {
        NavPanel.IsEnabled = !busy;
        HomeActions.IsEnabled = !busy;
        PageSystem.IsEnabled = !busy;
        PageGame.IsEnabled = !busy;
        PageApps.IsEnabled = !busy;
        PageNet.IsEnabled = !busy;
        PageSettings.IsEnabled = !busy;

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
}
