namespace KBOptimizer.Services;

public static class Loc
{
    private static readonly Dictionary<string, (string Uk, string En)> Table = new()
    {
        ["home_restore"] = ("Створити точку відновлення", "Create restore point"),
        ["home_restore_d"] = ("Знімок системи перед змінами", "System snapshot before any changes"),
        ["home_optimize"] = ("Оптимізувати систему", "Optimize system"),
        ["home_optimize_d"] = ("Телеметрія, служби, тимчасові файли", "Telemetry, services, temporary files"),
        ["home_uninstall"] = ("Деінсталяція програм", "Uninstall apps"),
        ["home_uninstall_d"] = ("Список встановлених програм і видалення", "Installed programs and removal"),
        ["home_junk"] = ("Очищення сміття", "Junk cleaner"),
        ["home_junk_d"] = ("Temp-папки та кеш браузерів", "Temp folders and browser caches"),
        ["home_scan"] = ("Перевірка на віруси", "Virus scan"),
        ["home_scan_d"] = ("Швидка перевірка Microsoft Defender", "Microsoft Defender quick scan"),
        ["home_settings"] = ("Настройки", "Settings"),
        ["home_settings_d"] = ("Колір, мова, ступінь ризику", "Color, language, risk level"),

        ["back"] = ("← Назад", "← Back"),
        ["ready"] = ("Готово до роботи", "Ready"),
        ["loading"] = ("Завантаження списку…", "Loading list…"),

        ["settings_title"] = ("Настройки", "Settings"),
        ["accent"] = ("Акцентний колір", "Accent color"),
        ["risk"] = ("Ступінь ризику", "Risk level"),
        ["risk_safe"] = ("Безпечно", "Safe"),
        ["risk_aggr"] = ("Агресивно", "Aggressive"),
        ["risk_warn"] = (
            "Агресивний режим додає вимкнення Windows Defender та файлу підкачки. Це знижує захист і може вплинути на стабільність системи.",
            "Aggressive mode also disables Windows Defender and the page file. This lowers protection and can affect system stability."),
        ["sysmain"] = ("Дозволити вимкнення SysMain (лише для SSD)", "Allow disabling SysMain (SSD only)"),
        ["sysmain_note"] = (
            "На HDD вимкнення SysMain погіршує швидкодію. Вмикайте лише якщо системний диск — SSD.",
            "On an HDD, disabling SysMain hurts performance. Enable only if the system drive is an SSD."),
        ["language"] = ("Мова інтерфейсу", "Interface language"),
        ["aggr_confirm"] = (
            "Перемкнути на агресивний режим? Він може знизити безпеку та стабільність системи.",
            "Switch to aggressive mode? It can reduce system security and stability."),

        ["uninstall_title"] = ("Деінсталяція програм", "App uninstaller"),
        ["refresh"] = ("Оновити", "Refresh"),
        ["uninstall_selected"] = ("Видалити вибране", "Remove selected"),
        ["uninstall_bloat"] = ("Видалити стандартні програми Windows", "Remove built-in Windows apps"),
        ["uninstall_none"] = ("Виберіть програми у списку.", "Select apps in the list."),
        ["uninstall_confirm"] = ("Видалити «{0}»?", "Remove \"{0}\"?"),
        ["uninstall_running"] = ("Видалення програм…", "Removing apps…"),
        ["uninstall_fail"] = ("Не вдалося запустити видалення.", "Could not start the uninstaller."),
        ["bloat_confirm"] = (
            "Буде видалено Xbox, Solitaire, News, Weather, Groove Music, Movies & TV та інші стандартні програми.",
            "Xbox, Solitaire, News, Weather, Groove Music, Movies & TV and other built-in apps will be removed."),
        ["bloat_running"] = ("Видалення стандартних програм…", "Removing built-in apps…"),
        ["bloat_done"] = ("Стандартні програми оброблено.", "Built-in apps processed."),
        ["bloat_fail"] = ("Не вдалося видалити стандартні програми.", "Could not remove built-in apps."),

        ["confirm_title"] = ("Підтвердження", "Confirmation"),
        ["error_title"] = ("Помилка", "Error"),
        ["confirm_action"] = (
            "Ви згодні виконати цю дію? Вона може змінити продуктивність системи.",
            "Do you agree to perform this action? It may change system performance."),

        ["restore_running"] = ("Створення точки відновлення…", "Creating restore point…"),
        ["restore_ok"] = ("Точку відновлення «KB Restore» створено.", "Restore point \"KB Restore\" created."),
        ["restore_fail"] = (
            "Не вдалося створити точку відновлення. Перевірте, чи ввімкнено захист системи.",
            "Could not create a restore point. Check that System Protection is enabled."),

        ["optimize_running"] = ("Оптимізація системи…", "Optimizing system…"),
        ["optimize_step"] = ("{0} ({1}/{2})", "{0} ({1}/{2})"),
        ["optimize_done"] = ("Оптимізацію завершено: виконано {0}, з помилками {1}.", "Optimization finished: applied {0}, failed {1}."),
        ["optimize_errors"] = ("Деякі кроки завершились з помилкою.", "Some steps failed."),
        ["step_cleanmgr"] = ("Очищення тимчасових файлів (cleanmgr)", "Clean temporary files (cleanmgr)"),
        ["step_telemetry"] = ("Вимкнення телеметрії", "Disable telemetry"),
        ["step_services"] = ("Вимкнення зайвих служб (DiagTrack, bthserv)", "Disable unneeded services (DiagTrack, bthserv)"),
        ["step_sysmain"] = ("Вимкнення служби SysMain", "Disable the SysMain service"),
        ["step_defender"] = ("Вимкнення Windows Defender", "Disable Windows Defender"),
        ["step_pagefile"] = ("Вимкнення файлу підкачки", "Disable the page file"),
        ["warn_defender"] = (
            "УВАГА: комп’ютер залишиться без захисту в реальному часі.",
            "WARNING: the computer will be left without real-time protection."),
        ["warn_pagefile"] = (
            "УВАГА: без файлу підкачки програми можуть аварійно закриватися при нестачі пам’яті.",
            "WARNING: without a page file, apps may crash when memory runs out."),

        ["junk_running"] = ("Очищення сміття…", "Cleaning junk…"),
        ["junk_done"] = ("Очищення завершено, звільнено {0}.", "Cleanup finished, freed {0}."),

        ["scan_running"] = ("Швидка перевірка Defender…", "Defender quick scan…"),
        ["scan_clean"] = ("Загроз не виявлено.", "No threats found."),
        ["scan_threats"] = (
            "Defender виявив загрози. Відкрийте «Безпека Windows» для подальших дій.",
            "Defender found threats. Open Windows Security to review them."),
        ["scan_fail"] = ("Не вдалося виконати перевірку.", "The scan could not be completed."),

        ["tab_home"] = ("Головна", "Home"),
        ["tab_apps"] = ("Програми", "Apps"),
        ["tab_net"] = ("Net Boost", "Net Boost"),
        ["tab_settings"] = ("Настройки", "Settings"),

        ["home_net"] = ("Net Boost", "Net Boost"),
        ["home_net_d"] = ("DNS, реєстр, Winsock, MTU", "DNS, registry, Winsock, MTU"),

        ["net_title"] = ("Net Ultra Boost", "Net Ultra Boost"),
        ["net_ultra"] = ("Запустити Net Ultra Boost", "Run Net Ultra Boost"),
        ["net_ultra_d"] = (
            "Скидання Winsock та IPv4, твіки реєстру, MTU і DNS (якщо вибрано) одним кліком",
            "Winsock and IPv4 reset, registry tweaks, MTU and DNS (if chosen) in one click"),
        ["net_dns"] = ("DNS-сервер (IPv4 та IPv6, усі активні адаптери)", "DNS server (IPv4 and IPv6, all active adapters)"),
        ["net_mtu"] = ("MTU", "MTU"),
        ["net_mtu_std"] = ("1500 (стандарт)", "1500 (standard)"),
        ["net_mtu_jumbo"] = ("9000 (jumbo frames)", "9000 (jumbo frames)"),
        ["net_mtu_warn"] = (
            "9000 працює лише на Ethernet-адаптерах і роутерах із підтримкою jumbo frames, інакше зв’язок може зникнути.",
            "9000 works only on Ethernet adapters and routers with jumbo frame support, otherwise connectivity may drop."),
        ["net_apply_mtu"] = ("Застосувати MTU", "Apply MTU"),
        ["net_tools"] = ("Окремі дії", "Individual actions"),
        ["net_registry"] = ("Твіки реєстру TCP/IP", "TCP/IP registry tweaks"),
        ["net_winsock"] = ("Скинути Winsock та IPv4", "Reset Winsock and IPv4"),
        ["net_confirm"] = (
            "Змінити мережеві налаштування? Інтернет буде перемкнено.",
            "Change network settings? The internet connection will be switched."),
        ["net_running"] = ("Налаштування мережі…", "Configuring network…"),
        ["net_step_dns"] = ("Зміна DNS", "Changing DNS"),
        ["net_step_registry"] = ("Твіки реєстру", "Registry tweaks"),
        ["net_step_winsock"] = ("Скидання Winsock", "Winsock reset"),
        ["net_step_ipv4"] = ("Скидання IPv4", "IPv4 reset"),
        ["net_step_mtu"] = ("Налаштування MTU", "MTU tuning"),
        ["net_done"] = (
            "Готово. Перезавантажте ПК, щоб зміни набули чинності.",
            "Done. Restart the PC for the changes to take effect."),
        ["net_dns_done"] = ("DNS змінено.", "DNS changed."),
        ["net_mtu_done"] = ("MTU змінено.", "MTU changed."),
        ["net_done_errors"] = ("Завершено, помилок: {0}.", "Finished with {0} error(s)."),
        ["net_errors"] = ("Деякі мережеві кроки завершились помилкою.", "Some network steps failed.")
    };

    public static string T(string key) =>
        Table.TryGetValue(key, out var pair) ? (AppSettings.Language == "en" ? pair.En : pair.Uk) : key;
}
