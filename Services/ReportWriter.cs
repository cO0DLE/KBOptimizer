using System.Globalization;

namespace KBOptimizer.Services;

public static class ReportWriter
{
    public static int Write(IEnumerable<string[]> tags, LogSink log)
    {
        var errors = 0;

        foreach (var tag in tags)
        {
            switch (tag[0])
            {
                case "REG" when tag.Length >= 5:
                    log(LogLevel.Detail, FormatRegistry(tag[1], tag[2], tag[3], tag[4]));
                    break;

                case "SVC" when tag.Length >= 3:
                    log(LogLevel.Detail, FormatService(tag[1], tag[2]));
                    break;

                case "SVCERR" when tag.Length >= 3:
                    errors++;
                    log(LogLevel.Error, string.Format(Loc.T("log_svc_error"), tag[1], tag[2]));
                    break;

                case "VOLCACHE" when tag.Length >= 2:
                    log(LogLevel.Detail, string.Format(Loc.T("log_volcache"), tag[1]));
                    break;

                case "CLEANMGR" when tag.Length >= 2:
                    var freed = long.TryParse(tag[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var bytes) ? bytes : 0;
                    log(LogLevel.Detail, string.Format(Loc.T("log_cleanmgr"), Fmt.Size(freed)));
                    break;

                case "REFRESH":
                    log(LogLevel.Detail, Loc.T("log_visual_refresh"));
                    break;

                case "DEF":
                    log(LogLevel.Warning, Loc.T("log_defender_off"));
                    break;

                case "PAGEFILE" when tag.Length >= 2 && tag[1] == "auto_off":
                    log(LogLevel.Detail, Loc.T("log_pagefile_auto"));
                    break;

                case "PAGEFILE" when tag.Length >= 3 && tag[1] == "removed":
                    log(LogLevel.Detail, string.Format(Loc.T("log_pagefile_removed"), tag[2]));
                    break;

                case "DNS" when tag.Length >= 3:
                    log(LogLevel.Detail, string.Format(Loc.T("log_dns"), tag[1], tag[2]));
                    break;

                case "FLUSH":
                    log(LogLevel.Detail, Loc.T("log_flush"));
                    break;

                case "MTU" when tag.Length >= 5:
                    log(LogLevel.Detail, string.Format(Loc.T("log_mtu"), tag[1], tag[2], tag[3], tag[4]));
                    break;

                case "WINSOCK":
                    log(LogLevel.Detail, Loc.T("log_winsock"));
                    break;

                case "IPV4":
                    log(LogLevel.Detail, Loc.T("log_ipv4"));
                    break;
            }
        }

        return errors;
    }

    private static string FormatRegistry(string path, string name, string oldValue, string newValue)
    {
        var before = oldValue switch
        {
            "-" => Loc.T("log_unset"),
            "" => "\"\"",
            _ => oldValue
        };

        var line = string.Format(Loc.T("log_reg"), path, name, before, newValue);

        var key = "desc_" + name;
        var description = Loc.T(key);
        return description == key ? line : $"{line} — {description}";
    }

    private static string FormatService(string name, string state)
    {
        var key = state switch
        {
            "stopped" => "log_svc_stopped",
            "disabled" => "log_svc_disabled",
            "already" => "log_svc_already",
            "bt" => "log_svc_bt",
            _ => "log_svc_missing"
        };
        return string.Format(Loc.T(key), name);
    }
}
