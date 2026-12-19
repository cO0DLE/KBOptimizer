using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;

namespace KBOptimizer.Services;

public sealed record StepsOutcome(int Applied, int Failed);

public static class OptimizerActions
{
    public static async Task<int> CreateRestorePointAsync(string description, LogSink log)
    {
        try
        {
            var point = await RestorePointService.CreateAsync(description);
            if (point.Verified)
            {
                log(LogLevel.Success, string.Format(Loc.T("log_restore_ok"), description));
                log(LogLevel.Detail, string.Format(Loc.T("log_restore_detail"),
                    point.Sequence, point.Created.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));
            }
            else
            {
                log(LogLevel.Warning, string.Format(Loc.T("log_restore_unverified"), description));
            }

            return 0;
        }
        catch (Exception ex) when (ex is ManagementException or InvalidOperationException
                                      or UnauthorizedAccessException or COMException)
        {
            log(LogLevel.Error, Loc.T("restore_fail"));
            log(LogLevel.Detail, string.Format(Loc.T("log_error_detail"), ex.Message));
            return 1;
        }
    }

    public static async Task<CleanResult> CleanJunkAsync(LogSink log)
    {
        var result = await JunkCleaner.CleanAsync();

        foreach (var folder in result.Folders.Where(f => f.Files > 0))
            log(LogLevel.Detail, string.Format(Loc.T("log_junk_folder"), folder.Path, folder.Files, Fmt.Size(folder.Bytes)));

        var untouched = result.Folders.Count(f => f.Files == 0);
        if (untouched > 0)
            log(LogLevel.Detail, string.Format(Loc.T("log_junk_empty"), untouched));

        if (result.Skipped > 0)
            log(LogLevel.Warning, string.Format(Loc.T("log_junk_skipped"), result.Skipped));

        log(LogLevel.Success, string.Format(Loc.T("log_junk_total"), result.Files, Fmt.Size(result.Bytes)));
        return result;
    }

    public static async Task<StepsOutcome> RunOptimizationAsync(
        IReadOnlyList<OptimizationStep> steps,
        LogSink log,
        Func<OptimizationStep, bool>? confirm = null,
        Action<int, int, OptimizationStep>? onStep = null)
    {
        var applied = 0;
        var failed = 0;

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var title = Loc.T(step.TitleKey);
            onStep?.Invoke(i, steps.Count, step);

            if (confirm is not null && !confirm(step))
            {
                log(LogLevel.Info, string.Format(Loc.T("log_step_skipped"), title));
                continue;
            }

            log(LogLevel.Info, string.Format(Loc.T("log_step"), i + 1, steps.Count, title));
            if (step.WarningKey is not null)
                log(LogLevel.Warning, Loc.T(step.WarningKey));

            try
            {
                var result = await PowerShellRunner.RunTaggedAsync(step.Script);
                var tagErrors = ReportWriter.Write(result.Tags, log);

                if (result.Code != 0)
                {
                    failed++;
                    log(LogLevel.Error, string.Format(Loc.T("log_step_failed"), result.Output));
                }
                else if (tagErrors > 0)
                {
                    failed++;
                }
                else
                {
                    applied++;
                }
            }
            catch (Win32Exception ex)
            {
                failed++;
                log(LogLevel.Error, string.Format(Loc.T("log_step_failed"), ex.Message));
            }
        }

        log(failed == 0 ? LogLevel.Success : LogLevel.Warning, string.Format(Loc.T("optimize_done"), applied, failed));
        return new StepsOutcome(applied, failed);
    }

    public static async Task<int> RunNetworkAsync(
        IReadOnlyList<NetStep> steps,
        LogSink log,
        Action<int, int, string>? onStep = null)
    {
        var errors = 0;

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            onStep?.Invoke(i, steps.Count, step.TitleKey);
            log(LogLevel.Info, string.Format(Loc.T("log_step"), i + 1, steps.Count, Loc.T(step.TitleKey)));

            try
            {
                var tags = await step.Run();
                ReportWriter.Write(tags, log);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                errors++;
                log(LogLevel.Error, string.Format(Loc.T("log_step_failed"), ex.Message));
            }
        }

        if (errors == 0)
            log(LogLevel.Success, Loc.T("log_net_ok"));
        else
            log(LogLevel.Warning, string.Format(Loc.T("net_done_errors"), errors));

        return errors;
    }

    public static async Task<int> ScanAsync(LogSink log)
    {
        try
        {
            var scan = await DefenderScanner.QuickScanAsync();

            log(LogLevel.Detail, string.Format(Loc.T("log_scan_duration"), Fmt.Duration(scan.Duration)));
            log(LogLevel.Detail, string.Format(Loc.T("log_scan_exit"), scan.ExitCode));

            switch (scan.ExitCode)
            {
                case 0:
                    log(LogLevel.Success, Loc.T("scan_clean"));
                    break;
                case 2:
                    if (scan.Threats > 0)
                        log(LogLevel.Warning, string.Format(Loc.T("log_scan_threat_count"), scan.Threats));
                    log(LogLevel.Warning, Loc.T("scan_threats"));
                    break;
                default:
                    log(LogLevel.Error, Loc.T("scan_fail"));
                    break;
            }

            return scan.ExitCode;
        }
        catch (Exception ex) when (ex is FileNotFoundException or Win32Exception or InvalidOperationException)
        {
            log(LogLevel.Error, Loc.T("scan_fail"));
            log(LogLevel.Detail, string.Format(Loc.T("log_error_detail"), ex.Message));
            return -1;
        }
    }
}
