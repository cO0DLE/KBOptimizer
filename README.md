# KB Optimizer

**KB OPTIMIZING · Global Kb** · version **1.0.2**

A Windows 10/11 desktop utility (.NET 8, WPF): system optimization, Game Boost, junk cleaning, app uninstaller, Defender quick scan and network tuning. Dark and light themes, custom accent color, Ukrainian and English UI.
<img width="1103" height="702" alt="image" src="https://github.com/user-attachments/assets/d31fcf34-2eb9-4f7b-973d-6ef586f44648" />



## What's new in 1.0.2

- **New interface** with a sidebar: Home, System, Game Boost, Programs, Net Boost, Settings.
- **System page**: PC specifications (OS, CPU, RAM, GPU, motherboard, uptime), disk usage with SSD/HDD type and health, and a PC health score ring.
- **Game Boost**: a reversible gaming mode. Every change is recorded and restored with one click, even after restarting the app.
- **ULTRA optimizing**: restore point, junk cleaning, animations, telemetry and services, network and a Defender scan in one click.
- **Light / dark theme** switch and live accent color.
- **Color-coded live report**: headers, details, successes, warnings and errors are shown in different colors.
- Fix: build error `CS0104` (`EnumerationOptions` ambiguity).

## Features

| Section | What it does |
|---|---|
| Home | Restore point, system optimization, junk cleaning, virus scan, ULTRA optimizing and the live report |
| System | Specifications, disk usage / type / health, PC health score; "Optimize" button |
| Game Boost | See the table below |
| Programs | List from the registry, uninstalling selected apps, removing default Windows apps (Xbox, Solitaire, News, etc.) |
| Net Boost | DNS selection (Google, Cloudflare, Quad9; IPv4 and IPv6), TCP/IP tweaks in the registry, resetting Winsock and IPv4, MTU 1500 or 9000 |
| Settings | Accent color, language, risk level (safe / aggressive), permission to disable SysMain |

Under the hood: restore point via `System.Management`; system optimization runs cleanmgr, disables telemetry, DiagTrack, bthserv (only if there are no paired Bluetooth devices) and other unneeded services; junk cleaning covers `C:\Windows\Temp`, user Temp and Chrome / Edge cache; the scan uses `MpCmdRun.exe`.

### Game Boost

Choose what to apply, press **Turn on** before playing and **Turn off** afterwards. The previous values are saved to `%LocalAppData%\KBOptimizer\gameboost.json` and put back exactly as they were.

| Option | What changes |
|---|---|
| Power | Activates the "High performance" power plan (restores the previous plan afterwards) |
| Background | Temporarily stops Windows Search, Windows Update, BITS and Delivery Optimization |
| GPU | Turns off Game DVR, enables Game Mode, raises GPU priority for games |
| CPU | `SystemResponsiveness = 0`, higher scheduling priority for games |
| Network | Removes network throttling, flushes the DNS cache |
| RAM | Trims the working set of running processes (nothing to restore) |
| Notifications | Turns off Windows toast notifications |
| Visual | Turns off visual animations |

Every action that modifies the system requires confirmation. `SysMain` is only disabled if explicitly allowed in settings (not recommended for HDD).

## Installation

1. Install [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Download `KBOptimizer-win-x64.zip` from the [Releases](../../releases) page and extract it.
3. Run `KBOptimizer.exe`. The program will request administrator privileges (UAC) on its own.

## Building from Source

```powershell
git clone https://github.com/<your-account>/KBOptimizer.git
cd KBOptimizer
dotnet build KBOptimizer.csproj -c Release
```

Or open `KBOptimizer.csproj` in Visual Studio 2022 (".NET desktop development" workload) **as Administrator** and press F5.

Single-file release build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

## Structure

```text
KBOptimizer/
├── App.xaml / App.xaml.cs         startup, theme and accent
├── MainWindow.xaml / .xaml.cs     interface and all button handlers
├── app.manifest                   requireAdministrator
├── KBOptimizer.csproj
├── Behaviors/Animate.cs           press animation
├── ViewModels/UiText.cs           localized captions for XAML bindings
├── Models/                        InstalledApp, DiskItem, SpecItem
└── Services/                      restore, optimization, Game Boost, system info,
                                   network, cleaning, Defender, theme, language
```

Settings (color, language, risk, SysMain, theme) are stored in `KBOptimizer.exe.config`, which is created automatically on first save.

## Important

- The program modifies the registry, services, network parameters, power plans, and uninstalls applications. **Use at your own risk** and create a restore point before starting.
- "Aggressive" mode disables Defender real-time protection and the page file. Enable it only consciously.
- Game Boost stops Windows Update and related services while it is on. Turn it off after playing so updates can resume.
- Network tweaks (`TcpTimedWaitDelay`, `MaxUserPort`, `MaxHashTableSize`, and others) are outdated for modern Windows, and the speed boost will be small. MTU 9000 only works with hardware that supports jumbo frames.
- The file is not digitally signed, so SmartScreen or antivirus may show a warning. This is expected for unsigned utilities that modify the system. The source code is open, so you can inspect it and build it yourself.

## License

[MIT](LICENSE)
