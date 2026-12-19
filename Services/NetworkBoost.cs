using System.Diagnostics;

namespace KBOptimizer.Services;

public sealed record DnsProvider(string Name, string[] Servers);

public sealed record NetStep(string TitleKey, Func<Task<IReadOnlyList<string[]>>> Run);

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
            Set-Reg $key $name $values[$name] 'DWord'
        }
        """;

    public static IReadOnlyList<NetStep> BuildOptimizeSteps(DnsProvider provider) => new[]
    {
        new NetStep("net_step_dns", () => SetDnsAsync(provider)),
        new NetStep("net_step_winsock", ResetWinsockAsync),
        new NetStep("net_step_registry", ApplyRegistryTweaksAsync)
    };

    public static Task<IReadOnlyList<string[]>> SetDnsAsync(DnsProvider provider)
    {
        var servers = string.Join(", ", provider.Servers.Select(s => $"'{s}'"));
        var script = $$"""
            $servers = @({{servers}})
            {{ActiveAdapters}}
            foreach ($adapter in $adapters) {
                Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses $servers
                Write-Output ('##DNS|{0}|{1}' -f (Get-Clean $adapter.Name), ($servers -join ', '))
            }
            Clear-DnsClientCache
            Write-Output '##FLUSH|ok'
            """;
        return RunScriptAsync(script);
    }

    public static Task<IReadOnlyList<string[]>> ApplyRegistryTweaksAsync() => RunScriptAsync(RegistryTweaks);

    public static async Task<IReadOnlyList<string[]>> ResetWinsockAsync()
    {
        await RunCmdAsync("netsh winsock reset");
        return new[] { new[] { "WINSOCK", "ok" } };
    }

    public static async Task<IReadOnlyList<string[]>> ResetIpv4Async()
    {
        await RunCmdAsync("netsh int ipv4 reset");
        return new[] { new[] { "IPV4", "ok" } };
    }

    public static Task<IReadOnlyList<string[]>> SetMtuAsync(int mtu)
    {
        var script = $$"""
            $mtu = {{mtu}}
            {{ActiveAdapters}}
            foreach ($adapter in $adapters) {
                $label = Get-Clean $adapter.Name
                foreach ($family in 'IPv4', 'IPv6') {
                    $iface = Get-NetIPInterface -InterfaceIndex $adapter.ifIndex -AddressFamily $family -ErrorAction SilentlyContinue
                    if ($null -eq $iface) { continue }
                    try {
                        Set-NetIPInterface -InterfaceIndex $adapter.ifIndex -AddressFamily $family -NlMtuBytes $mtu -ErrorAction Stop
                        Write-Output ('##MTU|{0}|{1}|{2}|{3}' -f $label, $family, $iface.NlMtu, $mtu)
                    } catch {
                        if ($family -eq 'IPv4') { throw }
                    }
                }
            }
            """;
        return RunScriptAsync(script);
    }

    private static async Task<IReadOnlyList<string[]>> RunScriptAsync(string script)
    {
        var result = await PowerShellRunner.RunTaggedAsync(script);
        if (result.Code != 0)
        {
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(result.Output) ? $"exit code {result.Code}" : result.Output);
        }

        return result.Tags;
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
