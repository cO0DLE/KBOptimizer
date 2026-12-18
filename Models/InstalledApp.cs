namespace KBOptimizer.Models;

public sealed class InstalledApp
{
    public InstalledApp(string name, string version, string publisher, string uninstallString)
    {
        Name = name;
        Version = version;
        Publisher = publisher;
        UninstallString = uninstallString;
    }

    public string Name { get; }
    public string Version { get; }
    public string Publisher { get; }
    public string UninstallString { get; }

    public string Details =>
        string.Join("  ·  ", new[] { Publisher, Version }.Where(s => !string.IsNullOrWhiteSpace(s)));
}
