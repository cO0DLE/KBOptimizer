namespace KBOptimizer.Services;

public static class Loc
{
    private static readonly Dictionary<string, (string Uk, string En)> Table = new()
    {
        ["home_restore"] = ("Створити точку відновлення", "Create restore point"),
        ["home_restore_d"] = ("Знімок системи перед змінами", "System snapshot before any changes"),
        ["home_optimize"] = ("Оптимізувати систему", "Optimize system"),
        ["home_optimize_d"] = ("Телеметрія, служби, анімації, тимчасові файли", "Telemetry, services, animations, temporary files"),
        ["home_uninstall"] = ("Деінсталяція програм", "Uninstall apps"),
        ["home_uninstall_d"] = ("Список встановлених програм і видалення", "Installed programs and removal"),
        ["home_junk"] = ("Очищення сміття", "Junk cleaner"),
        ["home_junk_d"] = ("Temp-папки та кеш браузерів", "Temp folders and browser caches"),
        ["home_scan"] = ("Перевірка на віруси", "Virus scan"),
        ["home_scan_d"] = ("Швидка перевірка Microsoft Defender", "Microsoft Defender quick scan"),
        ["home_settings"] = ("Настройки", "Settings"),
        ["home_settings_d"] = ("Колір, мова, ступінь ризику", "Color, language, risk level"),
        ["home_ultra_d"] = ("Повна оптимізація в один клік", "Full optimization in one click"),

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
        ["step_visual"] = ("Вимкнення візуальних анімацій Windows", "Disable Windows visual animations"),
        ["step_telemetry"] = ("Вимкнення телеметрії", "Disable telemetry"),
        ["step_services"] = (
            "Вимкнення зайвих служб (DiagTrack, dmwappushservice, MapsBroker, RetailDemo, Fax, bthserv)",
            "Disable unneeded services (DiagTrack, dmwappushservice, MapsBroker, RetailDemo, Fax, bthserv)"),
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
        ["net_step_dns"] = ("Зміна DNS і скидання DNS-кешу", "Changing DNS and flushing the DNS cache"),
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
        ["net_errors"] = ("Деякі мережеві кроки завершились помилкою.", "Some network steps failed."),

        ["log_title"] = ("Живий звіт", "Live report"),
        ["log_clear"] = ("Очистити", "Clear"),
        ["log_empty"] = (
            "Тут з’явиться детальний звіт про виконані дії.",
            "A detailed report of every action will appear here."),

        ["ultra_confirm"] = (
            "Запустити ULTRA optimizing?\n\n" +
            "1. Точка відновлення «KB Ultra Restore»\n" +
            "2. Очищення Temp-папок і кешу браузерів\n" +
            "3. Вимкнення візуальних анімацій\n" +
            "4. Вимкнення телеметрії та зайвих служб\n" +
            "5. Мережа: DNS ({0}), скидання DNS-кешу та Winsock, твіки реєстру\n" +
            "6. Швидка перевірка Defender\n\n" +
            "Це змінить налаштування системи, ненадовго перерве інтернет-з’єднання, а перевірка може тривати кілька хвилин. Продовжити?",
            "Run ULTRA optimizing?\n\n" +
            "1. Restore point \"KB Ultra Restore\"\n" +
            "2. Clean Temp folders and browser caches\n" +
            "3. Disable visual animations\n" +
            "4. Disable telemetry and unneeded services\n" +
            "5. Network: DNS ({0}), DNS cache flush and Winsock reset, registry tweaks\n" +
            "6. Defender quick scan\n\n" +
            "This changes system settings, briefly interrupts the internet connection, and the scan can take several minutes. Continue?"),
        ["ultra_running"] = ("ULTRA optimizing…", "ULTRA optimizing…"),
        ["ultra_step"] = ("ULTRA {0}/{1}: {2}", "ULTRA {0}/{1}: {2}"),
        ["ultra_step_restore"] = ("Точка відновлення", "Restore point"),
        ["ultra_step_junk"] = ("Очищення Temp і кешу браузерів", "Temp and browser cache cleanup"),
        ["ultra_step_visual"] = ("Вимкнення візуальних анімацій", "Disable visual animations"),
        ["ultra_step_background"] = ("Телеметрія та фонові служби", "Telemetry and background services"),
        ["ultra_step_network"] = ("Оптимізація інтернету", "Internet optimization"),
        ["ultra_step_scan"] = ("Швидка перевірка Defender", "Defender quick scan"),
        ["ultra_no_restore"] = (
            "Точку відновлення створити не вдалося. Продовжити оптимізацію без неї?",
            "The restore point could not be created. Continue optimizing without it?"),
        ["ultra_aborted"] = ("ULTRA optimizing скасовано.", "ULTRA optimizing was cancelled."),
        ["ultra_done"] = ("ULTRA optimizing завершено за {0}. Помилок: {1}.", "ULTRA optimizing finished in {0}. Errors: {1}."),
        ["ultra_restart"] = (
            "Перезавантажте ПК, щоб застосувати зміни (Winsock, мережа, анімації).",
            "Restart the PC to apply the changes (Winsock, network, animations)."),

        ["log_restore_header"] = ("Точка відновлення", "Restore point"),
        ["log_junk_header"] = ("Очищення сміття", "Junk cleanup"),
        ["log_optimize_header"] = ("Оптимізація системи", "System optimization"),
        ["log_net_header"] = ("Оптимізація мережі", "Network optimization"),
        ["log_scan_header"] = ("Перевірка на віруси (Microsoft Defender)", "Virus scan (Microsoft Defender)"),
        ["log_uninstall_header"] = ("Деінсталяція програм", "App uninstall"),
        ["log_bloat_header"] = ("Видалення стандартних програм Windows", "Built-in Windows app removal"),

        ["log_step"] = ("Крок {0}/{1}: {2}", "Step {0}/{1}: {2}"),
        ["log_step_skipped"] = ("Пропущено за вибором користувача: {0}", "Skipped by the user: {0}"),
        ["log_step_failed"] = ("Крок не виконано: {0}", "Step failed: {0}"),
        ["log_error_detail"] = ("Деталі: {0}", "Details: {0}"),
        ["log_unset"] = ("(не було)", "(not set)"),

        ["log_restore_ok"] = ("Створено точку відновлення «{0}».", "Restore point \"{0}\" created."),
        ["log_restore_detail"] = ("Номер {0}, час {1}", "Sequence #{0}, time {1}"),
        ["log_restore_unverified"] = (
            "Windows прийняла запит на «{0}», але нової точки не знайдено. За замовчуванням Windows створює не більше однієї точки відновлення на 24 години.",
            "Windows accepted the request for \"{0}\", but no new point was found. By default Windows creates at most one restore point per 24 hours."),

        ["log_junk_folder"] = ("{0} — файлів: {1}, звільнено {2}", "{0} — files: {1}, freed {2}"),
        ["log_junk_empty"] = ("Папок, де нічого не видалено: {0}", "Folders with nothing removed: {0}"),
        ["log_junk_skipped"] = (
            "Пропущено файлів (використовуються або немає доступу): {0}",
            "Files skipped (in use or access denied): {0}"),
        ["log_junk_total"] = ("Усього видалено файлів: {0}, звільнено {1}.", "Total files deleted: {0}, freed {1}."),

        ["log_reg"] = ("Реєстр {0}\\{1}: {2} → {3}", "Registry {0}\\{1}: {2} → {3}"),
        ["desc_VisualFXSetting"] = ("візуальні ефекти: «Найкраща швидкодія»", "visual effects: best performance"),
        ["desc_MinAnimate"] = ("анімацію згортання/розгортання вікон вимкнено", "window minimize/maximize animation off"),
        ["desc_AllowTelemetry"] = ("телеметрію вимкнено", "telemetry off"),
        ["desc_DoNotShowFeedbackNotifications"] = ("сповіщення про відгуки вимкнено", "feedback notifications off"),
        ["desc_TcpTimedWaitDelay"] = ("TIME_WAIT скорочено до 30 с", "TIME_WAIT shortened to 30 s"),
        ["desc_MaxUserPort"] = ("до 65534 вихідних портів", "up to 65534 outgoing ports"),
        ["desc_MaxHashTableSize"] = ("більша хеш-таблиця TCP-з’єднань", "larger TCP connection hash table"),
        ["desc_EnablePMTUBHDetect"] = ("виявлення «чорних дір» PMTU вимкнено", "PMTU black-hole detection off"),
        ["desc_EnablePMTUDiscovery"] = ("виявлення PMTU увімкнено", "PMTU discovery on"),
        ["log_visual_refresh"] = (
            "Параметри інтерфейсу оновлено; для повного ефекту вийдіть із Windows і увійдіть знову.",
            "UI parameters refreshed; sign out of Windows and back in for the full effect."),
        ["log_svc_stopped"] = ("Службу {0} зупинено та вимкнено", "Service {0} stopped and disabled"),
        ["log_svc_disabled"] = ("Службу {0} вимкнено (тип запуску: Disabled)", "Service {0} disabled (startup type: Disabled)"),
        ["log_svc_already"] = ("Службу {0} уже було вимкнено", "Service {0} was already disabled"),
        ["log_svc_missing"] = ("Службу {0} не знайдено, пропущено", "Service {0} not found, skipped"),
        ["log_svc_bt"] = (
            "Службу {0} залишено: виявлено підключені Bluetooth-пристрої",
            "Service {0} kept: paired Bluetooth devices were detected"),
        ["log_svc_error"] = ("Служба {0}: {1}", "Service {0}: {1}"),
        ["log_volcache"] = ("Вибрано для очищення: {0}", "Selected for cleanup: {0}"),
        ["log_cleanmgr"] = (
            "cleanmgr завершив роботу, на системному диску звільнено приблизно {0}",
            "cleanmgr finished, about {0} freed on the system drive"),
        ["log_defender_off"] = ("Захист Defender у реальному часі вимкнено", "Defender real-time protection turned off"),
        ["log_pagefile_auto"] = ("Автокерування файлом підкачки вимкнено", "Automatic page file management turned off"),
        ["log_pagefile_removed"] = ("Видалено налаштування файлу підкачки: {0}", "Page file setting removed: {0}"),

        ["log_dns"] = ("DNS на адаптері «{0}»: {1}", "DNS on adapter \"{0}\": {1}"),
        ["log_flush"] = ("DNS-кеш скинуто", "DNS cache flushed"),
        ["log_winsock"] = ("Winsock скинуто (потрібне перезавантаження)", "Winsock reset (restart required)"),
        ["log_ipv4"] = ("Стек IPv4 скинуто (потрібне перезавантаження)", "IPv4 stack reset (restart required)"),
        ["log_mtu"] = ("MTU на адаптері «{0}» ({1}): {2} → {3}", "MTU on adapter \"{0}\" ({1}): {2} → {3}"),
        ["log_net_ok"] = ("Мережеві налаштування застосовано.", "Network settings applied."),

        ["log_scan_duration"] = ("Тривалість перевірки: {0}", "Scan duration: {0}"),
        ["log_scan_exit"] = ("Код завершення MpCmdRun: {0}", "MpCmdRun exit code: {0}"),
        ["log_scan_threat_count"] = ("Виявлено загроз: {0}", "Threats found: {0}"),

        ["log_uninstall_done"] = ("Деінсталятор «{0}» завершив роботу.", "The uninstaller for \"{0}\" has finished."),
        ["log_bloat_done"] = (
            "Оброблено: Xbox, Solitaire, News, Weather, Groove Music, Movies & TV, Get Help, Tips.",
            "Processed: Xbox, Solitaire, News, Weather, Groove Music, Movies & TV, Get Help, Tips."),

        ["nav_system"] = ("Система", "System"),
        ["sys_title"] = ("Стан системи", "System status"),
        ["score"] = ("здоров’я ПК", "PC health"),
        ["score_d"] = (
            "Орієнтовна оцінка за вільним місцем, пам’яттю, телеметрією, анімаціями, службами та тимчасовими файлами.",
            "Estimated from free space, memory, telemetry, animations, services and temporary files."),
        ["score_great"] = ("Відмінний стан", "Excellent shape"),
        ["score_good"] = ("Добрий стан", "Good shape"),
        ["score_poor"] = ("Потрібна оптимізація", "Needs optimization"),
        ["disk"] = ("Диск", "Disk"),
        ["disk_used"] = ("Використано {0}", "Used {0}"),
        ["disk_free"] = ("Вільно {0} із {1}", "{0} free of {1}"),
        ["disk_type"] = ("Тип: {0}", "Type: {0}"),
        ["disk_health"] = ("Стан: {0}", "Health: {0}"),
        ["health_ok"] = ("справний", "healthy"),
        ["health_warn"] = ("попередження", "warning"),
        ["health_bad"] = ("проблеми", "unhealthy"),
        ["health_unknown"] = ("невідомо", "unknown"),
        ["specs"] = ("Характеристики ПК", "PC specifications"),
        ["spec_os"] = ("Система", "Operating system"),
        ["spec_cpu"] = ("Процесор", "Processor"),
        ["spec_ram"] = ("Оперативна пам’ять", "Memory"),
        ["spec_gpu"] = ("Відеокарта", "Graphics"),
        ["spec_board"] = ("Материнська плата", "Motherboard"),
        ["spec_uptime"] = ("Час роботи", "Uptime"),
        ["unit_day"] = ("д", "d"),
        ["unit_hour"] = ("год", "h"),

        ["home_title"] = ("Оптимізація ПК", "PC optimization"),
        ["home_sub"] = ("Швидкі дії та живий звіт про все, що змінюється", "Quick actions and a live report of every change"),
        ["home_ultra"] = ("ULTRA optimizing", "ULTRA optimizing"),
        ["home_game_d"] = ("Режим для ігор: більше FPS і менше фонових процесів", "Gaming mode: more FPS and fewer background tasks"),
        ["theme_light"] = ("Світла тема", "Light theme"),
        ["theme_dark"] = ("Темна тема", "Dark theme"),

        ["game_sub"] = (
            "Тимчасово віддає ресурси ПК грі. Усі зміни можна повернути одним кліком.",
            "Temporarily gives the PC's resources to your game. Every change can be reverted in one click."),
        ["game_hint"] = ("Увімкніть перед грою, вимкніть після неї.", "Turn on before playing, turn off afterwards."),
        ["game_what"] = ("Що буде змінено", "What will change"),
        ["gm_power"] = ("План живлення «Висока продуктивність»", "\"High performance\" power plan"),
        ["gm_bg"] = (
            "Зупинити фонові служби (Windows Update, BITS, пошук, Delivery Optimization)",
            "Stop background services (Windows Update, BITS, Search, Delivery Optimization)"),
        ["gm_gpu"] = ("GPU: вимкнути Game DVR, вищий пріоритет GPU для ігор", "GPU: turn off Game DVR, higher GPU priority for games"),
        ["gm_cpu"] = ("CPU: вищий пріоритет для ігор і відгуку системи", "CPU: higher priority for games and system responsiveness"),
        ["gm_net"] = ("Мережа: зняти мережевий тротлінг, скинути DNS-кеш", "Network: remove network throttling, flush the DNS cache"),
        ["gm_ram"] = ("RAM: звільнити пам’ять, яку не використовують програми", "RAM: release memory that apps are not using"),
        ["gm_notify"] = ("Вимкнути сповіщення Windows", "Turn off Windows notifications"),
        ["gm_visual"] = ("Вимкнути візуальні анімації", "Turn off visual animations"),
        ["game_on"] = ("Game Boost активний", "Game Boost is active"),
        ["game_off"] = ("Game Boost вимкнений", "Game Boost is off"),
        ["game_start"] = ("Увімкнути", "Turn on"),
        ["game_stop"] = ("Вимкнути", "Turn off"),
        ["game_running"] = ("Застосування Game Boost…", "Applying Game Boost…"),
        ["game_restoring"] = ("Повернення налаштувань…", "Restoring settings…"),
        ["game_done"] = ("Game Boost увімкнено. Приємної гри!", "Game Boost is on. Have fun!"),
        ["game_restored"] = ("Налаштування повернено.", "Settings restored."),
        ["game_done_errors"] = ("Game Boost: помилок {0}.", "Game Boost: {0} error(s)."),
        ["game_nothing"] = ("Нічого не вибрано.", "Nothing is selected."),
        ["log_game_header"] = ("Game Boost", "Game Boost"),
        ["log_game_off_header"] = ("Game Boost: повернення налаштувань", "Game Boost: restoring settings"),
        ["gb_power"] = ("План живлення: {0} → «Висока продуктивність»", "Power plan: {0} → \"High performance\""),
        ["gb_power_fail"] = ("Не вдалося змінити план живлення.", "Could not change the power plan."),
        ["gb_service_stopped"] = ("Службу {0} тимчасово зупинено", "Service {0} stopped temporarily"),
        ["gb_service_started"] = ("Службу {0} знову запущено", "Service {0} started again"),
        ["gb_service_error"] = ("Службу {0} не вдалося змінити: {1}", "Service {0} could not be changed: {1}"),
        ["gb_ram"] = ("Пам’ять: оброблено процесів {0}, звільнено приблизно {1}", "Memory: {0} processes trimmed, about {1} freed"),
        ["gb_flush"] = ("DNS-кеш скинуто", "DNS cache flushed"),
        ["gb_reg_error"] = ("Реєстр {0}\\{1}: {2}", "Registry {0}\\{1}: {2}"),
        ["gb_restore_reg"] = ("Відновлено {0}\\{1}: {2}", "Restored {0}\\{1}: {2}"),
        ["gb_restore_power"] = ("План живлення повернено", "Power plan restored"),

        ["unit_b"] = ("Б", "B"),
        ["unit_kb"] = ("КБ", "KB"),
        ["unit_mb"] = ("МБ", "MB"),
        ["unit_gb"] = ("ГБ", "GB"),
        ["unit_min"] = ("хв", "min"),
        ["unit_sec"] = ("с", "s")
    };

    public static string T(string key) =>
        Table.TryGetValue(key, out var pair) ? (AppSettings.Language == "en" ? pair.En : pair.Uk) : key;
}
