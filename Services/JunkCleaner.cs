using System.IO;

namespace KBOptimizer.Services;

public sealed record CleanedFolder(string Path, int Files, long Bytes);

public sealed record CleanResult(IReadOnlyList<CleanedFolder> Folders, int Skipped)
{
    public int Files => Folders.Sum(f => f.Files);
    public long Bytes => Folders.Sum(f => f.Bytes);
}

public static class JunkCleaner
{
    private static readonly string[] BrowserCaches = { "Cache", "Code Cache", "GPUCache" };

    private sealed class Stats
    {
        public int Files;
        public long Bytes;
        public int Skipped;
    }

    public static Task<CleanResult> CleanAsync() => Task.Run(() =>
    {
        var folders = new List<CleanedFolder>();
        var skipped = 0;

        foreach (var target in Targets().Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists))
        {
            var stats = new Stats();
            Purge(target, stats);
            folders.Add(new CleanedFolder(target, stats.Files, stats.Bytes));
            skipped += stats.Skipped;
        }

        return new CleanResult(folders, skipped);
    });

    private static IEnumerable<string> Targets()
    {
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        yield return Path.TrimEndingDirectorySeparator(Path.GetTempPath());

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var browsers = new[]
        {
            Path.Combine(local, "Google", "Chrome", "User Data"),
            Path.Combine(local, "Microsoft", "Edge", "User Data")
        };

        foreach (var userData in browsers.Where(Directory.Exists))
        {
            var profiles = Directory.EnumerateDirectories(userData).Where(IsProfile);
            foreach (var profile in profiles)
                foreach (var cache in BrowserCaches)
                    yield return Path.Combine(profile, cache);
        }
    }

    private static bool IsProfile(string path)
    {
        var name = Path.GetFileName(path);
        return name == "Default" || name.StartsWith("Profile ", StringComparison.Ordinal);
    }

    private static void Purge(string root, Stats stats)
    {
        if (!Directory.Exists(root)) return;

        var directory = new DirectoryInfo(root);

        try
        {
            foreach (var file in directory.GetFiles())
            {
                try
                {
                    var size = file.Length;
                    file.Delete();
                    stats.Files++;
                    stats.Bytes += size;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    stats.Skipped++;
                }
            }

            foreach (var child in directory.GetDirectories())
            {
                if (child.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                Purge(child.FullName, stats);
                try
                {
                    child.Delete(false);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
