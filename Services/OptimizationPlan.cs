namespace KBOptimizer.Services;

public sealed record OptimizationStep(string TitleKey, string Script, string? WarningKey = null);

public static class OptimizationPlan
{
    public static IReadOnlyList<OptimizationStep> Build()
    {
        var steps = new List<OptimizationStep>
        {
            new("step_cleanmgr", CleanMgr),
            VisualEffectsStep()
        };

        steps.AddRange(BuildBackground());

        if (AppSettings.Aggressive)
        {
            steps.Add(new("step_defender", Defender, "warn_defender"));
            steps.Add(new("step_pagefile", PageFile, "warn_pagefile"));
        }

        return steps;
    }

    public static OptimizationStep VisualEffectsStep() => new("step_visual", VisualEffects);

    public static IReadOnlyList<OptimizationStep> BuildBackground()
    {
        var steps = new List<OptimizationStep>
        {
            new("step_telemetry", Telemetry),
            new("step_services", Services)
        };

        if (AppSettings.DisableSysMain)
            steps.Add(new("step_sysmain", SysMain));

        return steps;
    }

    private const string CleanMgr = """
        $base = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches'
        $drive = Get-PSDrive -Name ($env:SystemDrive.TrimEnd(':'))
        $before = $drive.Free
        foreach ($name in 'Temporary Files', 'Temporary Setup Files', 'Recycle Bin', 'Thumbnail Cache', 'Old ChkDsk Files') {
            $path = Join-Path $base $name
            if (Test-Path $path) {
                New-ItemProperty -Path $path -Name StateFlags0001 -Value 2 -PropertyType DWord -Force | Out-Null
                Write-Output ('##VOLCACHE|{0}' -f $name)
            }
        }
        Start-Process -FilePath cleanmgr.exe -ArgumentList '/sagerun:1' -WindowStyle Hidden -Wait
        $after = (Get-PSDrive -Name $drive.Name).Free
        Write-Output ('##CLEANMGR|{0}' -f [long][math]::Max(0, $after - $before))
        """;

    private const string VisualEffects = """
        Set-Reg 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects' 'VisualFXSetting' 2 'DWord'
        Set-Reg 'HKCU:\Control Panel\Desktop\WindowMetrics' 'MinAnimate' '0' 'String'
        try {
            Start-Process -FilePath rundll32.exe -ArgumentList 'user32.dll,UpdatePerUserSystemParameters' -WindowStyle Hidden -Wait
            Write-Output '##REFRESH|ok'
        } catch { }
        """;

    private const string Telemetry = """
        $key = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection'
        Set-Reg $key 'AllowTelemetry' 0 'DWord'
        Set-Reg $key 'DoNotShowFeedbackNotifications' 1 'DWord'
        """;

    private const string Services = """
        function Disable-Svc($name) {
            try {
                $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
                if ($null -eq $svc) { Write-Output "##SVC|$name|missing"; return }
                $running = $svc.Status -eq 'Running'
                if (-not $running -and $svc.StartType -eq 'Disabled') { Write-Output "##SVC|$name|already"; return }
                if ($running) { Stop-Service -Name $name -Force }
                Set-Service -Name $name -StartupType Disabled
                if ($running) { Write-Output "##SVC|$name|stopped" } else { Write-Output "##SVC|$name|disabled" }
            } catch {
                Write-Output ('##SVCERR|{0}|{1}' -f $name, (Get-Clean $_.Exception.Message))
            }
        }
        foreach ($name in 'DiagTrack', 'dmwappushservice', 'MapsBroker', 'RetailDemo', 'Fax') { Disable-Svc $name }
        $paired = Get-PnpDevice -Class Bluetooth -ErrorAction SilentlyContinue |
            Where-Object { $_.InstanceId -like 'BTHENUM\DEV_*' -or $_.InstanceId -like 'BTHLE\DEV_*' }
        if ($paired) { Write-Output '##SVC|bthserv|bt' } else { Disable-Svc 'bthserv' }
        """;

    private const string SysMain = """
        function Disable-Svc($name) {
            try {
                $svc = Get-Service -Name $name -ErrorAction SilentlyContinue
                if ($null -eq $svc) { Write-Output "##SVC|$name|missing"; return }
                $running = $svc.Status -eq 'Running'
                if (-not $running -and $svc.StartType -eq 'Disabled') { Write-Output "##SVC|$name|already"; return }
                if ($running) { Stop-Service -Name $name -Force }
                Set-Service -Name $name -StartupType Disabled
                if ($running) { Write-Output "##SVC|$name|stopped" } else { Write-Output "##SVC|$name|disabled" }
            } catch {
                Write-Output ('##SVCERR|{0}|{1}' -f $name, (Get-Clean $_.Exception.Message))
            }
        }
        Disable-Svc 'SysMain'
        """;

    private const string Defender = """
        Set-MpPreference -DisableRealtimeMonitoring $true
        Write-Output '##DEF|off'
        """;

    private const string PageFile = """
        $cs = Get-CimInstance Win32_ComputerSystem
        if ($cs.AutomaticManagedPagefile) {
            Set-CimInstance -InputObject $cs -Property @{ AutomaticManagedPagefile = $false }
            Write-Output '##PAGEFILE|auto_off'
        }
        foreach ($setting in @(Get-CimInstance Win32_PageFileSetting)) {
            Remove-CimInstance -InputObject $setting
            Write-Output ('##PAGEFILE|removed|{0}' -f $setting.Name)
        }
        """;
}
