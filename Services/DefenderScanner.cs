using System.IO;
using System.Diagnostics;

namespace KBOptimizer.Services;

public static class DefenderScanner
{
    private const string Executable = "MpCmdRun.exe";

    public static async Task<int> QuickScanAsync()
    {
        var path = Locate() ?? throw new FileNotFoundException(Executable);

        var info = new ProcessStartInfo(path, "-Scan -ScanType 1")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        };

        using var process = Process.Start(info) ?? throw new InvalidOperationException(Executable);
        await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    private static string? Locate()
    {
        var platform = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Microsoft", "Windows Defender", "Platform");

        if (Directory.Exists(platform))
        {
            foreach (var directory in Directory.EnumerateDirectories(platform).OrderByDescending(VersionOf))
            {
                var candidate = Path.Combine(directory, Executable);
                if (File.Exists(candidate)) return candidate;
            }
        }

        var fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender", Executable);
        return File.Exists(fallback) ? fallback : null;
    }

    private static Version VersionOf(string directory)
    {
        var name = Path.GetFileName(directory);
        var dash = name.IndexOf('-');
        if (dash > 0) name = name[..dash];
        return Version.TryParse(name, out var version) ? version : new Version(0, 0);
    }
}
