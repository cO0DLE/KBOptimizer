using System.ComponentModel;
using KBOptimizer.Services;

namespace KBOptimizer.ViewModels;

/// <summary>DataContext of the main window: every localized caption the XAML binds to.</summary>
public sealed class UiText : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Re-reads every caption (call after the language changes).</summary>
    public void RaiseAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

    public string NavHome => Loc.T("tab_home");
    public string NavSystem => Loc.T("nav_system");
    public string NavApps => Loc.T("tab_apps");
    public string NavNet => Loc.T("tab_net");
    public string NavSettings => Loc.T("tab_settings");
    public string Ready => Loc.T("ready");
    public string SysTitle => Loc.T("sys_title");
    public string Score => Loc.T("score");
    public string ScoreD => Loc.T("score_d");
    public string Optimize => Loc.T("home_optimize");
    public string Disk => Loc.T("disk");
    public string Specs => Loc.T("specs");
    public string GameSub => Loc.T("game_sub");
    public string GameHint => Loc.T("game_hint");
    public string GameWhat => Loc.T("game_what");
    public string GmPower => Loc.T("gm_power");
    public string GmBg => Loc.T("gm_bg");
    public string GmGpu => Loc.T("gm_gpu");
    public string GmCpu => Loc.T("gm_cpu");
    public string GmNet => Loc.T("gm_net");
    public string GmRam => Loc.T("gm_ram");
    public string GmNotify => Loc.T("gm_notify");
    public string GmVisual => Loc.T("gm_visual");
    public string HomeTitle => Loc.T("home_title");
    public string HomeSub => Loc.T("home_sub");
    public string GameD => Loc.T("home_game_d");
    public string Restore => Loc.T("home_restore");
    public string RestoreD => Loc.T("home_restore_d");
    public string OptimizeD => Loc.T("home_optimize_d");
    public string Junk => Loc.T("home_junk");
    public string JunkD => Loc.T("home_junk_d");
    public string Scan => Loc.T("home_scan");
    public string ScanD => Loc.T("home_scan_d");
    public string Ultra => Loc.T("home_ultra");
    public string UltraD => Loc.T("home_ultra_d");
    public string LogTitle => Loc.T("log_title");
    public string LogClear => Loc.T("log_clear");
    public string LogEmpty => Loc.T("log_empty");
    public string AppsTitle => Loc.T("uninstall_title");
    public string Refresh => Loc.T("refresh");
    public string UninstallSel => Loc.T("uninstall_selected");
    public string UninstallBloat => Loc.T("uninstall_bloat");
    public string NetTitle => Loc.T("net_title");
    public string Boost => Loc.T("net_ultra");
    public string BoostD => Loc.T("net_ultra_d");
    public string Mtu => Loc.T("net_mtu");
    public string MtuStd => Loc.T("net_mtu_std");
    public string MtuJumbo => Loc.T("net_mtu_jumbo");
    public string MtuWarn => Loc.T("net_mtu_warn");
    public string Apply => Loc.T("net_apply_mtu");
    public string Tools => Loc.T("net_tools");
    public string Registry => Loc.T("net_registry");
    public string Winsock => Loc.T("net_winsock");
    public string SettingsTitle => Loc.T("settings_title");
    public string Accent => Loc.T("accent");
    public string Language => Loc.T("language");
    public string Risk => Loc.T("risk");
    public string RiskSafe => Loc.T("risk_safe");
    public string RiskAggr => Loc.T("risk_aggr");
    public string RiskWarn => Loc.T("risk_warn");
    public string SysMain => Loc.T("sysmain");
    public string SysMainNote => Loc.T("sysmain_note");
}
