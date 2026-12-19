# KB Optimizer

**KB OPTIMIZING · Global Kb**

A Windows 10/11 desktop utility (.NET 8, WPF): system optimization, junk cleaning, app uninstaller, Defender quick scan and network tuning. Dark theme, custom accent color, Ukrainian and English UI.

## Features
<img width="1121" height="718" alt="image" src="https://github.com/user-attachments/assets/9b8a3417-6abc-4721-8751-7e2870527058" />



| Section | What it does |
|---|---|
| Restore Point | Creates a «KB Restore» restore point via `System.Management` |
| System Optimization | cleanmgr, disabling telemetry, DiagTrack, bthserv (if there are no paired Bluetooth devices) |
| Programs | List from the registry, uninstalling selected apps, removing default Windows apps (Xbox, Solitaire, News, etc.) |
| Junk Cleaning | `C:\Windows\Temp`, user Temp, Chrome and Edge cache |
| Virus Scan | Quick scan via `MpCmdRun.exe` |
| Net Boost | DNS selection (Google, Cloudflare, Quad9; IPv4 and IPv6), TCP/IP tweaks in the registry, resetting Winsock and IPv4, MTU 1500 or 9000 |
| Settings | UI color, language, risk level (safe / aggressive), permission to disable SysMain |

Every action that modifies the system requires confirmation. `SysMain` is only disabled if explicitly allowed in settings (not recommended for HDD).

## Installation

1. Install [.NET 8 Desktop Runtime](https://microsoft.com).
2. Download `KBOptimizer-win-x64.zip` from the [Releases](../../releases) page and extract it.
3. Run `KBOptimizer.exe`. The program will request administrator privileges (UAC) on its own.

## Building from Source

```powershell
git clone https://github.com
cd KBOptimizer
dotnet build KBOptimizer.sln -c Release
```

Or open `KBOptimizer.sln` in Visual Studio 2022 (".NET desktop development" workload) **as Administrator** and press F5.

## Structure

```text
KBOptimizer/
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / MainWindow.xaml.cs
├── app.manifest              requireAdministrator
├── App.config                color, language, risk, SysMain
├── Models/InstalledApp.cs
└── Services/                 restore, optimization, network, cleaning, Defender, language
```

## Important

- The program modifies the registry, services, network parameters, and uninstalls applications. **Use at your own risk** and create a restore point before starting.
- "Aggressive" mode disables Defender real-time protection and the page file. Enable it only consciously.
- Network tweaks (`TcpTimedWaitDelay`, `MaxUserPort`, `MaxHashTableSize`, and others) are outdated for modern Windows, and the speed boost will be small. MTU 9000 only works with hardware that supports jumbo frames.
- The file is not digitally signed, so SmartScreen or antivirus may show a warning. This is expected for unsigned utilities that modify the system. The source code is open, so you can inspect it and build it yourself.

## License

[MIT](LICENSE)
