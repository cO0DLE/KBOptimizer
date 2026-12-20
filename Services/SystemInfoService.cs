using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using KBOptimizer.Models;
using Microsoft.Win32;

namespace KBOptimizer.Services;

public sealed record SystemSnapshot(
    string Os, string Cpu, long RamBytes, string Gpu, string Board, TimeSpan Uptime, int Score);

public sealed record DiskDetails(string Media, string Health);

public static class SystemInfoService
{
    private const string Unknown = "—";

    public static Task<SystemSnapshot> ReadAsync() => Task.Run(() =>
    {
        var os = $"{First("SELECT Caption FROM Win32_OperatingSystem", "Caption")} ({First("SELECT Version FROM Win32_OperatingSystem", "Version")})";
        var cpu = ReadCpu();
        var ram = long.TryParse(First("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem", "TotalPhysicalMemory"), out var bytes) ? bytes : 0;
        var gpu = string.Join(", ", All("SELECT Name FROM Win32_VideoController", "Name"));
        var board = $"{First("SELECT Manufacturer FROM Win32_BaseBoard", "Manufacturer")} {First("SELECT Product FROM Win32_BaseBoard", "Product")}";
        var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);

        return new SystemSnapshot(os, cpu, ram, string.IsNullOrWhiteSpace(gpu) ? Unknown : gpu, board, uptime, ComputeScore(ram, uptime));
    });

    public static Task<int> ScoreAsync() => Task.Run(() =>
    {
        var ram = long.TryParse(First("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem", "TotalPhysicalMemory"), out var bytes) ? bytes : 0;
        return ComputeScore(ram, TimeSpan.FromMilliseconds(Environment.TickCount64));
    });

    public static IReadOnlyList<DiskItem> GetDisks()
    {
        var disks = new List<DiskItem>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                disks.Add(new DiskItem(drive.Name.TrimEnd('\\'), drive.TotalSize, drive.AvailableFreeSpace));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
        return disks;
    }

    /// <summary>Media type (SSD/HDD) and SMART health of the physical disk behind a drive letter.</summary>
    public static DiskDetails DescribeDisk(string driveName)
    {
        var media = "?";
        var health = "unknown";
        try
        {
            var letter = char.ToUpperInvariant(driveName[0]);
            var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
            scope.Connect();

            string? diskNumber = null;
            using (var partitions = new ManagementObjectSearcher(scope,
                       new ObjectQuery($"SELECT DiskNumber FROM MSFT_Partition WHERE DriveLetter = {(int)letter}")))
            {
                foreach (ManagementBaseObject item in partitions.Get())
                {
                    using (item) diskNumber = Convert.ToString(item["DiskNumber"]);
                    break;
                }
            }

            if (diskNumber is not null)
            {
                using var physical = new ManagementObjectSearcher(scope,
                    new ObjectQuery($"SELECT MediaType, HealthStatus FROM MSFT_PhysicalDisk WHERE DeviceId = '{diskNumber}'"));
                foreach (ManagementBaseObject item in physical.Get())
                {
                    using (item)
                    {
                        media = Convert.ToUInt16(item["MediaType"]) switch { 3 => "HDD", 4 => "SSD", 5 => "SCM", _ => "?" };
                        health = Convert.ToUInt16(item["HealthStatus"]) switch { 0 => "ok", 1 => "warn", 2 => "bad", _ => "unknown" };
                    }
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or FormatException
                                      or InvalidCastException or UnauthorizedAccessException)
        {
        }

        return new DiskDetails(media, health);
    }

    public static long FreePhysicalBytes() =>
        long.TryParse(First("SELECT FreePhysicalMemory FROM Win32_OperatingSystem", "FreePhysicalMemory"), out var kb) ? kb * 1024 : 0;

    private static string ReadCpu()
    {
        var name = First("SELECT Name FROM Win32_Processor", "Name");
        var cores = First("SELECT NumberOfCores FROM Win32_Processor", "NumberOfCores");
        var threads = First("SELECT NumberOfLogicalProcessors FROM Win32_Processor", "NumberOfLogicalProcessors");
        return cores == Unknown ? name : $"{name} · {cores}C / {threads}T";
    }

    private static int ComputeScore(long ramBytes, TimeSpan uptime)
    {
        var score = 100;

        try
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory);
            if (root is not null)
            {
                var drive = new DriveInfo(root);
                var free = drive.AvailableFreeSpace * 100.0 / drive.TotalSize;
                score -= free < 10 ? 25 : free < 20 ? 15 : free < 30 ? 5 : 0;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
        }

        if (ramBytes > 0)
        {
            var usedPercent = 100 - FreePhysicalBytes() * 100.0 / ramBytes;
            score -= usedPercent > 85 ? 10 : usedPercent > 70 ? 5 : 0;
        }

        if (RegistryInt(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry") != 0) score -= 10;
        if (RegistryInt(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting") != 2) score -= 10;
        if (RegistryInt(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\DiagTrack", "Start") is not (4 or null)) score -= 10;

        var junk = TempSize();
        score -= junk > 1L << 30 ? 15 : junk > 300L << 20 ? 8 : junk > 50L << 20 ? 3 : 0;

        if (uptime.TotalDays > 7) score -= 5;

        return Math.Clamp(score, 0, 100);
    }

    private static int? RegistryInt(string key, string name)
    {
        try
        {
            return Registry.GetValue(key, name, null) is int value ? value : null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or ArgumentException)
        {
            return null;
        }
    }

    private static long TempSize()
    {
        var options = new System.IO.EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };

        long total = 0;
        var seen = 0;
        foreach (var folder in new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"), Path.GetTempPath() })
        {
            if (!Directory.Exists(folder)) continue;
            try
            {
                foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", options))
                {
                    try { total += file.Length; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                    if (++seen >= 30000) return total;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
        return total;
    }

    private static string First(string query, string property) =>
        All(query, property).FirstOrDefault() ?? Unknown;

    private static List<string> All(string query, string property)
    {
        var values = new List<string>();
        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            foreach (ManagementBaseObject item in searcher.Get())
            {
                using (item)
                {
                    var text = Convert.ToString(item[property])?.Trim();
                    if (!string.IsNullOrEmpty(text)) values.Add(text);
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
        }
        return values;
    }
}
