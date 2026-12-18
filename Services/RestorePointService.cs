using System.Management;

namespace KBOptimizer.Services;

public static class RestorePointService
{
    private const uint ModifySettings = 12;
    private const uint BeginSystemChange = 100;

    public static Task CreateAsync(string description) => Task.Run(() =>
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
    });
}
