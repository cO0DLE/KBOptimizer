using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace KBOptimizer.Services;

public sealed record GameOptions(
    bool Power, bool Background, bool Gpu, bool Cpu, bool Network, bool Ram, bool Notify, bool Visual)
{
    public bool Any => Power || Background || Gpu || Cpu || Network || Ram || Notify || Visual;
}

/// <summary>
/// Reversible gaming mode. Every changed registry value, the previous power plan and every stopped
/// service are recorded in %LocalAppData%\KBOptimizer\gameboost.json, so "Turn off" (even after the
/// app was restarted) puts everything back exactly as it was.
/// </summary>
public static class GameBoost
{
    private const string HighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    private const string Profile = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    private const string GamesTask = Profile + @"\Tasks\Games";
    private static readonly string[] BackgroundServices = { "WSearch", "wuauserv", "BITS", "DoSvc" };
    private static readonly Regex GuidPattern = new("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

    private static readonly string StatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KBOptimizer", "gameboost.json");

    private sealed class RegBackup
    {
        public string Hive { get; set; } = "";
        public string Key { get; set; } = "";
        public string Name { get; set; } = "";
        public string Kind { get; set; } = "";
        public string? Old { get; set; }
    }

    private sealed class State
    {
        public string? PowerScheme { get; set; }
        public string? CreatedScheme { get; set; }
        public List<RegBackup> Registry { get; set; } = new();
        public List<string> Services { get; set; } = new();
    }

    public static bool IsActive => File.Exists(StatePath);

    // ───────────────────────── enable ─────────────────────────

    public static async Task<int> EnableAsync(GameOptions options, LogSink log)
    {
        var state = new State();
        var failed = 0;

        if (options.Power) failed += await ApplyPowerAsync(state, log);
        if (options.Background) failed += await StopServicesAsync(state, log);

        if (options.Gpu)
        {
            failed += Set(state, log, RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 0);
            failed += Set(state, log, RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
            failed += Set(state, log, RegistryHive.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
            failed += Set(state, log, RegistryHive.LocalMachine, GamesTask, "GPU Priority", 8);
        }

        if (options.Cpu)
        {
            failed += Set(state, log, RegistryHive.LocalMachine, Profile, "SystemResponsiveness", 0);
            failed += Set(state, log, RegistryHive.LocalMachine, GamesTask, "Priority", 6);
            failed += Set(state, log, RegistryHive.LocalMachine, GamesTask, "Scheduling Category", "High");
            failed += Set(state, log, RegistryHive.LocalMachine, GamesTask, "SFIO Priority", "High");
        }

        if (options.Network)
        {
            // 0xFFFFFFFF disables network throttling; a DWORD is stored as a signed int, so it is -1 here.
            failed += Set(state, log, RegistryHive.LocalMachine, Profile, "NetworkThrottlingIndex", -1);
            var flush = await RunAsync("ipconfig.exe", "/flushdns");
            if (flush.Code == 0) log(LogLevel.Detail, Loc.T("gb_flush"));
        }

        if (options.Notify)
            failed += Set(state, log, RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", 0);

        if (options.Visual)
        {
            failed += Set(state, log, RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2);
            failed += Set(state, log, RegistryHive.CurrentUser, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0");
        }

        if (options.Ram) await TrimMemoryAsync(log);

        Save(state);
        return failed;
    }

    // ───────────────────────── disable ─────────────────────────

    public static async Task<int> DisableAsync(LogSink log)
    {
        var state = Load();
        if (state is null) return 0;

        var failed = 0;

        for (var i = state.Registry.Count - 1; i >= 0; i--)
            failed += Restore(state.Registry[i], log);

        if (state.PowerScheme is not null)
        {
            var result = await RunAsync("powercfg.exe", $"/setactive {state.PowerScheme}");
            if (result.Code == 0)
                log(LogLevel.Detail, Loc.T("gb_restore_power"));
            else
                failed++;

            if (state.CreatedScheme is not null && state.CreatedScheme != state.PowerScheme)
                await RunAsync("powercfg.exe", $"/delete {state.CreatedScheme}");
        }

        if (state.Services.Count > 0)
            failed += await StartServicesAsync(state.Services, log);

        if (failed == 0 && File.Exists(StatePath))
            File.Delete(StatePath);

        return failed;
    }

    // ───────────────────────── power plan ─────────────────────────

    private static async Task<int> ApplyPowerAsync(State state, LogSink log)
    {
        var current = await RunAsync("powercfg.exe", "/getactivescheme");
        var previous = GuidPattern.Match(current.Output);
        if (previous.Success) state.PowerScheme = previous.Value;

        var apply = await RunAsync("powercfg.exe", $"/setactive {HighPerformance}");
        if (apply.Code != 0)
        {
            // High performance is hidden on some PCs: create it from the template and activate that copy.
            var copy = await RunAsync("powercfg.exe", $"/duplicatescheme {HighPerformance}");
            var created = GuidPattern.Match(copy.Output);
            if (copy.Code != 0 || !created.Success)
            {
                log(LogLevel.Error, Loc.T("gb_power_fail"));
                return 1;
            }

            state.CreatedScheme = created.Value;
            apply = await RunAsync("powercfg.exe", $"/setactive {created.Value}");
            if (apply.Code != 0)
            {
                log(LogLevel.Error, Loc.T("gb_power_fail"));
                return 1;
            }
        }

        log(LogLevel.Detail, string.Format(Loc.T("gb_power"), previous.Success ? previous.Value : "?"));
        return 0;
    }

    // ───────────────────────── services ─────────────────────────

    private static async Task<int> StopServicesAsync(State state, LogSink log)
    {
        var names = string.Join(", ", BackgroundServices.Select(name => $"'{name}'"));
        var script = "$names = @(" + names + ")\n" + """
            foreach ($name in $names) {
                try {
                    $svc = Get-Service -Name $name -ErrorAction Stop
                    if ($svc.Status -eq 'Running') {
                        Stop-Service -Name $name -Force -ErrorAction Stop
                        Write-Output "##GSTOP|$name"
                    }
                } catch {
                    Write-Output ('##GERR|{0}|{1}' -f $name, (Get-Clean $_.Exception.Message))
                }
            }
            """;

        var result = await PowerShellRunner.RunTaggedAsync(script);
        foreach (var tag in result.Tags)
        {
            if (tag[0] == "GSTOP" && tag.Length >= 2)
            {
                state.Services.Add(tag[1]);
                log(LogLevel.Detail, string.Format(Loc.T("gb_service_stopped"), tag[1]));
            }
            else if (tag[0] == "GERR" && tag.Length >= 3)
            {
                log(LogLevel.Warning, string.Format(Loc.T("gb_service_error"), tag[1], tag[2]));
            }
        }

        return result.Code == 0 ? 0 : 1;
    }

    private static async Task<int> StartServicesAsync(IEnumerable<string> services, LogSink log)
    {
        var names = string.Join(", ", services.Select(name => $"'{name}'"));
        var script = "$names = @(" + names + ")\n" + """
            foreach ($name in $names) {
                try {
                    Start-Service -Name $name -ErrorAction Stop
                    Write-Output "##GSTART|$name"
                } catch {
                    Write-Output ('##GERR|{0}|{1}' -f $name, (Get-Clean $_.Exception.Message))
                }
            }
            """;

        var result = await PowerShellRunner.RunTaggedAsync(script);
        var errors = 0;
        foreach (var tag in result.Tags)
        {
            if (tag[0] == "GSTART" && tag.Length >= 2)
            {
                log(LogLevel.Detail, string.Format(Loc.T("gb_service_started"), tag[1]));
            }
            else if (tag[0] == "GERR" && tag.Length >= 3)
            {
                errors++;
                log(LogLevel.Warning, string.Format(Loc.T("gb_service_error"), tag[1], tag[2]));
            }
        }
        return errors;
    }

    // ───────────────────────── memory ─────────────────────────

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr process);

    private static Task TrimMemoryAsync(LogSink log) => Task.Run(() =>
    {
        var before = SystemInfoService.FreePhysicalBytes();
        var trimmed = 0;

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id > 4 && EmptyWorkingSet(process.Handle)) trimmed++;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                }
            }
        }

        var freed = Math.Max(0, SystemInfoService.FreePhysicalBytes() - before);
        log(LogLevel.Detail, string.Format(Loc.T("gb_ram"), trimmed, Fmt.Size(freed)));
    });

    // ───────────────────────── registry ─────────────────────────

    private static int Set(State state, LogSink log, RegistryHive hive, string key, string name, object value)
    {
        var kind = value is int ? RegistryValueKind.DWord : RegistryValueKind.String;
        var shown = $"{(hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU")}\\{key}";

        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var sub = root.CreateSubKey(key, true);

            var old = sub.GetValue(name);
            if (!state.Registry.Any(b => b.Hive == hive.ToString() && b.Key == key && b.Name == name))
            {
                state.Registry.Add(new RegBackup
                {
                    Hive = hive.ToString(),
                    Key = key,
                    Name = name,
                    Kind = (old is null ? kind : sub.GetValueKind(name)).ToString(),
                    Old = old is null ? null : Convert.ToString(old, CultureInfo.InvariantCulture)
                });
            }

            sub.SetValue(name, value, kind);

            log(LogLevel.Detail, string.Format(Loc.T("log_reg"), shown, name,
                old is null ? Loc.T("log_unset") : Convert.ToString(old, CultureInfo.InvariantCulture),
                Convert.ToString(value, CultureInfo.InvariantCulture)));
            return 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException
                                      or IOException or ArgumentException)
        {
            log(LogLevel.Error, string.Format(Loc.T("gb_reg_error"), shown, name, ex.Message));
            return 1;
        }
    }

    private static int Restore(RegBackup backup, LogSink log)
    {
        var hive = Enum.Parse<RegistryHive>(backup.Hive);
        var shown = $"{(hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU")}\\{backup.Key}";

        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var sub = root.CreateSubKey(backup.Key, true);

            if (backup.Old is null)
            {
                sub.DeleteValue(backup.Name, false);
            }
            else
            {
                switch (Enum.Parse<RegistryValueKind>(backup.Kind))
                {
                    case RegistryValueKind.DWord:
                        sub.SetValue(backup.Name, int.Parse(backup.Old, CultureInfo.InvariantCulture), RegistryValueKind.DWord);
                        break;
                    case RegistryValueKind.QWord:
                        sub.SetValue(backup.Name, long.Parse(backup.Old, CultureInfo.InvariantCulture), RegistryValueKind.QWord);
                        break;
                    default:
                        sub.SetValue(backup.Name, backup.Old, RegistryValueKind.String);
                        break;
                }
            }

            log(LogLevel.Detail, string.Format(Loc.T("gb_restore_reg"), shown, backup.Name,
                backup.Old ?? Loc.T("log_unset")));
            return 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException
                                      or IOException or ArgumentException or FormatException or OverflowException)
        {
            log(LogLevel.Error, string.Format(Loc.T("gb_reg_error"), shown, backup.Name, ex.Message));
            return 1;
        }
    }

    // ───────────────────────── helpers ─────────────────────────

    private static async Task<(int Code, string Output)> RunAsync(string file, string arguments)
    {
        var info = new ProcessStartInfo(file, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        try
        {
            using var process = Process.Start(info);
            if (process is null) return (-1, "");
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            return (process.ExitCode, (await stdout) + (await stderr));
        }
        catch (Win32Exception ex)
        {
            return (-1, ex.Message);
        }
    }

    private static void Save(State state)
    {
        var folder = Path.GetDirectoryName(StatePath)!;
        Directory.CreateDirectory(folder);
        File.WriteAllText(StatePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static State? Load()
    {
        try
        {
            return File.Exists(StatePath)
                ? JsonSerializer.Deserialize<State>(File.ReadAllText(StatePath))
                : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
