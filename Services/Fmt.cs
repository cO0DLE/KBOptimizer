namespace KBOptimizer.Services;

public static class Fmt
{
    public static string Size(long bytes)
    {
        string[] units = { Loc.T("unit_b"), Loc.T("unit_kb"), Loc.T("unit_mb"), Loc.T("unit_gb") };
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:0.##} {units[unit]}";
    }

    public static string Duration(TimeSpan time) =>
        time.TotalMinutes >= 1
            ? $"{(int)time.TotalMinutes} {Loc.T("unit_min")} {time.Seconds:00} {Loc.T("unit_sec")}"
            : $"{time.TotalSeconds:0.0} {Loc.T("unit_sec")}";
}
