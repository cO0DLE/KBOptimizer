namespace KBOptimizer.Services;

public sealed record OptimizationStep(string TitleKey, string Script, string? WarningKey = null);

public static class OptimizationPlan
{
    public static IReadOnlyList<OptimizationStep> Build()
    {
        var steps = new List<OptimizationStep>
        {
            new("step_cleanmgr", CleanMgr),
            new("step_telemetry", Telemetry),
            new("step_services", Services)
        };

        if (AppSettings.DisableSysMain)
            steps.Add(new("step_sysmain", SysMain));

        if (AppSettings.Aggressive)
        {
            steps.Add(new("step_defender", Defender, "warn_defender"));
            steps.Add(new("step_pagefile", PageFile, "warn_pagefile"));
        }

        return steps;
    }

    private const string CleanMgr = """
        $base = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches'
        foreach ($name in 'Temporary Files', 'Temporary Setup Files', 'Recycle Bin', 'Thumbnail Cache', 'Old ChkDsk Files') {
            $path = Join-Path $base $name
            if (Test-Path $path) {
                New-ItemProperty -Path $path -Name StateFlags0001 -Value 2 -PropertyType DWord -Force | Out-Null
            }
        }
        Start-Process -FilePath cleanmgr.exe -ArgumentList '/sagerun:1' -WindowStyle Hidden -Wait
        """;

    private const string Telemetry = """
        $key = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection'
        if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
        Set-ItemProperty -Path $key -Name AllowTelemetry -Type DWord -Value 0
        Set-ItemProperty -Path $key -Name DoNotShowFeedbackNotifications -Type DWord -Value 1
        """;

    private const string Services = """
        function Disable-Svc($name) {
            $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
            if ($null -eq $svc) { return }
            if ($svc.Status -eq 'Running') { Stop-Service -Name $name -Force }
            Set-Service -Name $name -StartupType Disabled
        }
        Disable-Svc 'DiagTrack'
        $paired = Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue |
            Where-Object { $_.InstanceId -like 'BTHENUM\DEV_*' -or $_.InstanceId -like 'BTHLE\DEV_*' }
        if (-not $paired) { Disable-Svc 'bthserv' }
        """;

    private const string SysMain = """
        Stop-Service -Name SysMain -Force -ErrorAction SilentlyContinue
        Set-Service -Name SysMain -StartupType Disabled
        """;

    private const string Defender = """
        Set-MpPreference -DisableRealtimeMonitoring $true
        """;

    private const string PageFile = """
        $cs = Get-CimInstance Win32_ComputerSystem
        if ($cs.AutomaticManagedPagefile) {
            Set-CimInstance -InputObject $cs -Property @{ AutomaticManagedPagefile = $false }
        }
        Get-CimInstance Win32_PageFileSetting | Remove-CimInstance
        """;
}
