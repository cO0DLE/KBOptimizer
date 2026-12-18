using System.Diagnostics;

namespace KBOptimizer.Services;

public sealed record DnsProvider(string Name, string[] Servers);

public static class NetworkBoost
{
    public static IReadOnlyList<DnsProvider> Providers { get; } = new[]
    {
        new DnsProvider("Google DNS", new[] { "8.8.8.8", "8.8.4.4", "2001:4860:4860::8888", "2001:4860:4860::8844" }),
        new DnsProvider("Cloudflare DNS", new[] { "1.1.1.1", "1.0.0.1", "2606:4700:4700::1111", "2606:4700:4700::1001" }),
        new DnsProvider("Quad9", new[] { "9.9.9.9", "149.112.112.112", "2620:fe::fe", "2620:fe::9" })
    };

    private const string ActiveAdapters = """
        $adapters = @(Get-NetAdapter -Physical | Where-Object Status -eq 'Up')
        if ($adapters.Count -eq 0) { throw 'No active network adapters' }
        """;

    private const string RegistryTweaks = """
        $key = 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters'
        $values = [ordered]@{
            TcpTimedWaitDelay   = 30
            MaxUserPort         = 65534
            MaxHashTableSize    = 262144
            EnablePMTUBHDetect  = 0
            EnablePMTUDiscovery = 1
        }
        foreach ($name in $values.Keys) {
            New-ItemProperty -Path $key -Name $name -Value $values[$name] -PropertyType DWord -Force | Out-Null
        }
        """;

    public static Task SetDnsAsync(DnsProvider provider)
    {
        var servers = string.Join(", ", provider.Servers.Select(s => $"'{s}'"));
        var script = $$"""
            $servers = @({{servers}})
            {{ActiveAdapters}}
            foreach ($adapter in $adapters) {
                Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses $servers
            }
            Clear-DnsClientCache
            """;
        return RunScriptAsync(script);
    }

    public static Task ApplyRegistryTweaksAsync() => RunScriptAsync(RegistryTweaks);

    public static Task ResetWinsockAsync() => RunCmdAsync("netsh winsock reset");

    public static Task ResetIpv4Async() => RunCmdAsync("netsh int ipv4 reset");

    public static Task SetMtuAsync(int mtu)
    {
        var script = $$"""
            $mtu = {{mtu}}
            {{ActiveAdapters}}
            foreach ($adapter in $adapters) {
                Set-NetIPInterface -InterfaceIndex $adapter.ifIndex -AddressFamily IPv4 -NlMtuBytes $mtu
                Set-NetIPInterface -InterfaceIndex $adapter.ifIndex -AddressFamily IPv6 -NlMtuBytes $mtu -ErrorAction SilentlyContinue
            }
            """;
        return RunScriptAsync(script);
    }

    private static async Task RunScriptAsync(string script)
    {
        var (code, output) = await PowerShellRunner.RunAsync(script);
        if (code != 0)
            throw new InvalidOperationException(output);
    }

    private static async Task RunCmdAsync(string command)
    {
        var info = new ProcessStartInfo("cmd.exe", $"/c {command}")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(info) ?? throw new InvalidOperationException("cmd.exe did not start");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
            throw new InvalidOperationException(((await stdout) + (await stderr)).Trim());
    }
}
