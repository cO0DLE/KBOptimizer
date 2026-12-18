# KB Optimizer

**KB OPTIMIZING · Global Kb**

Утиліта для Windows 10/11 на C# (.NET 8, WPF): оптимізація системи, очищення, видалення програм, швидка перевірка Defender і мережеві налаштування. Темна тема, змінний акцентний колір, інтерфейс українською та англійською.

A Windows 10/11 desktop utility (.NET 8, WPF): system optimization, junk cleaning, app uninstaller, Defender quick scan and network tuning. Dark theme, custom accent color, Ukrainian and English UI.

## Можливості

| Розділ | Що робить |
|---|---|
| Точка відновлення | Створює точку «KB Restore» через `System.Management` |
| Оптимізація системи | cleanmgr, вимкнення телеметрії, DiagTrack, bthserv (якщо немає спарених Bluetooth-пристроїв) |
| Програми | Список із реєстру, видалення вибраних, видалення стандартних програм Windows (Xbox, Solitaire, News тощо) |
| Очищення сміття | `C:\Windows\Temp`, користувацький Temp, кеш Chrome і Edge |
| Перевірка на віруси | Швидка перевірка через `MpCmdRun.exe` |
| Net Boost | Вибір DNS (Google, Cloudflare, Quad9; IPv4 і IPv6), твіки TCP/IP в реєстрі, скидання Winsock та IPv4, MTU 1500 або 9000 |
| Настройки | Колір інтерфейсу, мова, ступінь ризику (безпечно / агресивно), дозвіл вимкнення SysMain |

Кожна дія, що змінює систему, вимагає підтвердження. `SysMain` вимикається лише якщо це явно дозволено в налаштуваннях (не рекомендовано для HDD).

## Встановлення

1. Встановіть [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Завантажте `KBOptimizer-win-x64.zip` зі сторінки [Releases](../../releases) і розпакуйте.
3. Запустіть `KBOptimizer.exe`. Програма сама запросить права адміністратора (UAC).

## Збірка з вихідного коду

```powershell
git clone https://github.com/<your-name>/KBOptimizer.git
cd KBOptimizer
dotnet build KBOptimizer.sln -c Release
```

Або відкрийте `KBOptimizer.sln` у Visual Studio 2022 (навантаження «.NET desktop development») **від імені адміністратора** і натисніть F5.

## Структура

```
KBOptimizer/
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / MainWindow.xaml.cs
├── app.manifest              requireAdministrator
├── App.config                колір, мова, ризик, SysMain
├── Models/InstalledApp.cs
└── Services/                 відновлення, оптимізація, мережа, очищення, Defender, мова
```

## Важливо

- Програма змінює реєстр, служби, мережеві параметри та видаляє програми. **Використовуйте на свій ризик** і перед початком створіть точку відновлення.
- «Агресивний» режим вимикає захист Defender у реальному часі та файл підкачки. Вмикайте його лише свідомо.
- Мережеві твіки (`TcpTimedWaitDelay`, `MaxUserPort`, `MaxHashTableSize` та інші) застарілі для сучасної Windows, і приріст швидкості буде невеликим. MTU 9000 працює лише з обладнанням, що підтримує jumbo frames.
- Файл не підписаний цифровим підписом, тому SmartScreen або антивірус можуть показати попередження. Це очікувано для непідписаних утиліт, що змінюють систему. Вихідний код відкритий, тож його можна перевірити й зібрати самостійно.

## Ліцензія

[MIT](LICENSE)
