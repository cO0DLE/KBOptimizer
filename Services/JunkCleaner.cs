using System.IO;
namespace KBOptimizer.Services;

public static class JunkCleaner
{
    private static readonly string[] BrowserCaches = { "Cache", "Code Cache", "GPUCache" };

    public static Task<long> CleanAsync() => Task.Run(() => Targets().Sum(Purge));

    private static IEnumerable<string> Targets()
    {
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        yield return Path.GetTempPath();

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

    private static long Purge(string root)
    {
        if (!Directory.Exists(root)) return 0;

        long freed = 0;
        var directory = new DirectoryInfo(root);

        try
        {
            foreach (var file in directory.GetFiles())
            {
                try
                {
                    var size = file.Length;
                    file.Delete();
                    freed += size;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            foreach (var child in directory.GetDirectories())
            {
                if (child.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                freed += Purge(child.FullName);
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

        return freed;
    }
}
