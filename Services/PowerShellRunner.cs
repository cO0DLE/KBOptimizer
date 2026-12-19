using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace KBOptimizer.Services;

public sealed record ScriptResult(int Code, IReadOnlyList<string[]> Tags, string Output);

public static class PowerShellRunner
{
    private const string Prelude = """
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }
        function Get-Clean($text) { ([string]$text) -replace '[\r\n|]+', ' ' }
        function Set-Reg($path, $name, $value, $type) {
            if (-not (Test-Path $path)) { New-Item -Path $path -Force | Out-Null }
            $old = (Get-ItemProperty -Path $path -Name $name -ErrorAction SilentlyContinue).$name
            if ($null -eq $old) { $old = '-' }
            New-ItemProperty -Path $path -Name $name -Value $value -PropertyType $type -Force | Out-Null
            Write-Output ('##REG|{0}|{1}|{2}|{3}' -f $path, $name, $old, $value)
        }
        """;

    private static readonly Regex ErrorStream = new("<S S=\"Error\">(.*?)</S>", RegexOptions.Singleline);

    public static async Task<(int Code, string Output)> RunAsync(string script)
    {
        var (code, stdout, stderr) = await RunCoreAsync(script);
        return (code, (stdout + CleanError(stderr)).Trim());
    }

    public static async Task<ScriptResult> RunTaggedAsync(string script)
    {
        var (code, stdout, stderr) = await RunCoreAsync(script);

        var tags = new List<string[]>();
        var rest = new StringBuilder();

        foreach (var raw in stdout.Split('\n'))
        {
            var line = raw.Trim().TrimStart('\uFEFF');
            if (line.StartsWith("##", StringComparison.Ordinal))
                tags.Add(line[2..].Split('|'));
            else if (line.Length > 0)
                rest.AppendLine(line);
        }

        var output = (rest + CleanError(stderr)).Trim();
        return new ScriptResult(code, tags, output);
    }

    private static async Task<(int Code, string Out, string Err)> RunCoreAsync(string script)
    {
        var info = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        var wrapped = Prelude + "\n" + script;
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-ExecutionPolicy");
        info.ArgumentList.Add("Bypass");
        info.ArgumentList.Add("-EncodedCommand");
        info.ArgumentList.Add(Convert.ToBase64String(Encoding.Unicode.GetBytes(wrapped)));

        using var process = Process.Start(info) ?? throw new InvalidOperationException("powershell.exe did not start");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await stdout, await stderr);
    }

    private static string CleanError(string text)
    {
        if (!text.Contains("#< CLIXML", StringComparison.Ordinal)) return text;

        var parts = ErrorStream.Matches(text)
            .Select(m => WebUtility.HtmlDecode(m.Groups[1].Value.Replace("_x000D__x000A_", " ")).Trim())
            .Where(p => p.Length > 0);
        return string.Join(" ", parts);
    }
}
