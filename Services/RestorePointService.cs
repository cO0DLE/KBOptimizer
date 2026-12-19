using System.Management;

namespace KBOptimizer.Services;

public sealed record RestorePointResult(bool Verified, uint Sequence, DateTime Created);

public static class RestorePointService
{
    private const uint ModifySettings = 12;
    private const uint BeginSystemChange = 100;

    public static Task<RestorePointResult> CreateAsync(string description) => Task.Run(() =>
    {
        var scope = new ManagementScope(@"\\.\root\default");
        scope.Connect();

        using var restore = new ManagementClass(scope, new ManagementPath("SystemRestore"), null);
        using var args = restore.GetMethodParameters("CreateRestorePoint");
        args["Description"] = description;
        args["RestorePointType"] = ModifySettings;
        args["EventType"] = BeginSystemChange;

        using var result = restore.InvokeMethod("CreateRestorePoint", args, null);
        var code = Convert.ToUInt32(result["ReturnValue"]);
        if (code != 0)
            throw new InvalidOperationException($"CreateRestorePoint: {code}");

        return FindRecent(scope, description);
    });

    private static RestorePointResult FindRecent(ManagementScope scope, string description)
    {
        var missing = new RestorePointResult(false, 0, DateTime.MinValue);
        try
        {
            using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM SystemRestore"));
            using var items = searcher.Get();

            RestorePointResult? best = null;
            var threshold = DateTime.Now.AddMinutes(-5);

            foreach (ManagementBaseObject item in items)
            {
                using (item)
                {
                    if (item["Description"] as string != description) continue;

                    var created = ManagementDateTimeConverter.ToDateTime((string)item["CreationTime"]);
                    if (created < threshold) continue;

                    var sequence = Convert.ToUInt32(item["SequenceNumber"]);
                    if (best is null || sequence > best.Sequence)
                        best = new RestorePointResult(true, sequence, created);
                }
            }

            return best ?? missing;
        }
        catch (Exception ex) when (ex is ManagementException or InvalidCastException or ArgumentOutOfRangeException)
        {
            return missing;
        }
    }
}
