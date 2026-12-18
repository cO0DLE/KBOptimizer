using System.Diagnostics;
using System.Text.RegularExpressions;
using KBOptimizer.Models;
using Microsoft.Win32;

namespace KBOptimizer.Services;

public static partial class UninstallService
{
    private const string UninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private static readonly (RegistryHive Hive, RegistryView View)[] Sources =
    {
        (RegistryHive.LocalMachine, RegistryView.Registry64),
        (RegistryHive.LocalMachine, RegistryView.Registry32),
        (RegistryHive.CurrentUser, RegistryView.Registry64)
    };

    private const string BuiltInRemoval = """
        $names = @(
            'Microsoft.XboxApp', 'Microsoft.Xbox.TCUI', 'Microsoft.XboxGamingOverlay',
            'Microsoft.XboxGameOverlay', 'Microsoft.XboxSpeechToTextOverlay',
            'Microsoft.MicrosoftSolitaireCollection', 'Microsoft.BingNews', 'Microsoft.BingWeather',
            'Microsoft.GetHelp', 'Microsoft.Getstarted', 'Microsoft.ZuneMusic', 'Microsoft.ZuneVideo'
        )
        foreach ($name in $names) {
            Get-AppxPackage -AllUsers -Name $name | ForEach-Object {
                try { Remove-AppxPackage -Package $_.PackageFullName -AllUsers } catch { }
            }
        }
        """;

    [GeneratedRegex(@"\{[0-9A-Fa-f\-]{36}\}")]
    private static partial Regex MsiGuid();

    public static List<InstalledApp> Load()
    {
        var apps = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);

        foreach (var (hive, view) in Sources)
        {
            using var root = RegistryKey.OpenBaseKey(hive, view);
            using var uninstall = root.OpenSubKey(UninstallPath);
            if (uninstall is null) continue;

            foreach (var name in uninstall.GetSubKeyNames())
            {
                using var key = uninstall.OpenSubKey(name);
                var app = key is null ? null : Read(key);
                if (app is not null)
                    apps.TryAdd($"{app.Name}|{app.Version}", app);
            }
        }

        return apps.Values
            .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static Task UninstallAsync(InstalledApp app) => Task.Run(() =>
    {
        using var process = Process.Start(BuildStartInfo(app.UninstallString));
        process?.WaitForExit();
    });

    public static Task<(int Code, string Output)> RemoveBuiltInAppsAsync() =>
        PowerShellRunner.RunAsync(BuiltInRemoval);

    private static InstalledApp? Read(RegistryKey key)
    {
        var name = key.GetValue("DisplayName") as string;
        var command = key.GetValue("UninstallString") as string;
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(command)) return null;
        if (key.GetValue("SystemComponent") is int component && component == 1) return null;
        if (key.GetValue("ParentKeyName") is not null) return null;

        return new InstalledApp(
            name.Trim(),
            key.GetValue("DisplayVersion") as string ?? string.Empty,
            key.GetValue("Publisher") as string ?? string.Empty,
            command);
    }

    private static ProcessStartInfo BuildStartInfo(string command)
    {
        var guid = MsiGuid().Match(command);
        if (guid.Success && command.Contains("msiexec", StringComparison.OrdinalIgnoreCase))
            return new ProcessStartInfo("msiexec.exe", $"/x {guid.Value}") { UseShellExecute = true };

        return new ProcessStartInfo("cmd.exe", $"/c \"{command}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
    }
}
