namespace KBOptimizer.Models;

public sealed record InstalledApp(string Name, string Version, string Publisher, string UninstallString)
{
    public string Details =>
        string.Join(" · ", new[] { Version, Publisher }.Where(part => !string.IsNullOrWhiteSpace(part)));
}
