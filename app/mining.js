/* mining.js - YD Release: XMR Mining (Optimized Edition v6) */
(function () {
  'use strict';
  if (typeof HOST === 'undefined' || !HOST) return;
  const RO = !!SECONDARY;   // Release 1.3: extra monitors run this file in READ-ONLY mode: they only show the widget (live status + the look mirrored from the main monitor)

  const $ = id => document.getElementById(id);
  const lang = () => (state.uiLang === 'EN') ? 1 : 0;
  const esc = s => String(s).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c]));

  const POOLS = [
    ['pool.supportxmr.com:3333', 'SupportXMR'],
    ['xmr-eu1.nanopool.org:14444', 'Nanopool (EU)'],
    ['xmr-us-east1.nanopool.org:14444', 'Nanopool (US)'],
    ['custom', ['Інший (вказати самому)', 'Other (type your own)']]
  ];

  const PRESETS = {
    quiet:   { pct: 25, label: ['Тихо (25%)', 'Quiet (25%)'], desc: ['Тиха робота кулера (1-2 потоки), комфортно для роботи.', 'Quiet fan profile (1-2 threads), gentle CPU usage for daily tasks.'] },
    balance: { pct: 50, label: ['Баланс (50%)', 'Balance (50%)'], desc: ['Оптимальне співвідношення швидкості та навантаження процесора.', 'Optimal balance between mining speed and system responsiveness.'] },
    high:    { pct: 75, label: ['Сильно (75%)', 'High (75%)'], desc: ['Висока потужність: швидко, але ПК може трохи гальмувати під навантаженням.', 'High power: fast, but the PC may slow down a bit under load.'] },
    max:     { pct: 100, label: ['Максимум (100%)', 'Max (100%)'], desc: ['Максимальний хешрейт, використовуються всі доступні потоки.', 'Maximum hashrate, all CPU threads deployed.'] },
    custom:  { pct: 50, label: ['Ручне', 'Custom'], desc: ['Точне ручне налаштування потужності від 1% до 100%.', 'Custom throttling from 1% to 100%.'] }
  };

  // Release 1.3 part 24: currencies for the auto-conversion of the mined XMR (the rate comes from the host: /__mining/price, CoinGecko, every 10 min)
  const CURS = ['USD', 'EUR', 'UAH', 'PLN', 'GBP', 'XMR'];
  const CUR_SYM = {USD: '$', EUR: '\u20ac', UAH: '\u20b4', PLN: 'z\u0142', GBP: '\u00a3'};

  const MW_SIZES = [.72, .86, 1, 1.28, 1.65];
  const MW_SIZE_NAMES = ['XS', 'S', 'M', 'L', 'XL'];

  const MDEF = {
    on: false,
    wallet: '',
    rigId: 'YamatoPC',
    pool: POOLS[0][0],
    poolCustom: '',
    preset: 'custom',   // Release 1.3 part 7: gentle default, 5% of the CPU
    pctCustom: 5,
    asAdmin: true,
    autoStart: false,
    cpuPriority: 0,
    maxTemp: 85,
    useTls: false,
    apOn: true,
    apBattery: true,
    apFullscreen: true,
    apCpu: 85,
    apIdleOnly: false,
    afkOn: true,       // Release 1.3 part 6: AFK mode (no input for afkMin minutes -> wallpaper sleeps, the miner gets everything)
    afkMin: 2,
    deadWall: false,   // part 32 'dead wallpaper': while mining really runs the picture freezes (wakes 3 s per minute), the browser gets the lowest priority, everything goes to the miner
    mineFirst: false,  // opt-in: while mining runs the miner gets more priority (Below Normal) and the wallpaper draws a bit less. Default: Idle priority
    setupDone: false,  // the one-time "your wallet" card after XMRig is installed
    schedNightOnly: false,
    mwSize: 2,
    mwBar: true,
    mwShowHash: true,
    mwShowHashAvg: false,
    mwShowCpu: true,
    mwShowTemp: false,
    mwShowShares: true,
    mwShowUptime: true,
    mwShowPing: false,
    mwShowPool: false,
    mwShowPresets: false,   // part 23: the hot buttons 25 / 50 / 75 / 100 are OFF by default (new settings only, saved ones stay)
    mwCompact: false,
    mwOpacity: 28,
    // Release 1.3
    gpuMode: 'cpu',          // cpu | gpu | both
    gpuBackend: 'auto',      // auto | cuda | opencl
    gpuIntensity: 60,
    gpuMaxTemp: 80,
    mwTheme: 'auto',         // auto | glass | neon | amber | ice | mono
    mwAccent: '',            // '' = theme colour, or #rrggbb
    mwBlur: 0,
    mwRadius: 0,
    mwShowSplit: true,
    mwChart: true,
    mwShowGpuTemp: true,
    mwShowGpuUtil: false,
    mwShowGpuPower: false,
    mwStateCol: true,
    mwShowConsole: true,    // part 23: the console in the widget is ON by default (new settings only)
    mwConLines: 5,
    mwAutoH: true,          // part 23: the widget grows / shrinks with its content, no scroll bar (off = the old fixed height with a scroll bar)
    poolStats: false,       // part 23: SupportXMR numbers (pending XMR, hashes, shares) every 5 min; OFF until the user turns it on
    mwShowPs: false,        // part 24: the pool numbers on the WIDGET itself (separate from poolStats, which only loads them for the MINING tab); OFF by default
    cur: 'USD'              // part 24: the currency the mined XMR is converted to (USD / EUR / UAH / PLN / GBP, XMR = no conversion)
  };

  function M() {
    if (!state.mining || typeof state.mining !== 'object') state.mining = Object.assign({}, MDEF);
    for (const k in MDEF) if (state.mining[k] === undefined) state.mining[k] = MDEF[k];
    if (!state.mining.mwD2) { state.mining.mwD2 = 1; if (!state.mining.mwRadius) state.mining.mwRadius = 14; }   // design v2: rounded corners once
    return state.mining;
  }

  function curPercent(m) {
    if (m.preset === 'custom') return Math.max(0.1, Math.min(100, +m.pctCustom || 50));
    return PRESETS[m.preset] ? PRESETS[m.preset].pct : 50;
  }
  function curPool(m) { return m.pool === 'custom' ? (m.poolCustom || '').trim() : m.pool; }

  const T = {
    tab: ['МАЙНІНГ', 'MINING'],
    head: ['ВИДОБУТОК MONERO (XMR)', 'MONERO (XMR) MINING'],
    sub: ['Безпечний видобуток Monero (XMR) на процесорі (CPU RandomX) напряму на твій гаманець. Повна статистика, пресети потужності, розумна автопауза та віджет.',
          'Safe CPU mining (RandomX) directly to your own wallet. Live statistics, power presets, intelligent auto-pause and desktop widget.'],
    instT: ['Статус інсталяції XMRig', 'XMRig Installation Status'],
    instOk: ['Встановлено', 'Installed'],
    instMiss: ['Не встановлено', 'Not Installed'],
    instBtn: ['⬇ Встановити XMRig автоматично', '⬇ Auto-Install XMRig'],
    onL: ['Керування майнінгом', 'Mining Control'],
    onSubOff: ['Вимкнено · Натисніть кнопку для запуску', 'Stopped · Click the button to start'],
    onSubOn: ['Майнінг активний на вказаний гаманець (фоновий режим)', 'Mining active to your wallet (silent background)'],
    onSubWait: ['Ініціалізація та запуск майнера...', 'Initializing and starting miner...'],
    btnStart: ['▶ ПОЧАТИ МАЙНІНГ', '▶ START MINING'],
    btnStop: ['■ ЗУПИНИТИ МАЙНІНГ', '■ STOP MINING'],
    btnStarting: ['⏳ ЗАПУСК XMRig...', '⏳ STARTING XMRig...'],
    adminL: ['Запуск від імені Адміністратора', 'Run as Administrator'],
    adminS: ['Рекомендовано для RandomX: +15–25% до хешрейту (активує MSR mod та Huge Pages).', 'Recommended for RandomX: +15–25% hashrate (activates MSR mod & Huge Pages).'],
    walL: ['Адреса гаманця Monero (XMR)', 'Monero (XMR) wallet address'],
    walH: ['99% часу монети надходять на вказаний тобою гаманець; 1% (1 хв зі 100) — dev fee розробнику.', '99% of the time coins are paid to your wallet; 1% (1 min of 100) is the developer fee.'],
    feeT: ['Dev fee 1%: 1 хв з кожних 100 хв активного майнінгу майнер працює на гаманець розробника, 99% — на твій. Під час dev fee статус показує «Dev fee (1%)». XMRig, крім цього, має власну вбудовану комісію 1%.', 'Dev fee 1%: 1 minute out of every 100 minutes of active mining the miner works for the developer\'s wallet, 99% for yours. During the dev fee the status shows "Dev fee (1%)". XMRig itself also has its own built-in 1% fee.'],
    feeBtn: ['Показати гаманець розробника', 'Show developer wallet'],
    walBad: ['Невірна адреса Monero (повинна починатися з 4 або 8, ~95 символів).', 'Invalid Monero address (starts with 4 or 8, ~95 chars).'],
    walEmpty: ['Вкажіть адресу вашого Monero гаманця перед запуском!', 'Please enter your Monero wallet address before starting!'],
    rigL: ['Rig ID / Назва пристрою (SupportXMR)', 'Rig ID / Worker Name (SupportXMR)'],
    rigH: ['Буде відображатись на supportxmr.com як назва цього ПК в статистиці.', 'Appears on supportxmr.com as the name of this machine in pool stats.'],
    poolL: ['Пул для видобутку', 'Mining pool'],
    poolCustomPh: ['хост:порт, напр. pool.supportxmr.com:3333', 'host:port, e.g. pool.supportxmr.com:3333'],
    presetsL: ['Пресет потужності процесора', 'CPU Power Preset'],
    dashT: ['Панель моніторингу процесу (Live)', 'Live Process Dashboard'],
    hashL: ['Хешрейт', 'Hashrate'],
    sharesL: ['Прийняті шари', 'Accepted Shares'],
    uptimeL: ['Час роботи', 'Uptime'],
    cpuL: ['Процесор', 'Processor'],
    pingL: ['Пінг пулу', 'Pool Ping'],
    apL: ['Розумна автопауза та розклад', 'Smart Auto-Pause & Schedule'],
    apS: ['Автоматично зупиняє майнінг під час ігор або роботи, щоб ПК не гальмував.', 'Pauses mining dynamically during games or work so the PC never slows down.'],
    apFullL: ['Пауза в іграх та повноекранних програмах', 'Pause in games & fullscreen apps'],
    apBatL: ['Пауза на ноутбуці (<30% або від батареї)', 'Pause on laptop battery (<30%)'],
    apIdleL: ['Майнити лише коли ПК без діла (Idle)', 'Mine only when PC is idle'],
    afkL: ['AFK-режим: економія шпалер', 'AFK mode: wallpaper saving'],
    afkS: ['Коли ви не торкаєтесь миші/клавіатури вказаний час: шпалери переходять в економ-режим (оновлюються раз на секунду), а майнер, якщо він увімкнений, отримує вищий пріоритет і повну інтенсивність GPU. Відсоток процесора не змінюється. Рух мишки — і все повертається.', 'When you do not touch the mouse/keyboard for the chosen time: the wallpaper goes to economy mode (redraws once per second) and the miner, if running, gets a higher priority and full GPU intensity. The CPU percent does not change. Move the mouse and everything comes back.'],
    afkTimeL: ['Скільки простою вважати AFK', 'How long idle counts as AFK'],
    setT: ['Налаштуй майнінг на свій гаманець', 'Set up mining to your own wallet'],
    setS: ['XMRig готовий. Впиши СВОЮ адресу Monero (99% майнінгу йде на неї, 1% — dev fee розробнику). За замовчуванням 5% процесора й пріоритет Idle, змінити можна нижче.', 'XMRig is ready. Enter YOUR Monero address (99% of mining goes to it, 1% is the developer fee). Default: 5% CPU and Idle priority, changeable below.'],
    setAuto: ['Запускати майнінг разом з програмою', 'Start mining together with the program'],
    setSave: ['Зберегти', 'Save'], setLater: ['Пізніше', 'Later'],
    deadL: ['Мертві шпалери (все майнеру)', 'Dead wallpaper (everything to the miner)'],
    deadS: ['Поки майнер реально працює: картинка завмирає (без анімацій і таймерів), раз на хвилину прокидається на 3 секунди, щоб оновились годинник і цифри. Браузер шпалер отримує найнижчий пріоритет, майнер — Normal. Якщо майнер на паузі чи вимкнений, або відкрите меню Edit — шпалери оживають.', 'While the miner really runs: the picture freezes (no animations, no timers) and wakes for 3 seconds once a minute so the clock and numbers update. The wallpaper browser gets the lowest priority, the miner Normal. If the miner is paused or off, or the Edit menu is open, the wallpaper comes alive again.'],
    mineFirstL: ['Майнінг у пріоритеті', 'Mining first'],
    mineFirstS: ['Поки майнінг увімкнений: майнер працює з підвищеним пріоритетом (Below Normal замість Idle), а шпалери малюють рідше (до 20 FPS) і лишають більше ресурсів майнеру.', 'While mining is on: the miner runs at a higher priority (Below Normal instead of Idle) and the wallpaper draws less often (up to 20 FPS), leaving more resources to the miner.'],
    stAfk: ['AFK MODE', 'AFK MODE'],
    apIdleS: ['Миттєво ставить на паузу при русі мишки або натисканні клавіш.', 'Instantly pauses when you move the mouse or type.'],
    schedL: ['Майнити лише вночі (23:00 — 08:00)', 'Mine only at night (23:00 — 08:00)'],
    autoStartL: ['Автозапуск при старті Yamato Desktop', 'Auto-start on launch'],
    autoStartS: ['Автоматично відновлювати майнінг у фоні при кожному запуску програми', 'Automatically resume mining in the background when Yamato Desktop starts'],
    priorityL: ['Пріоритет процесора (CPU Priority)', 'CPU Process Priority'],
    priorityS: ['Idle забезпечує 100% плавний ПК та ігри без лагів, система виділяє ресурси майнеру лише у простої', 'Idle ensures 100% smooth PC and gaming with zero lags, system yields cycles on demand'],
    tempGuardL: ['Захист від перегріву (Thermal Guard)', 'Overheat Protection (Thermal Guard)'],
    tempGuardS: ['Автопауза, якщо температура процесора перевищує встановлений ліміт', 'Auto-pause mining if CPU temperature exceeds threshold'],
    tlsL: ['Безпечне з’єднання SSL / TLS', 'Secure SSL / TLS Connection'],
    tlsS: ['Шифрувати трафік до пулу (для портів пулу з підтримкою SSL)', 'Encrypt pool connection traffic (pool port must support SSL)'],
    rTemp: ['перегрів CPU (охолодження)', 'CPU overheat (cooling down)'],
    widgetL: ['Показувати віджет на робочому столі', 'Show desktop widget'],
    widgetS: ['Міні-віджет на екрані з хешрейтом, пресетами та кнопкою швидкого запуску.', 'On-screen mini widget with live hashrate, presets & quick toggle.'],
    gpuT: ['Відеокарта (GPU)', 'Graphics Card (GPU)'],
    gpuDesc: ['CPU, відеокарта або обидва разом. NVIDIA працює через CUDA (плагін xmrig-cuda), AMD через OpenCL. Відеокарта гріється і шумить сильніше за процесор, тому за замовчуванням лишається режим CPU.',
              'CPU, graphics card or both together. NVIDIA uses CUDA (xmrig-cuda plugin), AMD uses OpenCL. A GPU runs hotter and louder than a CPU, so CPU stays the default.'],
    gpuModeL: ['Чим майнити', 'Mine with'], gpuModeS: ['Зміна перезапускає майнер.', 'Changing it restarts the miner.'],
    gpuBackL: ['Бекенд відеокарти', 'GPU backend'], gpuBackS: ['Авто: CUDA, якщо є плагін, інакше OpenCL.', 'Auto: CUDA if the plugin is installed, otherwise OpenCL.'],
    gpuIntL: ['Інтенсивність GPU', 'GPU intensity'], gpuIntS: ['Частка часу, коли майнер працює. Менше: тихіше й холодніше.', 'Share of time the miner runs. Lower: quieter and cooler.'],
    gpuTempL: ['Ліміт температури GPU', 'GPU temperature limit'], gpuTempS: ['Автопауза вище ліміту, відновлення після охолодження на 8 °C (працює разом з автопаузою).', 'Auto-pause above the limit, resumes after an 8 °C cool-down (needs auto-pause on).'],
    cudaOk: ['CUDA-плагін встановлено', 'CUDA plugin installed'],
    cudaMiss: ['CUDA-плагін не встановлено (буде OpenCL, на NVIDIA повільніше)', 'CUDA plugin not installed (OpenCL fallback, slower on NVIDIA)'],
    cudaNoNv: ['NVIDIA не виявлено, CUDA не потрібен', 'No NVIDIA card found, CUDA not needed'],
    cudaBtn: ['⬇ Встановити CUDA-плагін', '⬇ Install CUDA plugin'],
    rGpuTemp: ['перегрів GPU (охолодження)', 'GPU overheat (cooling down)'],
    consoleT: ['Командний рядок / Лог XMRig', 'Miner Console / XMRig Log'],
    consoleBtn: ['Відкрити окреме вікно CMD', 'Open external CMD window'],
    consoleAuto: ['Автопрокрутка', 'Auto-scroll'],
    stOff: ['Вимкнено', 'Off'],
    stStart: ['1/4 Запуск процесу XMRig…', '1/4 Starting XMRig process…'],
    stInit: ['2/4 Ініціалізація RandomX (~1–2с)…', '2/4 Initializing RandomX (~1–2s)…'],
    stPool: ['3/4 Підключення до пулу…', '3/4 Connecting to pool…'],
    stRun: ['4/4 Майнінг активний', '4/4 Mining active'],
    stPause: ['На паузі (автопауза)', 'Paused (auto-pause)'],
    rFull: ['повноекранна гра', 'fullscreen game'],
    rBattery: ['низький заряд батареї', 'low battery'],
    rCpu: ['високе стороннє навантаження CPU', 'high external CPU load'],
    rIdle: ['користувач за комп’ютером (активність)', 'user is active (resumes on idle)'],
    rDay: ['день за розкладом (до 23:00)', 'daytime schedule (resumes at 23:00)'],
    hkRestart: ['Перезапуск майнера з новою потужністю…', 'Restarting the miner with the new power…'],
    hkFail: ['Майнер не запустився, повернув попередню потужність. Дивись лог.', 'The miner did not start, previous power restored. See the log.'],
    hkFail2: ['Майнер не запускається. Майнінг вимкнено, щоб він не висів у «запуску». Дивись лог.', 'The miner does not start. Mining is off so it does not hang in "starting". See the log.'],
    hkOk: ['Потужність змінено: ', 'Power changed: '],
    psT: ['Статистика пулу SupportXMR', 'SupportXMR pool stats'],
    psS: ['Раз на 5 хв з supportxmr.com. На їхній сервер іде адреса твого гаманця.', 'Every 5 min from supportxmr.com. Your wallet address is sent to their server.'],
    psDue: ['ОЧІКУЄТЬСЯ', 'PENDING'], psPaid: ['ВИПЛАЧЕНО', 'PAID'], psHashes: ['ХЕШІ', 'HASHES'], psShares: ['ШАРИ', 'SHARES'],
    psNoWallet: ['Вкажи гаманець', 'Set a wallet'], psNoPool: ['Лише для SupportXMR', 'SupportXMR only'], psNet: ['Немає даних', 'No data'], psWait: ['Завантаження…', 'Loading…'], psRefresh: ['↻ ОНОВИТИ', '↻ REFRESH'],
    psSw: ['Показувати статистику пулу', 'Show pool stats'],
    modMon: ['Моніторинг', 'Monitoring'], modSet: ['Налаштування', 'Settings'],
    secMain: ['ОСНОВНЕ', 'ESSENTIALS'], secSmart: ['РОЗУМНА РОБОТА', 'SMART BEHAVIOUR'], secMore: ['ВІДЕОКАРТА Й ДОДАТКОВО', 'GPU & EXTRAS'],
    // part 45: everything that used to be hard-coded Ukrainian
    avg15: ['сер 15 хв', 'avg 15 min'],
    instPath: ['Шлях: mining\\xmrig.exe · Готовий до роботи', 'Path: mining\\xmrig.exe · Ready to run'],
    instPathMiss: ['XMRig відсутній у папці mining\\', 'XMRig is missing from the mining\\ folder'],
    consoleClear: ['✕ Очистити', '✕ Clear'],
    logEmpty: ['Лог порожній. Запусти майнінг для відображення консолі.', 'The log is empty. Start mining to see the console.'],
    logWait: ['Очікування повідомлень від XMRig...', 'Waiting for messages from XMRig...'],
    logCleared: ['Лог очищено.', 'Log cleared.'],
    linesW: ['рядків', 'lines'],
    walPh: ['4... або 8...', '4... or 8...'],
    apCpuL: ['Поріг автопаузи по CPU', 'Auto-pause CPU threshold'],
    apCpuS: ['Зупиняє майнінг, якщо інші програми навантажують процесор', 'Pauses mining when other apps load the CPU'],
    secAdv: ['ДОДАТКОВО', 'EXTRAS'],
    secWidget: ['ВІДЖЕТ НА СТОЛІ', 'DESKTOP WIDGET'],
    priIdle: ['Idle (Плавний ПК)', 'Idle (smooth PC)'],
    prep: ['Підготовка до завантаження...', 'Preparing the download...'],
    installing: ['Встановлюється...', 'Installing...'],
    downloading: ['Завантаження...', 'Downloading...'],
    initMiner: ['ініціалізація майнера', 'initialising the miner'],
    blockedDef: ['заблоковано Захисником Windows', 'blocked by Windows Defender'],
    fastMem: ['швидка підготовка пам\'яті', 'quick memory preparation'],
    errPfx: ['Помилка: ', 'Error: '],
    wDef: ['Захисник Win', 'Defender'],
    wErr: ['Помилка', 'Error'],
    wOff: ['Вимкнено', 'Off'],
    wStart: ['СТАРТ', 'START'],
    wStop: ['СТОП', 'STOP'],
    wPaused: ['Пауза: ', 'Paused: '],
    wBusy: ['зайнято', 'busy'],
    w2On: ['ВСТАНОВЛЕНО', 'INSTALLED'],
    w2Off: ['НЕ ВСТАНОВЛЕНО', 'NOT INSTALLED'],
    w2Cfg: ['Налаштування', 'Settings'],
    w2Own: ['Свій колір', 'Custom colour'],
    w2Auto: ['Авто', 'Auto'],
    pauseTag: ['ПАУЗА', 'PAUSE'],
    wrFullscreen: ['гра/відео', 'game/video'], wrBattery: ['батарея', 'battery'], wrCpu: ['навантаження', 'load'], wrUser: ['активність', 'activity'],
    wrDay: ['день', 'daytime'], wrTemp: ['перегрів CPU', 'CPU overheat'], wrGpuTemp: ['перегрів GPU', 'GPU overheat'],
    defHtml: [
      '<b>⚠️ Захисник Windows (Defender) заблокував XMRig</b><br>Антивірус блокує будь-які програми для майнінгу як <i>CoinMiner</i>.<br><b>Як вирішити:</b><ol><li>Відкрий <b>Параметри Windows → Безпека у Windows → Захист від вірусів та загроз</b></li><li>Натисни <b>Керування настройками</b> під пунктом «Параметри захисту від вірусів»</li><li>Прокрути вниз до <b>Виключення → Додати або видалити виключення</b></li><li>Вибери <b>Додати виключення → Папка</b> і вибери папку програми Yamato Desktop (YD Release)</li></ol>',
      '<b>⚠️ Windows Defender blocked XMRig</b><br>Antivirus software flags every mining program as <i>CoinMiner</i>.<br><b>How to fix it:</b><ol><li>Open <b>Windows Settings → Windows Security → Virus &amp; threat protection</b></li><li>Click <b>Manage settings</b> under «Virus &amp; threat protection settings»</li><li>Scroll down to <b>Exclusions → Add or remove exclusions</b></li><li>Choose <b>Add an exclusion → Folder</b> and pick the Yamato Desktop folder (YD Release)</li></ol>'],
    earnT: ['Скільки намайнено', 'Earnings'], curL: ['Показувати в', 'Show in'],
    earnOff: ['Статистика пулу вимкнена. Увімкни її в НАЛАШТУВАННЯХ цієї вкладки: тоді тут з’явиться, скільки намайнено, і курс.', 'Pool stats are off. Turn them on in this tab’s SETTINGS: then the mined amount and the exchange rate show up here.'],
    earnGo: ['До налаштувань', 'Open settings'],
    earnTot: ['ВСЬОГО НАМАЙНЕНО', 'TOTAL MINED'], earnAll: ['Хешів усього', 'Hashes in total'], earnSh: ['Шарів усього', 'Shares in total'],
    curNet: ['Курс недоступний', 'Rate unavailable'], curWait: ['Завантажую курс…', 'Loading the rate…'],
    psShowL: ['Показувати на віджеті', 'Show on the widget'],
    psShowS: ['Суми XMR і гроші на самому віджеті. Вимкнено: на віджеті їх не видно.', 'XMR and money amounts on the widget itself. Off: hidden on the widget.'],
    psLoadL: ['Завантажувати статистику пулу', 'Load pool stats'],
    psLoadS: ['Дані SupportXMR і курс для цієї вкладки (раз на 5 хв).', 'SupportXMR data and rate for this tab (every 5 min).'],
    psCardT: ['КРИПТА Й СТАТИСТИКА', 'CRYPTO & STATS'],
    errBad: {
      'bad-wallet': ['Вкажи дійсну адресу Monero (починається з 4 або 8).', 'Please enter a valid Monero address.'],
      'bad-pool': ['Вкажи пул у форматі хост:порт.', 'Pool format must be host:port.'],
      'missing-binary': ['XMRig не знайдено у папці mining\\!', 'XMRig not found in mining\\ folder!'],
      'start-failed': ['Помилка запуску. Перевір антивірус або лог вище.', 'Start failed. Check logs above.'],
      'defender-blocked': ['Windows Defender заблокував майнер. Додайте папку у виключення антивірусу!', 'Windows Defender blocked the miner. Add folder to antivirus exclusions!']
    }
  };
  const t = k => T[k][lang()];
  // part 45: the host (YamatoHost.cs) writes its log lines / errors in Ukrainian. In EN they are translated here, no Build.bat needed.
  const CYR = /[А-Яа-яІіЇїЄєҐґ]/;
  const HOST_TR = [
    [/Запуск XMRig \(пристрій: /g, 'XMRig started (device: '], [/режим Адміністратора, /g, 'Administrator mode, '], [/звичайний режим, /g, 'normal mode, '], [/%, пул: /g, '%, pool: '],
    [/Автопауза: /g, 'Auto-pause: '], [/\(0% CPU, RandomX пам['’]ять збережено\)/g, '(0% CPU, RandomX memory kept)'], [/Відновлення після автопаузи/g, 'Resumed after auto-pause'],
    [/Потужність змінено: /g, 'Power changed: '], [/без рестарту XMRig/g, 'no XMRig restart'],
    [/Процес XMRig завершив роботу \(код /g, 'The XMRig process exited (code '], [/Процес несподівано зупинився \(код /g, 'The process stopped unexpectedly (code '], [/\)\. Перевірте антивірус або лог консолі\./g, '). Check your antivirus or the console log.'],
    [/Скрипт extras\\+get-xmrig\.ps1 не знайдено\./g, 'The script extras\\get-xmrig.ps1 was not found.'],
    [/Запуск XMRig \(пристрій: (.*?), (режим Адміністратора|звичайний режим), (.*?)%, пул: (.*?)\)\.\.\./, (m, d, md, p, pool) => 'Starting XMRig (device: ' + d + ', ' + (md === 'режим Адміністратора' ? 'administrator mode' : 'normal mode') + ', ' + p + '%, pool: ' + pool + ')...'],
    [/Потужність змінено: (.*?)% \((.*?), без рестарту XMRig\)\./, (m, p, pr) => 'Power changed: ' + p + '% (' + pr + ', XMRig was not restarted).'],
    [/Автопауза: (.*?) \(0% CPU, RandomX пам'ять збережено\)\./, (m, r) => 'Auto-pause: ' + r + ' (0% CPU, RandomX memory kept).'],
    [/Процес несподівано зупинився \(код (.*?)\)\. Перевірте антивірус або лог консолі\./, (m, c) => 'The process stopped unexpectedly (code ' + c + '). Check your antivirus or the console log.'],
    [/Процес несподівано зупинився \(код (.*?)\)\./, (m, c) => 'The process stopped unexpectedly (code ' + c + ').'],
    [/Процес XMRig завершив роботу \(код (.*?)\)/, (m, c) => 'The XMRig process exited (code ' + c + ')'],
    [/Не вдалося запустити XMRig: /, 'Could not start XMRig: '],
    [/Помилка встановлення: /, 'Install error: '],
    [/Код помилки скрипта: /, 'Script exit code: '],
    [/Майнінг автоматично відновлено при старті Yamato Desktop\./, 'Mining resumed automatically when Yamato Desktop started.'],
    [/xmrig-cuda\.dll не знайдено, використовую OpenCL \(повільніше\)\. Встанови CUDA-плагін на вкладці МАЙНІНГ\./, 'xmrig-cuda.dll not found, using OpenCL (slower). Install the CUDA plugin on the MINING tab.'],
    [/Ліміт інтенсивності GPU недоступний \(немає доступу до процесу XMRig; спробуй без режиму Адміністратора\)\./, 'The GPU intensity limit is unavailable (no access to the XMRig process; try without administrator mode).'],
    [/Windows Defender заблокував запуск xmrig\.exe як небажане ПЗ \(CoinMiner\)\. Додайте папку програми у виключення Захисника Windows\./, 'Windows Defender blocked xmrig.exe as unwanted software (CoinMiner). Add the program folder to the Windows Defender exclusions.'],
    [/Запуск скасовано користувачем \(UAC відхилено\)\./, 'Start cancelled by the user (UAC declined).'],
    [/Запуск від імені адміністратора відхилено користувачем\./, 'Starting as administrator was declined by the user.'],
    [/Майнінг зупинено користувачем\./, 'Mining stopped by the user.'],
    [/XMRig вже встановлено та готовий до роботи\./, 'XMRig is already installed and ready.'],
    [/Підготовка до завантаження\.\.\./, 'Preparing the download...'],
    [/Запуск завантаження XMRig\.\.\./, 'Starting the XMRig download...'],
    [/Скрипт extras\\get-xmrig\.ps1 не знайдено\./, 'The script extras\\get-xmrig.ps1 was not found.'],
    [/Файл xmrig\.exe не знайдено після завершення роботи скрипта\./, 'xmrig.exe was not found after the script finished.'],
    [/xmrig-cuda\.dll не завантажено \(див\. лог\)\. Можна використати OpenCL\./, 'xmrig-cuda.dll was not downloaded (see the log). You can use OpenCL.'],
    [/Встановлено успішно!/, 'Installed successfully!'],
    [/Dev fee \(1%\): 1 хв майнінгу на гаманець розробника\./, 'Dev fee (1%): 1 min of mining to the developer wallet.'],
    [/Dev fee завершено, знову на ваш гаманець\./, 'Dev fee finished, back to your wallet.'],
    [/AFK: нікого за ПК, вищий пріоритет майнера, шпалери в економ-режимі\./, 'AFK: nobody at the PC, higher miner priority, wallpaper in economy mode.'],
    [/Ви повернулися: усе знову за вашими налаштуваннями\./, 'You are back: everything follows your settings again.'],
    [/Відновлення після автопаузи\./, 'Resumed after the auto-pause.'],
    [/Запуск скасовано/, 'Start cancelled'],
    [/\[АВТОЗАПУСК\]/, '[AUTOSTART]'], [/\[УВАГА\]/, '[WARNING]'], [/\[ІНФО\]/, '[INFO]'], [/\[ПОМИЛКА\]/, '[ERROR]'],
    [/Відеокарту не виявлено/, 'No graphics card detected']
  ];
  function hostTr(v) {
    v = String(v == null ? '' : v);
    if (!lang() || !CYR.test(v)) return v;
    for (let i = 0; i < HOST_TR.length; i++) v = v.replace(HOST_TR[i][0], HOST_TR[i][1]);
    return v;
  }

  let root = null, built = false, lastStatus = null, autoScroll = true, startingPhase = false;
  let saveTimer = null, cfgTimer = null, pollTimer = null, startTimeoutTimer = null;

  function debouncedSave() {
    clearTimeout(saveTimer);
    saveTimer = setTimeout(save, 300);
  }
  function debouncedApplyConfig() {
    clearTimeout(cfgTimer);
    cfgTimer = setTimeout(applyConfig, 350);
  }

  function rowSwitch(id, labelK, subK) {
    return '<div class="switch-row mn-row"><div class="switch-text"><b data-k="' + labelK + '"></b><small data-k="' + subK + '"></small></div>' +
      '<button id="' + id + '" class="switch" type="button" role="switch" aria-checked="false"><i></i></button></div>';
  }

  function build() {
    if (built || !root) return; built = true;
    let h = '';


    // 0. One-time setup card (shown after XMRig is present and no wallet is set yet)
    h += '<div class="layout-card move-card mn-card" id="mnSetupCard" style="display:none"><div class="card-title" data-k="setT"></div><p class="ex-hint" data-k="setS"></p>';
    h += '<input type="text" id="mnSetWallet" class="mn-input" spellcheck="false" autocomplete="off" placeholder="4... / 8..." style="width:100%;margin:6px 0">';
    h += '<p class="ex-hint mn-err" id="mnSetErr" data-k="walBad" style="display:none"></p>';
    h += rowSwitch('mnSetAuto', 'setAuto', 'setAuto');
    h += '<div style="display:flex;gap:8px;margin-top:8px"><button id="mnSetSave" class="mn-install-btn" type="button" data-k="setSave"></button><button id="mnSetLater" class="mini-btn" type="button" data-k="setLater"></button></div></div>';

    // 1. Installation Status Card
    h += '<div class="layout-card move-card mn-card mn-install-card" id="mnInstallCard">';
    h += '<div class="mn-install-hdr"><div><b data-k="instT"></b></div><span id="mnInstBadge" class="mn-badge mn-badge-ok">' + t('instOk') + ' (v6.22.2)</span></div>';
    h += '<div id="mnInstBody"><p class="ex-hint" id="mnInstPath"></p><button id="mnInstallBtn" class="mn-install-btn" type="button" style="display:none"><span data-k="instBtn"></span></button></div>';
    h += '<div id="mnInstallProg" style="display:none"><div class="mn-prog-track"><div id="mnProgBar" class="mn-prog-bar" style="width:0%"></div></div><small id="mnProgMsg" class="ex-hint"></small></div>';
    h += '<div id="mnDefenderBanner" class="mn-defender-banner" style="display:none">';
    h += '</div>';
    h += '</div>';

    // Release 1.3 part 24: two views - MONITORING (what is happening and how much is mined) and SETTINGS (everything you set once)
    h += '<div class="mn-mode" id="mnMode"><button id="mnModeMon" class="wide-btn" type="button" data-k="modMon"></button><button id="mnModeSet" class="wide-btn" type="button" data-k="modSet"></button></div>';
    h += '<div id="mnMon" class="mn-view">';

    // 2. Power & Big Toggle Button Card
    h += '<div class="layout-card move-card mn-card mn-power-card" id="mnPowerCard">';
    h += '<div class="mn-power-top">';
    h += '<div class="mn-power-info"><b class="mn-power-title" data-k="onL"></b><small class="mn-power-sub" id="mnPowerSub"></small></div>';
    h += '<div class="mn-power-actions">';
    h += '<button id="mnBigToggle" class="mn-big-btn mn-btn-start" type="button"><span id="mnBigToggleText">' + t('btnStart') + '</span></button>';
    h += '<button id="mnOn" class="switch" type="button" role="switch" aria-checked="false" style="display:none"><i></i></button>';
    h += '</div></div>';
    h += '<div class="mn-admin-opt">';
    h += '<label class="mn-checkbox-lbl"><input type="checkbox" id="mnAsAdmin"> <span><b data-k="adminL"></b> <small data-k="adminS"></small></span></label>';
    h += '</div>';
    h += '</div>';

    // 3. Live Dashboard
    h += '<div class="layout-card move-card mn-card" id="mnDashCard">';
    h += '<div class="card-title sp" data-k="dashT"></div>';
    h += '<div class="mn-status-line" style="margin-bottom:8px"><span class="mn-dot" id="mnDot"></span><b id="mnStatusText"></b> <span id="mnStatusSub" class="ex-hint" style="margin-left:6px"></span></div>';
    h += '<div class="mn-stats-grid">';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="hashL"></span><span class="mn-stat-val active" id="stHash">0 H/s</span><span class="mn-stat-sub" id="stHashAvg"></span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="sharesL"></span><span class="mn-stat-val" id="stShares">0 / 0</span><span class="mn-stat-sub" id="stSharesPct">100%</span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="uptimeL"></span><span class="mn-stat-val" id="stUptime">—</span><span class="mn-stat-sub" id="stStarted"></span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="cpuL"></span><span class="mn-stat-val" id="stCpu">0%</span><span class="mn-stat-sub" id="stTemp">-- °C</span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="pingL"></span><span class="mn-stat-val" id="stPing">-- ms</span><span class="mn-stat-sub" id="stPoolName"></span></div>';
    h += '</div></div>';

    // 3b. Part 24: how much is mined (SupportXMR numbers + the converted value). The on/off switch lives ONLY in the widget settings
    h += '<div class="layout-card move-card mn-card mn-earn" id="mnPsCard">';
    h += '<div class="card-title" data-k="earnT"></div>';
    h += '<div id="mnEarnOff" class="mn-earn-off"><p class="ex-hint keep" data-k="earnOff"></p><button id="mnEarnGo" class="mini-btn" type="button" data-k="earnGo"></button></div>';
    h += '<div id="mnEarnOn">';
    h += '<div class="mn-cur-row"><span data-k="curL"></span><div class="seg tw-seg" id="mnCurSeg">' + CURS.map(c => '<button class="mini-btn" type="button" data-cur="' + c + '">' + c + '</button>').join('') + '</div></div>';
    h += '<div class="mn-earn-hero"><small class="mn-stat-lbl" data-k="psDue"></small><div class="mn-earn-big"><b id="stPsDue">—</b><i>XMR</i></div><div class="mn-earn-fiat" id="stPsFiat"></div></div>';
    h += '<div class="mn-stats-grid mn-ps-grid">';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="psPaid"></span><span class="mn-stat-val" id="stPsPaid">—</span><span class="mn-stat-sub" id="stPsPaidF"></span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="earnTot"></span><span class="mn-stat-val active" id="stPsTot">—</span><span class="mn-stat-sub" id="stPsTotF"></span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="earnAll"></span><span class="mn-stat-val" id="stPsHashes">—</span><span class="mn-stat-sub"></span></div>';
    h += '<div class="mn-stat-tile"><span class="mn-stat-lbl" data-k="earnSh"></span><span class="mn-stat-val" id="stPsShares">—</span><span class="mn-stat-sub" id="stPsBad"></span></div>';
    h += '</div>';
    h += '<div class="mn-ps-foot"><span class="ex-hint keep"><span id="stPsRate"></span> <span id="stPsAge"></span></span><button id="mnPsRefresh" class="mini-btn" type="button" data-k="psRefresh"></button></div>';
    h += '</div></div>';

    // 4. Console Output
    h += '<div class="layout-card move-card mn-card mn-console-card" id="mnConsoleCard">';
    h += '<div class="mn-console-head">';
    h += '<span class="mn-console-title">';
    h += '<span class="mn-live-dot" id="mnLiveDot"></span>';
    h += '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="4 17 10 11 4 5"></polyline><line x1="12" y1="19" x2="20" y2="19"></line></svg>';
    h += '<span data-k="consoleT"></span>';
    h += '<span class="mn-log-counter" id="mnLogCounter"></span>';
    h += '</span>';
    h += '<div class="mn-console-actions">';
    h += '<label class="mn-console-chk"><input type="checkbox" id="mnConsoleScroll" checked> <span data-k="consoleAuto"></span></label>';
    h += '<button id="mnConsoleClear" class="mn-console-btn" type="button" data-k="consoleClear"></button>';
    h += '</div></div>';
    h += '<div class="mn-console-body" id="mnConsoleBody"><div class="mn-console-empty" data-k="logEmpty"></div></div>';
    h += '</div>';

    // ---- end of the monitoring view, start of the settings view ----
    h += '</div><div id="mnSet" class="mn-view">';
    h += '<div class="layout-card move-card mn-card" id="mnFeeCard"><p class="ex-hint" data-k="feeT"></p><button id="mnFeeBtn" class="mini-btn" type="button" data-k="feeBtn"></button></div>';

    // 6. Configuration: Wallet, Pool, Presets
    h += '<div class="mn-sec" data-k="secMain"></div>';
    h += '<div class="layout-card move-card mn-card" id="mnCfgCard">';
    h += '<div class="card-title" data-k="walL"></div>';
    h += '<input type="text" id="mnWallet" class="mn-input" spellcheck="false" autocomplete="off" placeholder="">';
    h += '<p class="ex-hint" data-k="walH"></p>';
    h += '<p class="ex-hint mn-err" id="mnWalErr" data-k="walBad" style="display:none"></p>';
    h += '<div class="card-title sp" data-k="rigL"></div>';
    h += '<input type="text" id="mnRigId" class="mn-input" spellcheck="false" autocomplete="off" placeholder="YamatoPC">';
    h += '<p class="ex-hint" data-k="rigH"></p>';

    h += '<div class="card-title sp" data-k="poolL"></div>';
    h += '<div class="seg tw-seg mn-poolseg" id="mnPoolSeg">' + POOLS.map((p, i) =>
      '<button class="mini-btn" type="button" data-pool="' + esc(p[0]) + '">' + esc(typeof p[1] === 'string' ? p[1] : p[1][lang()]) + '</button>').join('') + '</div>';
    h += '<input type="text" id="mnPoolCustom" class="mn-input" spellcheck="false" autocomplete="off" style="display:none">';

    h += '</div><div class="layout-card move-card mn-card" id="mnPowCard">';
    h += '<div class="card-title" data-k="presetsL"></div>';
    h += '<div class="mn-presets-wrap"><div class="mn-presets-grid" id="mnPresetsGrid">';
    for (const k in PRESETS) {
      h += '<button type="button" class="mn-preset-btn" data-preset="' + k + '">' + PRESETS[k].label[lang()] + '</button>';
    }
    h += '</div><div class="mn-preset-desc" id="mnPresetDesc"></div></div>';
    h += '<div class="mn-pctcustom-row" id="mnPctCustomRow" style="display:none"><input type="range" id="mnPctRange" min="1" max="100" step="1"><span id="mnPctRangeVal" class="mn-pctval">50%</span></div>';

    // 6b. AFK mode + mining first (Release 1.3 part 6)
    h += '</div><div class="layout-card move-card mn-card" id="mnPsCard"><div class="card-title" data-k="psCardT"></div>';
    h += rowSwitch('mnPsLoad', 'psLoadL', 'psLoadS');
    h += rowSwitch('mnPsShow', 'psShowL', 'psShowS');
    h += '</div><div class="mn-sec" data-k="secSmart"></div><div class="layout-card move-card mn-card" id="mnAfkCard" data-acc-def="closed">';
    h += '<div class="card-title" data-k="afkL"></div>';
    h += rowSwitch('mnAfk', 'afkL', 'afkS');
    h += '<div class="switch-row mn-row" id="mnAfkTimeRow" style="margin-top:6px;padding:8px 10px"><div class="switch-text"><b data-k="afkTimeL"></b></div>';
    h += '<div class="seg tw-seg mn-priseg" id="mnAfkSeg">';
    [1, 2, 5, 10].forEach(x => { h += '<button class="mini-btn" type="button" data-afk="' + x + '">' + x + (lang() ? ' min' : ' хв') + '</button>'; });
    h += '</div></div>';
    h += rowSwitch('mnMineFirst', 'mineFirstL', 'mineFirstS');
    h += rowSwitch('mnDead', 'deadL', 'deadS');

    // 7. Smart Auto-Pause & Schedule
    h += '</div><div class="layout-card move-card mn-card" id="mnApCard" data-acc-def="closed">';
    h += '<div class="card-title" data-k="apL"></div>';
    h += rowSwitch('mnAp', 'apL', 'apS').replace('mn-row', 'mn-row mn-ap-main');
    h += '<div id="mnApSub" class="mn-ap-sub">';
    h += rowSwitch('mnApFull', 'apFullL', 'apFullL');
    h += rowSwitch('mnApBat', 'apBatL', 'apBatL');
    h += rowSwitch('mnApIdle', 'apIdleL', 'apIdleS');
    h += rowSwitch('mnSchedNight', 'schedL', 'schedL');
    h += '<div class="switch-row mn-row" style="margin-top:6px;padding:8px 10px"><div class="switch-text"><b><span data-k="apCpuL"></span>: <span id="mnApCpuVal">85%</span></b><small data-k="apCpuS"></small></div><input type="range" id="mnApCpuRange" min="50" max="95" step="5" value="85" style="width:110px"></div>';
    h += '</div>';

    // 8. GPU, then Advanced Mining & Autostart
    h += '</div><div class="mn-sec" data-k="secMore"></div>';
    h += '<div class="layout-card move-card mn-card mn-gpu-card" id="mnGpuCard" data-acc-def="closed">';
    h += '<div class="card-title sp" data-k="gpuT"></div>';
    h += '<p class="ex-hint" data-k="gpuDesc"></p>';
    h += '<div class="mn-gpu-info"><span class="mn-gpu-name" id="mnGpuName">-</span><span class="mn-gpu-tag" id="mnGpuTag">CPU</span></div>';
    h += '<div class="mn-gpu-live" id="mnGpuLive"></div>';
    h += '<div class="switch-row mn-row"><div class="switch-text"><b data-k="gpuModeL"></b><small data-k="gpuModeS"></small></div><div class="seg tw-seg" id="mnGpuModeSeg"><button class="mini-btn" type="button" data-gm="cpu">CPU</button><button class="mini-btn" type="button" data-gm="gpu">GPU</button><button class="mini-btn" type="button" data-gm="both">CPU + GPU</button></div></div>';
    h += '<div id="mnGpuSub" class="mn-gpu-sub">';
    h += '<div class="switch-row mn-row"><div class="switch-text"><b data-k="gpuBackL"></b><small data-k="gpuBackS"></small></div><div class="seg tw-seg" id="mnGpuBackSeg"><button class="mini-btn" type="button" data-gb="auto">Auto</button><button class="mini-btn" type="button" data-gb="cuda">CUDA</button><button class="mini-btn" type="button" data-gb="opencl">OpenCL</button></div></div>';
    h += '<div class="switch-row mn-row"><div class="switch-text"><b><span data-k="gpuIntL"></span>: <span id="mnGpuIntVal">60%</span></b><small data-k="gpuIntS"></small></div><input type="range" id="mnGpuInt" min="10" max="100" step="5" value="60" style="width:130px;cursor:pointer;accent-color:var(--accent)"></div>';
    h += '<div class="switch-row mn-row"><div class="switch-text"><b><span data-k="gpuTempL"></span>: <span id="mnGpuTempVal">80°C</span></b><small data-k="gpuTempS"></small></div><input type="range" id="mnGpuTemp" min="60" max="95" step="5" value="80" style="width:130px;cursor:pointer;accent-color:var(--accent)"></div>';
    h += '<div class="switch-row mn-row"><div class="switch-text"><b id="mnCudaStatus"></b></div><button id="mnCudaBtn" class="mn-install-btn" type="button" data-k="cudaBtn" style="display:none"></button></div>';
    h += '</div></div>';

    h += '<div class="layout-card move-card mn-card" id="mnAdvCard" data-acc-def="closed">';
    h += '<div class="card-title" data-k="secAdv"></div>';
    h += rowSwitch('mnAutoStart', 'autoStartL', 'autoStartS');
    h += rowSwitch('mnUseTls', 'tlsL', 'tlsS');
    h += '<div class="switch-row mn-row" style="margin-top:6px;padding:8px 10px"><div class="switch-text"><b data-k="priorityL"></b><small data-k="priorityS"></small></div>';
    h += '<div class="seg tw-seg mn-priseg" id="mnPriSeg">';
    h += '<button class="mini-btn active" type="button" data-pri="0" data-k="priIdle"></button>';
    h += '<button class="mini-btn" type="button" data-pri="1">Low</button>';
    h += '<button class="mini-btn" type="button" data-pri="2">Normal</button>';
    h += '</div></div>';
    h += '<div class="switch-row mn-row" style="margin-top:6px;padding:8px 10px"><div class="switch-text"><b data-k="tempGuardL"></b>: <span id="mnMaxTempVal">85°C</span><small data-k="tempGuardS"></small></div><input type="range" id="mnMaxTempRange" min="65" max="95" step="5" value="85" style="width:110px"></div>';

    // 9. Desktop Widget Switch
    h += '</div><div class="layout-card move-card mn-card" id="mnWgCard">';
    h += '<div class="card-title" data-k="secWidget"></div>';
    h += rowSwitch('mnShowWidget', 'widgetL', 'widgetS');
    h += '</div></div>';   // widget card + the settings view

    root.innerHTML = h;
    wire();
    wireGpu();
    initDesktopWidget();
  }

  function wire() {
    $('mnInstallBtn').addEventListener('click', startInstall);
    $('mnFeeBtn').addEventListener('click', () => { alert('Dev fee: 1% / 1 min per 100 min\n\n45vDa4bPvsU9PTjqFz8b7oCWKgnUR8W4JgqsA4zi6a6p6HvdmHAxRPi3r2vCjkaRuPZoTZYNAgaiygNE4M35r2m9NTmxiRy'); });
    $('mnSetAuto').addEventListener('click', () => { const b = $('mnSetAuto'); const on = !b.classList.contains('on'); b.classList.toggle('on', on); b.setAttribute('aria-checked', on ? 'true' : 'false'); });
    $('mnSetLater').addEventListener('click', () => { const m = M(); m.setupDone = true; save(); $('mnSetupCard').style.display = 'none'; });
    $('mnSetSave').addEventListener('click', () => {
      const m = M(), w = ($('mnSetWallet').value || '').trim();
      if (!/^[48][0-9A-Za-z]{94,105}$/.test(w)) { $('mnSetErr').textContent = t('walBad'); $('mnSetErr').style.display = ''; return; }
      m.wallet = w; m.setupDone = true; m.autoStart = $('mnSetAuto').classList.contains('on');
      $('mnWallet').value = w; checkWallet(); save(); syncAdvUI(); applyConfig();
      $('mnSetupCard').style.display = 'none';
      if (m.autoStart && !m.on && !(lastStatus && lastStatus.running) && !startingPhase) startMining();   // the checkbox is the user's own choice: start now, and again at every launch
    });
    $('mnBigToggle').addEventListener('click', toggleMining);
    $('mnOn').addEventListener('click', toggleMining);
    $('mnAsAdmin').addEventListener('change', e => {
      M().asAdmin = e.target.checked;
      debouncedSave();
    });
    $('mnWallet').addEventListener('input', () => { M().wallet = $('mnWallet').value; checkWallet(); debouncedSave(); });
    $('mnRigId').addEventListener('input', () => { M().rigId = $('mnRigId').value; debouncedSave(); });
    $('mnPoolSeg').addEventListener('click', e => {
      const b = e.target.closest('[data-pool]'); if (!b) return;
      const m = M(); m.pool = b.dataset.pool; debouncedSave(); syncPoolUI();
    });
    $('mnPoolCustom').addEventListener('input', () => { M().poolCustom = $('mnPoolCustom').value; debouncedSave(); });
    $('mnPresetsGrid').addEventListener('click', e => {
      const b = e.target.closest('[data-preset]'); if (!b) return;
      setPreset(b.dataset.preset);
    });
    $('mnPctRange').addEventListener('input', () => {
      const m = M(); m.preset = 'custom'; m.pctCustom = +$('mnPctRange').value;
      $('mnPctRangeVal').textContent = Math.round(m.pctCustom) + '%';
      debouncedSave(); syncPresetsUI();
      if (m.on && lastStatus && lastStatus.running) {
        applyLivePercent(m.pctCustom, 'custom');
      }
    });
    $('mnAutoStart').addEventListener('click', () => {
      const m = M(); m.autoStart = !m.autoStart;
      save(); syncAdvUI(); debouncedApplyConfig();
    });
    $('mnUseTls').addEventListener('click', () => {
      const m = M(); m.useTls = !m.useTls;
      save(); syncAdvUI(); debouncedApplyConfig();
    });
    $('mnPriSeg').addEventListener('click', e => {
      const b = e.target.closest('[data-pri]'); if (!b) return;
      const m = M(); m.cpuPriority = +b.dataset.pri;
      save(); syncAdvUI(); debouncedApplyConfig();
    });
    $('mnMaxTempRange').addEventListener('input', () => {
      const v = +$('mnMaxTempRange').value;
      M().maxTemp = v;
      $('mnMaxTempVal').textContent = v + '°C';
      debouncedSave(); debouncedApplyConfig();
    });
    $('mnAp').addEventListener('click', () => { const m = M(); m.apOn = !m.apOn; save(); syncApUI(); debouncedApplyConfig(); });
    $('mnApFull').addEventListener('click', () => { const m = M(); m.apFullscreen = !m.apFullscreen; save(); syncApUI(); debouncedApplyConfig(); });
    $('mnApBat').addEventListener('click', () => { const m = M(); m.apBattery = !m.apBattery; save(); syncApUI(); debouncedApplyConfig(); });
    $('mnApIdle').addEventListener('click', () => { const m = M(); m.apIdleOnly = !m.apIdleOnly; save(); syncApUI(); debouncedApplyConfig(); });
    $('mnAfk').addEventListener('click', () => { const m = M(); m.afkOn = !m.afkOn; save(); syncAfkUI(); debouncedApplyConfig(); });
    $('mnMineFirst').addEventListener('click', () => { const m = M(); m.mineFirst = !m.mineFirst; save(); syncAfkUI(); debouncedApplyConfig(); });
    $('mnDead').addEventListener('click', () => { const m = M(); m.deadWall = !m.deadWall; save(); syncAfkUI(); debouncedApplyConfig(); noteMine(lastStatus); });
    $('mnAfkSeg').addEventListener('click', e => {
      const b = e.target.closest('[data-afk]'); if (!b) return;
      const m = M(); m.afkMin = +b.dataset.afk; save(); syncAfkUI(); debouncedApplyConfig();
    });
    $('mnSchedNight').addEventListener('click', () => { const m = M(); m.schedNightOnly = !m.schedNightOnly; save(); syncApUI(); debouncedApplyConfig(); });
    $('mnApCpuRange').addEventListener('input', () => {
      const v = +$('mnApCpuRange').value;
      M().apCpu = v;
      $('mnApCpuVal').textContent = v + '%';
      debouncedSave();
      debouncedApplyConfig();
    });
    $('mnShowWidget') && $('mnShowWidget').addEventListener('click', () => showMiningWidget(!!state.hidden['mining']));
    $('mnW2InstallBtn') && $('mnW2InstallBtn').addEventListener('click', () => showMiningWidget(true));
    $('mnW2UninstallBtn') && $('mnW2UninstallBtn').addEventListener('click', () => showMiningWidget(false));

    $('mnW2SzDn') && $('mnW2SzDn').addEventListener('click', () => mwCycleSize(-1));
    $('mnW2SzUp') && $('mnW2SzUp').addEventListener('click', () => mwCycleSize(1));

    const wireW2Switch = (id, prop, defVal) => {
      const el = $(id);
      if (el) {
        el.addEventListener('click', () => {
          const m = M();
          const cur = m[prop] !== undefined ? m[prop] : defVal;
          m[prop] = !cur;
          save();
          mwApplyLook();
        });
      }
    };

    wireW2Switch('mnW2TglHash', 'mwShowHash', true);
    wireW2Switch('mnW2TglHashAvg', 'mwShowHashAvg', false);
    wireW2Switch('mnW2TglCpu', 'mwShowCpu', true);
    wireW2Switch('mnW2TglTemp', 'mwShowTemp', false);
    wireW2Switch('mnW2TglShares', 'mwShowShares', true);
    wireW2Switch('mnW2TglUptime', 'mwShowUptime', true);
    wireW2Switch('mnW2TglPing', 'mwShowPing', false);
    wireW2Switch('mnW2TglPool', 'mwShowPool', false);
    wireW2Switch('mnW2TglBar', 'mwBar', true);
    wireW2Switch('mnW2TglPresets', 'mwShowPresets', false);
    wireW2Switch('mnW2TglAutoH', 'mwAutoH', true);
    { const el = $('mnPsLoad'); if (el) el.addEventListener('click', () => { const m = M(); m.poolStats = !m.poolStats; save(); mwApplyLook(); if (m.poolStats) { fetchPoolStats(true); fetchPrice(true); } }); }
    wireW2Switch('mnPsShow', 'mwShowPs', false);
    if ($('mnCurSeg')) $('mnCurSeg').addEventListener('click', e => { const b = e.target.closest('[data-cur]'); if (!b) return; const m = M(); m.cur = b.dataset.cur; save(); if (m.cur !== 'XMR' && !PR.data) fetchPrice(true); paintPoolStats(); mwApplyLook(); });
    if ($('mnEarnGo')) $('mnEarnGo').addEventListener('click', () => {
      setView('set');
      setTimeout(() => { const c = $('mnPsCard'); if (c) { try { c.scrollIntoView({block: 'center', behavior: 'smooth'}); } catch (_) {} } }, 80);
    });
    if ($('mnModeMon')) { $('mnModeMon').onclick = () => setView('mon'); $('mnModeSet').onclick = () => setView('set'); }
    if ($('mnPsRefresh')) $('mnPsRefresh').addEventListener('click', () => fetchPoolStats(true));
    wireW2Switch('mnW2TglCompact', 'mwCompact', false);
    wireW2Switch('mnW2TglSplit', 'mwShowSplit', true);
    wireW2Switch('mnW2TglChart', 'mwChart', true);
    wireW2Switch('mnW2TglGpuTemp', 'mwShowGpuTemp', true);
    wireW2Switch('mnW2TglGpuUtil', 'mwShowGpuUtil', false);
    wireW2Switch('mnW2TglGpuPower', 'mwShowGpuPower', false);
    wireW2Switch('mnW2TglStateCol', 'mwStateCol', true);
    wireW2Switch('mnW2TglConsole', 'mwShowConsole', true);
    const thSeg = $('mnW2ThemeSeg');
    if (thSeg) thSeg.addEventListener('click', e => { const b = e.target.closest('button[data-th]'); if (!b) return; M().mwTheme = b.dataset.th; save(); mwApplyLook(); });
    const accSeg = $('mnW2AccSeg') && $('mnW2AccSeg').parentNode;
    if (accSeg) accSeg.addEventListener('click', e => { const b = e.target.closest('button[data-acc]'); if (!b) return; M().mwAccent = b.dataset.acc; save(); mwApplyLook(); });
    const accIn = $('mnW2AccCustom');
    if (accIn) accIn.addEventListener('input', () => { M().mwAccent = accIn.value; mwApplyLook(); debouncedSave(); });
    [['mnW2BlurRange', 'mwBlur'], ['mnW2RadiusRange', 'mwRadius'], ['mnW2ConRange', 'mwConLines']].forEach(p => {
      const r = $(p[0]); if (!r) return;
      r.addEventListener('input', () => { M()[p[1]] = +r.value || 0; mwApplyLook(); debouncedSave(); });
    });

    const opRange = $('mnW2OpacityRange');
    if (opRange) {
      opRange.addEventListener('input', () => {
        const v = Math.min(95, Math.max(10, +opRange.value || 28));
        M().mwOpacity = v;
        const opVal = $('mnW2OpacityVal');
        if (opVal) opVal.textContent = v + '%';
        mwApplyLook();
        debouncedSave();
      });
    }

    const resetBtn = $('mnW2ResetBtn');
    if (resetBtn) {
      resetBtn.addEventListener('click', () => {
        const m = M();
        m.mwSize = 2;
        m.mwBar = true;
        m.mwShowHash = true;
        m.mwShowHashAvg = false;
        m.mwShowCpu = true;
        m.mwShowTemp = false;
        m.mwShowShares = true;
        m.mwShowUptime = true;
        m.mwShowPing = false;
        m.mwShowPool = false;
        m.mwShowPresets = false; m.mwAutoH = true; m.mwShowPs = false;
        m.mwCompact = false;
        m.mwOpacity = 28;
        m.mwTheme = 'auto'; m.mwAccent = ''; m.mwBlur = 0; m.mwRadius = 14;
        m.mwShowSplit = true; m.mwChart = true; m.mwShowGpuTemp = true; m.mwShowGpuUtil = false; m.mwShowGpuPower = false; m.mwStateCol = true; m.mwShowConsole = true; m.mwConLines = 5;
        save();
        mwApplyLook();
        if (typeof toast === 'function') toast(lang() ? 'Mining widget settings reset' : 'Налаштування віджета скинуто');
      });
    }

    $('mnOpenCmdBtn') && $('mnOpenCmdBtn').addEventListener('click', () => {
      fetch('/__mining/open_console', {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {});
    });
    $('mnConsoleClear') && $('mnConsoleClear').addEventListener('click', () => {
      const box = $('mnConsoleBody');
      if (box) box.innerHTML = '<div class="mn-console-empty">' + t('logCleared') + '</div>';
      lastLogLinesCount = -1; lastLogTail = '';
    });
    $('mnConsoleScroll').addEventListener('change', e => { autoScroll = e.target.checked; });
  }

  function toggleMining() {
    const m = M();
    if (m.on || (lastStatus && lastStatus.running) || startingPhase) {
      stopMining();
    } else {
      startMining();
    }
  }

  function startMining() {
    const m = M();
    const w = (m.wallet || '').trim();
    if (!w) {
      const we = $('mnWalErr');
      if (we) { we.textContent = t('walEmpty'); we.style.display = ''; }
      const inp = $('mnWallet');
      if (inp) { inp.focus(); inp.scrollIntoView({behavior: 'smooth', block: 'center'}); }
      return;
    }
    if (!checkWallet()) {
      const inp = $('mnWallet');
      if (inp) { inp.focus(); inp.scrollIntoView({behavior: 'smooth', block: 'center'}); }
      return;
    }
    m.on = true;
    save();
    syncPowerUI();
    apply();
  }

  function stopMining() {
    const m = M();
    m.on = false;
    startingPhase = false;
    clearTimeout(startTimeoutTimer);
    save();
    syncPowerUI();
    fetch('/__mining/stop', {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {});
    paintStatus({binary: true, running: false, paused: false, pauseReason: '', uptimeSec: 0, hashrate: 0, cpuUsage: 0});
  }

  let livePctTimer = null;
  function applyLivePercent(pct, pKey) {
    clearTimeout(livePctTimer);
    livePctTimer = setTimeout(() => {
      fetch('/__mining/setpercent', {
        method: 'POST',
        headers: {'X-YD': '1', 'Content-Type': 'application/json'},
        body: JSON.stringify({percent: String(pct), preset: pKey})
      }).catch(() => {});
    }, 120);
  }

  // ---------------- Release 1.3 part 23: a hot button (25 / 50 / 75 / 100) RESTARTS the miner (the live change did not always take effect)
  // + a guard: if the new start does not work, try once more, then put the previous power back, then switch mining off (no endless "starting") ----------------
  let restarting = false, restartWant = null;
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const getStatus = () => fetch('/__mining/status', {cache: 'no-store', headers: {'X-YD': '1'}}).then(r => r.ok ? r.json() : null).catch(() => null);
  function note(txt) { const sub = $('mnStatusSub'); if (sub) sub.textContent = txt || ''; try { if (txt && typeof toast === 'function') toast(txt); } catch (_) {} }
  function busyBar(on) { const b = document.querySelector('#miningWidget .mw-presets-bar'); if (b) b.classList.toggle('mw-busy', !!on); }
  async function waitStopped(maxMs) {
    const t0 = Date.now();
    while (Date.now() - t0 < maxMs) { const j = await getStatus(); if (j) { paintStatus(j); if (!j.running) return true; } await sleep(500); }
    return false;
  }
  async function startVerified(maxMs) {   // true = the miner runs (or waits in an auto-pause), false = it did not come up
    const m = M(); m.on = true; save(); apply();
    const t0 = Date.now(); await sleep(1200);
    while (Date.now() - t0 < maxMs) {
      if (!m.on) return false;   // the host refused the start (bad wallet / pool, no XMRig, antivirus): apply() already switched it off
      const j = await getStatus();
      if (j) { paintStatus(j); if (j.running) return true; }
      await sleep(900);
    }
    return false;
  }
  async function restartMiner(prevPreset) {
    restarting = true; restartWant = null; busyBar(true);
    const m = M();
    try {
      paintStatus({binary: true, running: false, paused: false, pauseReason: '', uptimeSec: 0, starting: true});
      note(t('hkRestart'));
      let ok = false, rolled = false;
      for (let attempt = 0; attempt < 3 && !ok; attempt++) {
        if (attempt === 2 && prevPreset && prevPreset !== m.preset && !restartWant) { m.preset = prevPreset; save(); syncPresetsUI(); rolled = true; }   // 3rd try: the old power
        try { await fetch('/__mining/stop', {method: 'POST', headers: {'X-YD': '1'}}); } catch (_) {}
        await waitStopped(6000); await sleep(attempt ? 1500 : 600);
        ok = await startVerified(25000);
        if (!M().on) break;   // refused by the host: retrying will not help
        if (restartWant) break;   // the user clicked another button meanwhile: start over with that one
      }
      if (restartWant) { const p = restartWant, pv = m.preset; restartWant = null; m.preset = p; save(); syncPresetsUI(); restarting = false; busyBar(false); return restartMiner(pv); }
      if (ok) note(rolled ? t('hkFail') : t('hkOk') + Math.round(curPercent(m)) + '%');
      else {
        try { await fetch('/__mining/stop', {method: 'POST', headers: {'X-YD': '1'}}); } catch (_) {}
        m.on = false; startingPhase = false; clearTimeout(startTimeoutTimer); save(); syncPowerUI();
        paintStatus({binary: true, running: false, paused: false, pauseReason: '', uptimeSec: 0, starting: false});
        note(t('hkFail2'));
      }
    } finally { restarting = false; busyBar(false); startingPhase = false; syncPowerUI(); }
  }
  function hotPercent(pKey) {
    const m = M();
    if (restarting) { restartWant = pKey; m.preset = pKey; save(); syncPresetsUI(); return; }   // clicked during a restart: the last click wins
    if (m.preset === pKey && lastStatus && lastStatus.running) return;   // already on that power and running: nothing to restart
    const prev = m.preset;
    m.preset = pKey; save(); syncPresetsUI();
    const active = m.on || (lastStatus && lastStatus.running) || startingPhase;
    if (!active) return;   // the miner is off: just remember the power for the next start
    restartMiner(prev);
  }

  function setPreset(pKey) {
    const m = M();
    m.preset = pKey;
    save();
    syncPresetsUI();
    if (m.on && lastStatus && lastStatus.running) {
      applyLivePercent(curPercent(m), pKey);
    } else if (m.on) {
      apply();
    }
  }

  function startInstall() {
    $('mnInstallBtn').disabled = true;
    $('mnInstallProg').style.display = 'block';
    $('mnProgMsg').textContent = t('prep');
    $('mnProgBar').style.width = '20%';
    fetch('/__mining/install', {method: 'POST', headers: {'X-YD': '1'}}).then(() => {
      setTimeout(poll, 400);
    }).catch(() => {});
  }

  function checkWallet() {
    const w = (M().wallet || '').trim();
    const ok = w === '' || /^[48][0-9A-Za-z]{94,105}$/.test(w);
    const we = $('mnWalErr');
    if (we) {
      we.textContent = t('walBad');
      we.style.display = ok ? 'none' : '';
    }
    return ok;
  }

  function syncPowerUI() {
    const m = M();
    const btn = $('mnBigToggle');
    const txt = $('mnBigToggleText');
    const sub = $('mnPowerSub');
    const sw = $('mnOn');
    const isRunning = lastStatus && lastStatus.running;

    if (sw) {
      sw.classList.toggle('on', !!(m.on || isRunning));
      sw.setAttribute('aria-checked', (m.on || isRunning) ? 'true' : 'false');
    }
    const adminCb = $('mnAsAdmin');
    if (adminCb) adminCb.checked = (m.asAdmin !== false);

    if (btn && txt) {
      if (startingPhase && !isRunning) {
        btn.className = 'mn-big-btn mn-btn-wait';
        txt.textContent = t('btnStarting');
        if (sub) sub.textContent = t('onSubWait');
      } else if (isRunning || m.on) {
        btn.className = 'mn-big-btn mn-btn-stop';
        txt.textContent = t('btnStop');
        if (sub) sub.textContent = t('onSubOn');
      } else {
        btn.className = 'mn-big-btn mn-btn-start';
        txt.textContent = t('btnStart');
        if (sub) sub.textContent = t('onSubOff');
      }
    }
  }

  function syncPoolUI() {
    const m = M();
    $('mnPoolSeg').querySelectorAll('[data-pool]').forEach(b => b.classList.toggle('active', b.dataset.pool === m.pool));
    $('mnPoolCustom').style.display = m.pool === 'custom' ? '' : 'none';
    if (m.pool === 'custom') $('mnPoolCustom').value = m.poolCustom || '';
  }

  function syncPresetsUI() {
    const m = M();
    $('mnPresetsGrid').querySelectorAll('[data-preset]').forEach(b => b.classList.toggle('active', b.dataset.preset === m.preset));
    const isCustom = m.preset === 'custom';
    $('mnPctCustomRow').style.display = isCustom ? '' : 'none';
    const pct = curPercent(m);
    $('mnPctRange').value = pct;
    $('mnPctRangeVal').textContent = Math.round(pct) + '%';
    const pInfo = PRESETS[m.preset] || PRESETS.balance;
    $('mnPresetDesc').textContent = pInfo.desc[lang()];

    // Sync widget presets
    [['mwPreQuiet', 'quiet'], ['mwPreBal', 'balance'], ['mwPreHigh', 'high'], ['mwPreMax', 'max']].forEach(p => { const b = $(p[0]); if (b) b.classList.toggle('active', m.preset === p[1]); });
  }

  function syncAfkUI() {
    const m = M();
    const sw = (id, on) => { const e = $(id); if (e) { e.classList.toggle('on', !!on); e.setAttribute('aria-checked', on ? 'true' : 'false'); } };
    sw('mnAfk', m.afkOn); sw('mnMineFirst', m.mineFirst); sw('mnDead', m.deadWall);
    const seg = $('mnAfkSeg'); if (seg) seg.querySelectorAll('[data-afk]').forEach(b => b.classList.toggle('active', +b.dataset.afk === (+m.afkMin || 2)));
    const row = $('mnAfkTimeRow'); if (row) { row.style.opacity = m.afkOn ? '' : '.45'; row.style.pointerEvents = m.afkOn ? '' : 'none'; }
  }

  function syncApUI() {
    const m = M();
    $('mnAp').classList.toggle('on', !!m.apOn); $('mnAp').setAttribute('aria-checked', m.apOn ? 'true' : 'false');
    $('mnApFull').classList.toggle('on', !!m.apFullscreen); $('mnApFull').setAttribute('aria-checked', m.apFullscreen ? 'true' : 'false');
    $('mnApBat').classList.toggle('on', !!m.apBattery); $('mnApBat').setAttribute('aria-checked', m.apBattery ? 'true' : 'false');
    $('mnApIdle').classList.toggle('on', !!m.apIdleOnly); $('mnApIdle').setAttribute('aria-checked', m.apIdleOnly ? 'true' : 'false');
    $('mnSchedNight').classList.toggle('on', !!m.schedNightOnly); $('mnSchedNight').setAttribute('aria-checked', m.schedNightOnly ? 'true' : 'false');
    $('mnApCpuRange').value = m.apCpu || 85;
    $('mnApCpuVal').textContent = (m.apCpu || 85) + '%';
    $('mnApSub').style.opacity = m.apOn ? '' : '.45';
    $('mnApSub').style.pointerEvents = m.apOn ? '' : 'none';
  }

  // Release 1.3 part 24: MONITORING / SETTINGS view of the tab (remembered; monitoring is the default)
  const VIEWK = 'yd.mn.view';
  function getView() { try { return localStorage.getItem(VIEWK) === 'set' ? 'set' : 'mon'; } catch (_) { return 'mon'; } }
  function setView(v) {
    try { localStorage.setItem(VIEWK, v); } catch (_) {}
    syncView();
  }
  function syncView() {
    if (!root) return;
    const v = getView();
    root.classList.toggle('mn-v-set', v === 'set');
    [['mnModeMon', 'mon'], ['mnModeSet', 'set']].forEach(a => { const b = $(a[0]); if (b) { b.classList.toggle('active', v === a[1]); b.setAttribute('aria-pressed', String(v === a[1])); } });
  }

  function showMiningWidget(show) {
    state.hidden['mining'] = !show;
    if (show) {
      if (!state.offsets) state.offsets = {};
      if (!state.offsets['mining']) state.offsets['mining'] = [0, 0];
    }
    save();
    syncWidgetSwitchUI();
    if (typeof setOffsetStyle === 'function') setOffsetStyle('mining');
    if (typeof wdApply === 'function') wdApply();
    if (typeof refreshPills === 'function') refreshPills();
    if (typeof refreshChip === 'function') refreshChip('mining');
    if (typeof positionChips === 'function') positionChips();
  }

  function syncWidgetSwitchUI() {
    const isVisible = !state.hidden['mining'];
    const sw = $('mnShowWidget');
    if (sw) {
      sw.classList.toggle('on', isVisible);
      sw.setAttribute('aria-checked', isVisible ? 'true' : 'false');
    }
    const w = $('miningWidget');
    if (w) {
      w.style.display = isVisible ? '' : 'none';
      w.classList.toggle('hidden-element', !isVisible);
      if (isVisible) {
        const ox = (state.offsets && state.offsets['mining']) ? state.offsets['mining'][0] : 0;
        const oy = (state.offsets && state.offsets['mining']) ? state.offsets['mining'][1] : 0;
        w.style.setProperty('--move-x', ox + 'vw');
        w.style.setProperty('--move-y', oy + 'vh');
      }
    }
    const bInst = $('mnW2InstallBtn');
    if (bInst) bInst.style.display = isVisible ? 'none' : 'block';
    const bUn = $('mnW2UninstallBtn');
    if (bUn) bUn.style.display = isVisible ? 'block' : 'none';
    const w2St = $('mnW2Status');
    if (w2St) {
      w2St.textContent = isVisible ? t('w2On') : t('w2Off');
      w2St.className = isVisible ? 'inst-status ok on' : 'inst-status';
    }
    const edBox = $('mnW2EditBox');
    if (edBox) edBox.classList.toggle('on', isVisible);
    const card = document.querySelector('.mining-w2-card');
    if (card) card.classList.toggle('w2-on', isVisible);
    mwApplyLook();
  }

  function syncAdvUI() {
    const m = M();
    const asEl = $('mnAutoStart');
    if (asEl) { asEl.classList.toggle('on', !!m.autoStart); asEl.setAttribute('aria-checked', m.autoStart ? 'true' : 'false'); }
    const tlsEl = $('mnUseTls');
    if (tlsEl) { tlsEl.classList.toggle('on', !!m.useTls); tlsEl.setAttribute('aria-checked', m.useTls ? 'true' : 'false'); }
    const seg = $('mnPriSeg');
    if (seg) seg.querySelectorAll('[data-pri]').forEach(b => b.classList.toggle('active', +b.dataset.pri === (+m.cpuPriority || 0)));
    const mtEl = $('mnMaxTempRange'), mtVal = $('mnMaxTempVal');
    if (mtEl) mtEl.value = m.maxTemp || 85;
    if (mtVal) mtVal.textContent = (m.maxTemp || 85) + '°C';
  }

  function syncAll() {
    const m = M();
    $('mnWallet').value = m.wallet || '';
    const rigEl = $('mnRigId'); if (rigEl) rigEl.value = m.rigId || 'YamatoPC';
    checkWallet();
    syncPowerUI();
    syncPoolUI();
    syncPresetsUI();
    syncApUI();
    syncAfkUI();
    syncAdvUI();
    syncWidgetSwitchUI();
    syncGpuUI();
    syncView();
  }

  function applyConfig() {
    const m = M();
    fetch('/__mining/config', {
      method: 'POST',
      headers: {'X-YD': '1', 'Content-Type': 'application/json'},
      body: JSON.stringify({
        autopause: m.apOn,
        apBattery: m.apBattery,
        apFullscreen: m.apFullscreen,
        apCpuThreshold: m.apCpu || 85,
        apIdleOnly: m.apIdleOnly,
        schedNightOnly: m.schedNightOnly,
        autoStart: !!m.autoStart,
        cpuPriority: +m.cpuPriority || 0,
        maxTemp: +m.maxTemp || 85,
        tls: !!m.useTls,
        afkOn: !!m.afkOn,
        afkSec: Math.max(30, Math.round((+m.afkMin || 2) * 60)),
        miningFirst: !!m.mineFirst,
        deadWall: !!m.deadWall
      })
    }).catch(() => {});
  }

  function apply() {
    const m = M();
    save();
    applyConfig();
    if (!m.on) {
      stopMining();
      return;
    }
    const pool = curPool(m);
    if (!pool) return;

    startingPhase = true;
    syncPowerUI();
    paintStatus({binary: true, running: false, paused: false, pauseReason: '', uptimeSec: 0, starting: true});

    clearTimeout(startTimeoutTimer);
    startTimeoutTimer = setTimeout(() => {
      if (startingPhase) {
        startingPhase = false;
        syncPowerUI();
        poll();
      }
    }, 4000);

    postGpu().then(() => fetch('/__mining/start', {
      method: 'POST',
      headers: {'X-YD': '1', 'Content-Type': 'application/json'},
      body: JSON.stringify({
        wallet: m.wallet.trim(),
        pool: pool,
        percent: String(curPercent(m)),
        preset: m.preset,
        rigId: (m.rigId || 'YamatoPC').trim(),
        asAdmin: m.asAdmin ? "true" : "false"
      })
    }))
    .then(r => r.text().then(txt => ({ok: r.ok, txt})))
    .then(({ok, txt}) => {
      if (!ok) {
        startingPhase = false;
        clearTimeout(startTimeoutTimer);
        m.on = false; save(); syncPowerUI();
        showErr(txt);
        paintStatus({binary: true, running: false, paused: false, pauseReason: '', uptimeSec: 0, starting: false, lastError: txt});
      } else {
        setTimeout(poll, 250);
        setTimeout(poll, 700);
        setTimeout(poll, 1500);
      }
    })
    .catch(() => {
      startingPhase = false;
      clearTimeout(startTimeoutTimer);
      syncPowerUI();
      setTimeout(poll, 500);
    });
  }

  function showErr(code) {
    const pair = T.errBad[code];
    const msg = pair ? pair[lang()] : (t('errPfx') + code);
    const sub = $('mnStatusSub'); if (sub) sub.textContent = msg;
    const stText = $('mnStatusText'); if (stText) stText.textContent = t('stOff');
    const dot = $('mnDot'); if (dot) { dot.className = 'mn-dot mn-dot-off'; }
  }

  function fmtUptime(sec) {
    sec = sec | 0; const h = Math.floor(sec / 3600), m = Math.floor((sec % 3600) / 60), s = sec % 60;
    const U = lang() ? ['h ', 'm ', 's'] : ['г ', 'хв ', 'с'];
    return (h ? h + U[0] : '') + (h || m ? m + U[1] : '') + s + U[2];
  }

  // mining runs and "mining first" is on -> the wallpaper (perf.js) draws a bit less
  function noteMine(j) {
    try {
      if (!window.ydPf) return;
      window.ydPf.mine = !!(j && j.running && !j.paused && j.miningFirst);
      const m = M(), dead = !!(m && m.deadWall && j && j.running && !j.paused);
      window.ydPf.dead = dead;
      document.documentElement.classList.toggle('yd-dead', dead);
      if (dead && !deadTick && window.ydEvery) deadTick = window.ydEvery(1000, () => { const eo = document.getElementById('editorOverlay'); if (window.ydPf) window.ydPf.wake = (Math.floor(Date.now() / 1000) % 60) < 3 || !!(eo && eo.classList.contains('open')); });
      if (!dead) window.ydPf.wake = false;
    } catch (_) {}
  }
  let deadTick = null;

  function paintStatus(j) {
    lastStatus = j;
    noteMine(j);
    const dot = $('mnDot'), text = $('mnStatusText'), sub = $('mnStatusSub');
    if (!dot || !text) return;

    // Check Defender Banner
    const isDefender = j.lastError === 'defender-blocked' || (j.lastError && /defender|virus|небажану|вірус/i.test(j.lastError));
    const defBanner = $('mnDefenderBanner');
    if (defBanner) defBanner.style.display = isDefender ? 'block' : 'none';

    // Update installation card
    const bOk = j.binary !== false;
    const badge = $('mnInstBadge'), instBtn = $('mnInstallBtn'), instProg = $('mnInstallProg'), instMsg = $('mnProgMsg'), instPath = $('mnInstPath');
    if (badge) {
      if (j.installing) {
        badge.className = 'mn-badge mn-badge-wait'; badge.textContent = t('installing');
        if (instProg) instProg.style.display = 'block';
        if (instMsg) instMsg.textContent = hostTr(j.installMsg) || t('downloading');
        const bar = $('mnProgBar'); if (bar) bar.style.width = (j.installProgress || 30) + '%';
        if (instBtn) instBtn.disabled = true;
      } else if (bOk) {
        badge.className = 'mn-badge mn-badge-ok';
        badge.textContent = t('instOk') + ' (v' + (j.binaryVersion || '6.22.2') + ')';
        if (instBtn) instBtn.style.display = 'none';
        if (instProg) instProg.style.display = 'none';
        if (instPath) instPath.textContent = t('instPath');
      } else {
        badge.className = 'mn-badge mn-badge-miss'; badge.textContent = t('instMiss');
        if (instBtn) { instBtn.style.display = 'inline-flex'; instBtn.disabled = false; }
        if (instProg) instProg.style.display = 'none';
        if (instPath) instPath.textContent = t('instPathMiss');
      }
    }

    // one-time setup card: XMRig is present, no wallet yet, never answered
    { const sc = $('mnSetupCard'), m0 = M(); if (sc) { if (bOk && !j.installing && !m0.setupDone && !(m0.wallet || '').trim()) { if (sc.style.display === 'none') { sc.style.display = ''; } } else sc.style.display = 'none'; if ((m0.wallet || '').trim() && !m0.setupDone) { m0.setupDone = true; save(); } } }

    // Update GPU
    const gpuEl = $('mnGpuName');
    if (gpuEl) {
      gpuEl.textContent = j.gpuNameLive || ((j.gpu && j.gpu !== 'Відеокарту не виявлено') ? j.gpu : '-');
    }

    // Active running state: either host reports running/alive, or we have live metrics
    const isRunning = !!(j.running || j.alive || (j.uptimeSec > 0) || (j.hashrate > 0) || (j.sharesGood > 0));

    // Clear starting phase once running or on explicit stop/error
    if (isRunning) {
      startingPhase = false;
      clearTimeout(startTimeoutTimer);
    } else if (j.lastError || !M().on) {
      startingPhase = false;
      clearTimeout(startTimeoutTimer);
    }

    // Sync power button state
    syncPowerUI();

    // Update Status line
    dot.className = 'mn-dot';

    if (startingPhase && !isRunning) {
      dot.classList.add('mn-dot-wait');
      text.textContent = t('stStart');
      sub.textContent = '(' + t('initMiner') + ')';
      updateWidgetUI(j);
      return;
    }

    if (!isRunning) {
      dot.classList.add('mn-dot-off');
      text.textContent = t('stOff');
      sub.textContent = isDefender ? '(' + t('blockedDef') + ')' : (j.lastError ? ('(' + hostTr(j.lastError) + ')') : '');
      $('stHash').textContent = '0 H/s';
      $('stHashAvg').textContent = t('avg15') + ': 0 H/s';
      $('stShares').textContent = '0';
      $('stUptime').textContent = fmtUptime(0);
      updateWidgetUI(j);
      return;
    }

    if (j.paused) {
      dot.classList.add('mn-dot-pause');
      text.textContent = t('stPause');
      const rk = {fullscreen: 'rFull', battery: 'rBattery', cpu: 'rCpu', user_active: 'rIdle', daytime: 'rDay', temp: 'rTemp', gpu_temp: 'rGpuTemp'}[j.pauseReason];
      sub.textContent = rk ? ('(' + t(rk) + ')') : '';
    } else {
      dot.classList.add('mn-dot-on');
      // Step-by-step startup stages
      if (j.startupStage === 'dataset' || (j.uptimeSec < 5 && (j.hashrate || 0) === 0)) {
        text.textContent = t('stInit');
        sub.textContent = '(' + t('fastMem') + ')';
      } else if (j.startupStage === 'pool' || (j.uptimeSec < 12 && (j.hashrate || 0) === 0)) {
        text.textContent = t('stPool');
        sub.textContent = j.pool ? ('(' + j.pool + ')') : '';
      } else {
        text.textContent = j.feePhase ? 'Dev fee (1%) · ' + (lang() ? 'mining for the developer' : 'майнить на розробника') : j.afk ? ('AFK MODE · ' + t('stRun') + (j.percent != null ? ' · ' + j.percent + '%' : '')) : (t('stRun') + ' · ' + (j.percent != null ? j.percent + '%' : ''));
        sub.textContent = j.pool ? ('(' + j.pool + ')') : '';
      }
    }

    // Numbers in dashboard
    const hVal = (j.hashrate || 0).toFixed(1);
    const hAvg = (j.hashrate15m || j.hashrateAvg || 0).toFixed(1);   // the real 15-minute average from the host (before: the 60 s value)
    $('stHash').textContent = hVal + ' H/s';
    $('stHashAvg').textContent = t('avg15') + ': ' + hAvg + ' H/s';
    const sg = j.sharesGood || 0, st = j.sharesTotal || 0;
    $('stShares').textContent = String(sg);
    $('stSharesPct').textContent = st > sg ? ('\u2717 ' + (st - sg) + ' ' + (lang() ? 'rejected' : 'відхилено')) : (lang() ? 'none rejected' : 'без відхилених');
    $('stSharesPct').classList.toggle('mn-sh-bad', st > sg);
    $('stUptime').textContent = fmtUptime(j.uptimeSec || 0);
    $('stCpu').textContent = (j.cpuUsage || 0) + '%';
    $('stTemp').textContent = j.cpuTemp > 0 ? (j.cpuTemp + ' °C') : '-- °C';
    $('stPing').textContent = j.poolPing > 0 ? (j.poolPing + ' ms') : '-- ms';
    $('stPoolName').textContent = j.pool || '';

    syncGpuUI(j);
    updateWidgetUI(j);
  }

  // ---------------- Release 1.3: GPU settings ----------------
  let gpuTimer = null, gpuRestartT = null;
  function postGpu() {
    const m = M();
    return fetch('/__mining/gpu', {
      method: 'POST',
      headers: {'X-YD': '1', 'Content-Type': 'application/json'},
      body: JSON.stringify({mode: m.gpuMode, backend: m.gpuBackend, intensity: +m.gpuIntensity || 60, maxTemp: +m.gpuMaxTemp || 0})
    }).catch(() => {});
  }
  function gpuChanged(restart) {
    debouncedSave();
    clearTimeout(gpuTimer); gpuTimer = setTimeout(postGpu, 250);
    if (restart && (M().on || (lastStatus && lastStatus.running))) {   // mode / backend are read when the process starts: restart it once the user stops clicking
      clearTimeout(gpuRestartT);
      gpuRestartT = setTimeout(() => { if (M().on) apply(); }, 1200);
    }
  }
  function wireGpu() {
    const seg = (id, attr, prop) => {
      const el = $(id); if (!el) return;
      el.addEventListener('click', e => {
        const b = e.target.closest('button[' + attr + ']'); if (!b) return;
        M()[prop] = b.getAttribute(attr);
        syncGpuUI(); gpuChanged(true);
      });
    };
    seg('mnGpuModeSeg', 'data-gm', 'gpuMode');
    seg('mnGpuBackSeg', 'data-gb', 'gpuBackend');
    const ir = $('mnGpuInt'); if (ir) ir.addEventListener('input', () => { M().gpuIntensity = +ir.value; syncGpuUI(); gpuChanged(false); });
    const tr = $('mnGpuTemp'); if (tr) tr.addEventListener('input', () => { M().gpuMaxTemp = +tr.value; syncGpuUI(); gpuChanged(false); });
    const cb = $('mnCudaBtn');
    if (cb) cb.addEventListener('click', () => {
      cb.disabled = true;
      fetch('/__mining/install_cuda', {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {});
      setTimeout(poll, 800);
    });
  }
  function syncGpuUI(j) {
    j = j || lastStatus || {};
    const m = M();
    const mark = (id, attr, val) => { const el = $(id); if (el) el.querySelectorAll('button').forEach(b => b.classList.toggle('active', b.getAttribute(attr) === val)); };
    mark('mnGpuModeSeg', 'data-gm', m.gpuMode); mark('mnGpuBackSeg', 'data-gb', m.gpuBackend);
    const ir = $('mnGpuInt'), iv = $('mnGpuIntVal');
    if (ir && document.activeElement !== ir) ir.value = m.gpuIntensity;
    if (iv) iv.textContent = m.gpuIntensity + '%';
    const tr = $('mnGpuTemp'), tv = $('mnGpuTempVal');
    if (tr && document.activeElement !== tr) tr.value = m.gpuMaxTemp;
    if (tv) tv.textContent = m.gpuMaxTemp + '°C';
    const sub = $('mnGpuSub'); if (sub) sub.classList.toggle('mn-dim', m.gpuMode === 'cpu');
    const nm = $('mnGpuName'); if (nm) nm.textContent = j.gpuNameLive || ((j.gpu && j.gpu !== 'Відеокарту не виявлено') ? j.gpu : '-');
    const tag = $('mnGpuTag');
    if (tag) tag.textContent = m.gpuMode === 'cpu' ? 'CPU' : (String(j.activeBackend || (j.cudaReady ? 'cuda' : 'opencl')).toUpperCase() + (m.gpuMode === 'both' ? ' + CPU' : ''));
    const cs = $('mnCudaStatus'), cbn = $('mnCudaBtn');
    if (cs) cs.textContent = j.cudaReady ? t('cudaOk') : (j.nvidia === false ? t('cudaNoNv') : t('cudaMiss'));
    if (cbn) { cbn.style.display = (j.cudaReady || j.nvidia === false) ? 'none' : ''; cbn.disabled = !!j.installing; }
    const lv = $('mnGpuLive');
    if (lv) {
      const p = [];
      if (j.gpuTemp > 0) p.push('GPU ' + j.gpuTemp + '°C');
      if (j.gpuPower > 0) p.push(j.gpuPower + ' W');
      if (j.gpuTemp > 0) p.push((j.gpuUtil || 0) + '%');
      if (j.gpuClock > 0) p.push(j.gpuClock + ' MHz');
      if (j.running && m.gpuMode !== 'cpu') { p.push('CPU ' + (j.cpuHash || 0).toFixed(0) + ' H/s'); p.push('GPU ' + (j.gpuHash || 0).toFixed(0) + ' H/s'); }
      lv.textContent = p.join(' · ');
    }
  }

  // ---------------- Release 1.3: widget extras (CPU/GPU split, GPU rows, chart, state colour) ----------------
  function drawChart(j) {
    const h = $('mwChartH'), tt = $('mwChartT'); if (!h || !tt) return;
    const mk = (a, max) => {
      if (!a || a.length < 2) return '';
      const n = a.length;
      return a.map((v, i) => (i / (n - 1) * 100).toFixed(1) + ',' + (24 - Math.min(1, Math.max(0, v) / max) * 22).toFixed(1)).join(' ');
    };
    const hh = j.hist || [], tl = j.histT || [];
    h.setAttribute('points', mk(hh, Math.max(10, Math.max.apply(null, hh.length ? hh : [0])) * 1.1));
    tt.setAttribute('points', mk(tl, 100));
  }
  function updateWidgetExtra(j) {
    const w = $('miningWidget'); if (!w || !j) return;
    const m = M();
    const mode = j.gpuMode || m.gpuMode || 'cpu';
    w.classList.toggle('mw-nogpu', mode === 'cpu');
    const tt = $('mwTitle'); if (tt) tt.textContent = 'MINING' + (mode === 'gpu' ? ' · GPU' : mode === 'both' ? ' · CPU+GPU' : '');
    const set = (id, v) => { const e = $(id); if (e) e.textContent = v; };
    set('mwCpuH', (j.cpuHash || 0).toFixed(1));
    set('mwGpuH', (j.gpuHash || 0).toFixed(1));
    set('mwGpuT', j.gpuTemp > 0 ? j.gpuTemp + ' °C' : '-- °C');
    set('mwGpuU', j.gpuTemp > 0 ? (j.gpuUtil || 0) + ' %' : '-- %');
    set('mwGpuP', j.gpuPower > 0 ? j.gpuPower + ' W' : '-- W');
    let st = 'off';
    if (j.running) {
      if (j.paused) st = /temp/.test(j.pauseReason || '') ? 'hot' : 'pause';
      else st = (mode !== 'cpu' && j.gpuMaxTemp > 0 && j.gpuTemp >= j.gpuMaxTemp - 3) ? 'hot' : 'run';
    }
    ['run', 'pause', 'hot', 'off'].forEach(x => w.classList.toggle('mw-st-' + x, x === st));
    drawChart(j);
    mwConRun = !!(j && j.running);
    mwConsoleTick();
  }

  // ---------------- Release 1.3: extra monitors = read-only widget ----------------
  function roPoll() {
    fetch('/__mining/status', {cache: 'no-store', headers: {'X-YD': '1'}})
      .then(r => r.ok ? r.json() : null)
      .then(j => { if (j) { lastStatus = j; noteMine(j); updateWidgetUI(j); fetchPoolStats(false); } })
      .catch(() => {})
      .then(() => {
        clearTimeout(pollTimer);
        pollTimer = setTimeout(roPoll, (lastStatus && lastStatus.running) ? 2000 : 5000);
      });
  }
  function initRO() {
    document.body.classList.add('mw-ro');
    mwApplyLook();
    roPoll();
    // the main monitor changed only the mining look/settings: apply it here at once, no page reload (see the mirror in script.js)
    window.mnLive = function (txt) {
      try {
        const o = JSON.parse(txt);
        if (o.mining && typeof o.mining === 'object') { state.mining = o.mining; mwApplyLook(); if (lastStatus) updateWidgetUI(lastStatus); }
        return true;
      } catch (_) { return false; }
    };
  }

  function mwCycleSize(delta) {
    const m = M();
    const cur = typeof m.mwSize === 'number' ? m.mwSize : 2;
    m.mwSize = Math.max(0, Math.min(MW_SIZES.length - 1, cur + delta));
    save();
    mwApplyLook();
  }

  function mwApplyLook() {
    const w = $('miningWidget');
    if (!w) return;
    const m = M();
    const szIdx = Math.max(0, Math.min(MW_SIZES.length - 1, m.mwSize ?? 2));
    w.style.setProperty('--mws', MW_SIZES[szIdx]);
    w.style.setProperty('--mw-opacity', ((m.mwOpacity ?? 28) / 100).toFixed(2));
    w.classList.toggle('mw-compact', !!m.mwCompact);

    const setVis = (sel, vis) => {
      const el = w.querySelector(sel);
      if (el) el.classList.toggle('mw-hidden', !vis);
    };

    setVis('[data-mwel="hash"]', m.mwShowHash !== false);
    setVis('[data-mwel="cpu"]', m.mwShowCpu !== false);
    setVis('[data-mwel="bar"]', m.mwBar !== false);
    setVis('[data-mwel="shares"]', m.mwShowShares !== false);
    setVis('[data-mwel="uptime"]', m.mwShowUptime !== false);
    setVis('[data-mwel="sub"]', (m.mwShowShares !== false || m.mwShowUptime !== false));
    setVis('[data-mwel="hashAvg"]', !!m.mwShowHashAvg);
    setVis('[data-mwel="temp"]', !!m.mwShowTemp);
    setVis('[data-mwel="ping"]', !!m.mwShowPing);
    setVis('[data-mwel="pool"]', !!m.mwShowPool);
    setVis('[data-mwel="presets"]', !!m.mwShowPresets && !m.mwCompact);
    setVis('[data-mwel="split"]', m.mwShowSplit !== false);
    setVis('[data-mwel="chart"]', m.mwChart !== false && !m.mwCompact);
    setVis('[data-mwel="gpuTemp"]', m.mwShowGpuTemp !== false);
    setVis('[data-mwel="gpuUtil"]', !!m.mwShowGpuUtil);
    setVis('[data-mwel="gpuPower"]', !!m.mwShowGpuPower);
    setVis('[data-mwel="console"]', !!m.mwShowConsole);
    setVis('[data-mwel="pstats"]', !!m.poolStats && !!m.mwShowPs && !m.mwCompact);
    { const r = $('mnPsShow'); if (r && r.closest('.mn-row')) r.closest('.mn-row').style.display = m.poolStats ? '' : 'none'; }
    w.classList.toggle('mw-autoh', m.mwAutoH !== false);

    ['glass', 'neon', 'amber', 'ice', 'mono'].forEach(x => w.classList.toggle('mw-th-' + x, m.mwTheme === x));
    w.classList.toggle('mw-statecol', m.mwStateCol !== false);
    const acc = /^#[0-9a-f]{6}$/i.test(m.mwAccent || '') ? m.mwAccent : '';
    if (acc) {
      w.style.setProperty('--accent', acc);
      w.style.setProperty('--a', parseInt(acc.slice(1, 3), 16) + ',' + parseInt(acc.slice(3, 5), 16) + ',' + parseInt(acc.slice(5, 7), 16));
    } else { w.style.removeProperty('--accent'); w.style.removeProperty('--a'); }
    w.style.setProperty('--mw-blur', (m.mwBlur || 0) + 'px');
    w.style.setProperty('--mw-radius', (m.mwRadius || 0) + 'px');

    const szVal = $('mnW2SzVal');
    if (szVal) szVal.textContent = MW_SIZE_NAMES[szIdx];

    const syncSwitch = (id, val) => {
      const el = $(id);
      if (el) {
        el.classList.toggle('on', !!val);
        el.setAttribute('aria-checked', val ? 'true' : 'false');
      }
    };

    syncSwitch('mnW2TglHash', m.mwShowHash !== false);
    syncSwitch('mnW2TglHashAvg', !!m.mwShowHashAvg);
    syncSwitch('mnW2TglCpu', m.mwShowCpu !== false);
    syncSwitch('mnW2TglTemp', !!m.mwShowTemp);
    syncSwitch('mnW2TglShares', m.mwShowShares !== false);
    syncSwitch('mnW2TglUptime', m.mwShowUptime !== false);
    syncSwitch('mnW2TglPing', !!m.mwShowPing);
    syncSwitch('mnW2TglPool', !!m.mwShowPool);
    syncSwitch('mnW2TglBar', m.mwBar !== false);
    syncSwitch('mnW2TglPresets', !!m.mwShowPresets);
    syncSwitch('mnW2TglAutoH', m.mwAutoH !== false);
    syncSwitch('mnPsLoad', !!m.poolStats); syncSwitch('mnPsShow', !!m.mwShowPs);
    paintPoolStats();
    syncSwitch('mnW2TglCompact', !!m.mwCompact);
    syncSwitch('mnW2TglSplit', m.mwShowSplit !== false);
    syncSwitch('mnW2TglChart', m.mwChart !== false);
    syncSwitch('mnW2TglGpuTemp', m.mwShowGpuTemp !== false);
    syncSwitch('mnW2TglGpuUtil', !!m.mwShowGpuUtil);
    syncSwitch('mnW2TglGpuPower', !!m.mwShowGpuPower);
    syncSwitch('mnW2TglStateCol', m.mwStateCol !== false);
    syncSwitch('mnW2TglConsole', !!m.mwShowConsole);
    const coR = $('mnW2ConRange'), coV = $('mnW2ConVal'); if (coR) coR.value = m.mwConLines || 5; if (coV) coV.textContent = (m.mwConLines || 5);
    const thSeg = $('mnW2ThemeSeg');
    if (thSeg) thSeg.querySelectorAll('button').forEach(b => b.classList.toggle('active', b.dataset.th === (m.mwTheme || 'auto')));
    const accSeg = $('mnW2AccSeg') && $('mnW2AccSeg').parentNode;
    if (accSeg) accSeg.querySelectorAll('button').forEach(b => b.classList.toggle('active', b.dataset.acc === (m.mwAccent || '')));
    const accIn = $('mnW2AccCustom'); if (accIn && /^#[0-9a-f]{6}$/i.test(m.mwAccent || '')) accIn.value = m.mwAccent;
    const blR = $('mnW2BlurRange'), blV = $('mnW2BlurVal'); if (blR) blR.value = m.mwBlur || 0; if (blV) blV.textContent = (m.mwBlur || 0) + 'px';
    const raR = $('mnW2RadiusRange'), raV = $('mnW2RadiusVal'); if (raR) raR.value = m.mwRadius || 0; if (raV) raV.textContent = (m.mwRadius || 0) + 'px';

    const opRange = $('mnW2OpacityRange'), opVal = $('mnW2OpacityVal');
    if (opRange) opRange.value = m.mwOpacity ?? 28;
    if (opVal) opVal.textContent = (m.mwOpacity ?? 28) + '%';
  }

  // ---------------- Release 1.3 part 23: SupportXMR pool stats (pending XMR, paid, hashes, shares): every 5 min, only when the user turned it on ----------------
  const PS = {t: 0, busy: false, data: null, err: '', w: ''};
  const WALLET_RE = /^[48][0-9A-Za-z]{94,105}$/;
  const isSxmr = m => /supportxmr\.com/i.test(curPool(m));
  const fmtXmr = a => { const v = (+a || 0) / 1e12; return v === 0 ? '0' : (v < 0.001 ? v.toFixed(8) : v.toFixed(6)); };
  function fmtBig(n) { n = +n || 0; const u = [[1e12, 'T'], [1e9, 'G'], [1e6, 'M'], [1e3, 'k']]; for (const x of u) if (n >= x[0]) { const v = n / x[0]; return v.toFixed(v >= 100 ? 0 : 2) + x[1]; } return String(Math.round(n)); }
  // Release 1.3 part 24: exchange rate (XMR -> USD / EUR / UAH / PLN / GBP). Only asked when the user turned the pool stats on; the host keeps the answer for 10 min.
  const PR = {t: 0, busy: false, data: null, err: ''};
  function curRate(m) { const c = m.cur || 'USD'; if (c === 'XMR' || !PR.data) return 0; return +PR.data[c.toLowerCase()] || 0; }
  function fmtMoney(v, dg, c) { const s = v.toFixed(dg); return c === 'PLN' ? s + ' z\u0142' : (CUR_SYM[c] || '') + s; }
  function fmtFiat(xmr, m) {
    const r = curRate(m); if (!r) return '';
    const v = xmr * r, dg = v >= 100 ? 0 : v >= 1 ? 2 : v >= 0.01 ? 3 : 5;
    return '\u2248 ' + fmtMoney(v, dg, m.cur || 'USD');
  }
  function fetchPrice(force) {
    const m = M(); if (!m.poolStats || (m.cur || 'USD') === 'XMR' && PR.data) return;
    if (PR.busy || (!force && Date.now() - PR.t < 600000)) return;   // 10 minutes
    PR.busy = true;
    fetch('/__mining/price', {method: 'POST', headers: {'X-YD': '1', 'Content-Type': 'application/json'}, body: '{}'})
      .then(r => r.ok ? r.json() : Promise.reject(r.status))
      .then(j => { if (j && typeof j === 'object' && !j.error && +j.usd > 0) { PR.data = j; PR.err = ''; PR.t = Date.now(); } else { PR.err = 'net'; PR.t = Date.now() - 540000; } })   // after a failure: try again in a minute
      .catch(() => { PR.err = 'net'; PR.t = Date.now() - 540000; })
      .then(() => { PR.busy = false; paintPoolStats(); mwApplyLook(); });
  }
  function paintPoolStats() {
    const m = M(), d = PS.data, set = (id, v) => { const e = $(id); if (e && e.textContent !== v) e.textContent = v; };
    let st = '';
    if (m.poolStats) {
      if (!WALLET_RE.test((m.wallet || '').trim())) st = t('psNoWallet');
      else if (!isSxmr(m)) st = t('psNoPool');
      else if (!d) st = PS.err ? t('psNet') : t('psWait');
    }
    const ok = !!d && !st, dueN = ok ? (+d.amtDue || 0) / 1e12 : 0, paidN = ok ? (+d.amtPaid || 0) / 1e12 : 0;
    const due = ok ? fmtXmr(d.amtDue) : '—', paid = ok ? fmtXmr(d.amtPaid) : '—', tot = ok ? fmtXmr((+d.amtDue || 0) + (+d.amtPaid || 0)) : '—';
    const hs = ok ? fmtBig(d.totalHashes) : '—', sh = ok ? String(+d.validShares || 0) : '—', bad = ok && +d.invalidShares > 0 ? '\u2717' + d.invalidShares : '';
    const fDue = ok ? fmtFiat(dueN, m) : '', fPaid = ok ? fmtFiat(paidN, m) : '', fTot = ok ? fmtFiat(dueN + paidN, m) : '';
    set('mwPsDue', due); set('mwPsPaid', paid); set('mwPsHashes', hs); set('mwPsShares', sh); set('mwPsBad', bad); set('mwPsNote', st); set('mwPsFiat', fDue);
    set('stPsDue', due); set('stPsPaid', paid); set('stPsHashes', hs); set('stPsShares', sh); set('stPsBad', bad);
    set('stPsFiat', fDue); set('stPsPaidF', fPaid); set('stPsTot', tot); set('stPsTotF', fTot);
    set('mwPsLDue', t('psDue')); set('mwPsLPaid', t('psPaid')); set('mwPsLHashes', t('psHashes')); set('mwPsLShares', t('psShares'));
    let age = st; if (ok && PS.t) { const mn = Math.max(0, Math.round((Date.now() - PS.t) / 60000)); age = (lang() ? 'updated ' : 'оновлено ') + (mn < 1 ? (lang() ? 'just now' : 'щойно') : mn + (lang() ? ' min ago' : ' хв тому')); }
    set('stPsAge', age);
    const c = m.cur || 'USD', r = curRate(m);
    set('stPsRate', c === 'XMR' ? '' : r ? '1 XMR = ' + fmtMoney(r, r >= 100 ? 2 : 4, c) + ' ·' : (PR.err ? t('curNet') : t('curWait')) + ' ·');
    const off = $('mnEarnOff'), on = $('mnEarnOn');
    if (off && on) { const v = !!m.poolStats; if (off.style.display !== (v ? 'none' : '')) off.style.display = v ? 'none' : ''; if (on.style.display !== (v ? '' : 'none')) on.style.display = v ? '' : 'none'; }
    const seg = $('mnCurSeg'); if (seg) seg.querySelectorAll('[data-cur]').forEach(b => b.classList.toggle('active', b.dataset.cur === c));
  }
  function fetchPoolStats(force) {
    const m = M(); if (!m.poolStats) return;
    const w = (m.wallet || '').trim();
    if (PS.w !== w) { PS.w = w; PS.data = null; PS.err = ''; PS.t = 0; }
    if (!WALLET_RE.test(w) || !isSxmr(m)) { paintPoolStats(); return; }
    fetchPrice(!!force);
    if (PS.busy || (!force && Date.now() - PS.t < 300000)) return;   // 5 minutes
    PS.busy = true;
    fetch('/__mining/poolstats', {method: 'POST', headers: {'X-YD': '1', 'Content-Type': 'application/json'}, body: JSON.stringify({wallet: w, force: !!force})})
      .then(r => r.ok ? r.json() : Promise.reject(r.status))
      .then(j => { if (j && typeof j === 'object' && !j.error) { PS.data = j; PS.err = ''; PS.t = Date.now(); } else { PS.err = 'net'; PS.t = Date.now() - 240000; } })   // after a failure: try again in a minute
      .catch(() => { PS.err = 'net'; PS.t = Date.now() - 240000; })
      .then(() => { PS.busy = false; paintPoolStats(); });
  }

  // Desktop Widget (Integrated with .panel.moveable system)
  function initDesktopWidget() {
    const w = $('miningWidget');
    if (!w) return;

    $('mwBtnToggle').addEventListener('click', toggleMining);
    $('mwBtnEdit').addEventListener('click', () => {
      const tb = $('miningTab');
      if (tb) tb.click();
      const ov = $('editorOverlay');
      if (ov && !ov.classList.contains('open') && typeof setEditor === 'function') setEditor(true);
    });

    [['mwPreQuiet', 'quiet'], ['mwPreBal', 'balance'], ['mwPreHigh', 'high'], ['mwPreMax', 'max']].forEach(p => { const b = $(p[0]); if (b) b.addEventListener('click', () => hotPercent(p[1])); });

    syncWidgetSwitchUI();
    syncPresetsUI();
    mwApplyLook();
  }

  // ---------------- widget: shares (green, only the accepted count) + mini console ----------------
  let mwLastGood = -1, mwFlashT = 0;
  function mwShareState(el, j, live) {
    const w = $('miningWidget'), bad = $('mwSharesBad');
    const good = j.sharesGood || 0, tot = j.sharesTotal || 0, rej = Math.max(0, tot - good);
    el.classList.toggle('mw-sh-ok', !!live);
    if (w) w.classList.toggle('mw-sh-on', !!live && good > 0);
    if (live) {
      el.textContent = String(good);
      if (bad) { bad.textContent = rej > 0 ? '\u2717 ' + rej : ''; bad.classList.toggle('mw-hidden', rej <= 0); }
      if (mwLastGood >= 0 && good > mwLastGood && w) {   // a new accepted share: short green flash
        w.classList.add('mw-sh-flash'); clearTimeout(mwFlashT); mwFlashT = setTimeout(() => w.classList.remove('mw-sh-flash'), 1400);
      }
      mwLastGood = good;
    } else {
      if (bad) { bad.textContent = ''; bad.classList.add('mw-hidden'); }
      if (!live) mwLastGood = -1;
    }
  }
  let mwLogBusy = false, mwLogAt = 0, mwConHtml = '', mwConRun = false;
  function mwLogLine(raw) {
    const esc = x => String(x).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    const uk = !lang();
    const s = String(raw);
    let time = '', src = '', msg = s, m;
    if ((m = s.match(/^\[\d{4}-\d\d-\d\d (\d\d:\d\d:\d\d)\.\d+\]\s*(\S+)\s+(.*)$/))) { time = m[1]; src = m[2]; msg = m[3]; }
    else if ((m = s.match(/^\[(\d\d:\d\d:\d\d)\]\s*(.*)$/))) { time = m[1]; src = 'sys'; msg = m[2]; }
    let tag = src.toUpperCase().slice(0, 5), cls = '';
    if (/accepted/i.test(msg)) {
      const a = msg.match(/accepted \((\d+)\/(\d+)\)/i), ms = msg.match(/\((\d+) ms\)/);
      tag = 'SHARE'; cls = 'ok';
      msg = (uk ? 'прийнято' : 'accepted') + (a ? ' №' + a[1] : '') + (ms ? ' · ' + ms[1] + ' ' + (uk ? 'мс' : 'ms') : '') + (a && +a[2] > 0 ? ' · \u2717' + a[2] : '');
    } else if (/reject|error|fail|помилк|не вдалос|УВАГА/i.test(msg)) { tag = /reject/i.test(msg) ? 'REJ' : 'ERR'; cls = 'bad'; }
    else if (/new job/i.test(msg)) { const h = msg.match(/height (\d+)/); tag = 'JOB'; cls = 'dim'; msg = (uk ? 'нова задача' : 'new job') + (h ? ' · ' + h[1] : ''); }
    else if (/^speed/i.test(msg)) { const h = msg.match(/speed [^ ]+ ([\d.]+|n\/a)/i); tag = 'H/S'; msg = h ? h[1] + ' H/s' : msg; }
    else if (/READY/.test(msg)) { const h = msg.match(/threads (\d+\/\d+)/); tag = 'CPU'; msg = (uk ? 'готово · потоки ' : 'ready · threads ') + (h ? h[1] : ''); }
    else if (/зупинено|stopped/i.test(msg)) { tag = 'SYS'; cls = 'dim'; }
    msg = hostTr(msg);
    return '<div class="mw-con-line' + (cls ? ' mw-con-' + cls : '') + '"><span class="t">' + esc(time || '--:--:--') + '</span><span class="g">' + esc(tag || 'LOG') + '</span><span class="m">' + esc(msg) + '</span></div>';
  }
  function mwConBlank() { return '<div class="mw-con-line mw-con-blank" aria-hidden="true"><span class="t">--:--:--</span><span class="g">LOG</span><span class="m">&nbsp;</span></div>'; }
  function mwConPaint(box, m, lines) {
    const n = Math.max(2, Math.min(12, m.mwConLines || 5));
    const L = (lines || []).slice(-n);
    const pad = n - L.length;
    box.style.setProperty('--mw-con-n', n);
    let html = '';
    for (let i = 0; i < pad; i++) html += mwConBlank();
    html += L.map(mwLogLine).join('');
    if (html !== mwConHtml) { mwConHtml = html; box.innerHTML = html; }
  }
  function mwConsoleTick() {
    const m = M(), box = $('mwConsole');
    if (!box || !m.mwShowConsole) return;
    if (!mwConHtml) mwConPaint(box, m, []);          // always show all rows, also before the first answer / with the miner off
    if (document.hidden || document.documentElement.classList.contains('yd-paused')) return;   // part 25: covered picture = no log requests
    if (mwLogBusy || Date.now() - mwLogAt < (mwConRun ? 2500 : 10000)) return;   // miner off = the log hardly changes: every 10 s
    mwLogBusy = true; mwLogAt = Date.now();
    fetch('/__mining/log', {cache: 'no-store', headers: {'X-YD': '1'}})
      .then(r => r.ok ? r.json() : null)
      .then(d => { mwConPaint(box, m, d && d.lines ? d.lines : []); })
      .catch(() => { mwConPaint(box, m, []); })
      .then(() => { mwLogBusy = false; });
  }

  function updateWidgetUI(j) {
    try { updateWidgetUI0(j); } finally { updateWidgetExtra(j); }
  }

  function updateWidgetUI0(j) {
    const w = $('miningWidget');
    if (!w) return;
    w.classList.toggle('is-run', !!(j && j.running && !j.paused));
    const stCode = $('mwState'), hash = $('mwHash'), cpu = $('mwCpu'), shares = $('mwShares'), time = $('mwTime'), btn = $('mwBtnToggle'), bar = $('mwBar');
    if (!stCode || !btn) return;

    const m = M();
    [['mwPreQuiet', 'quiet'], ['mwPreBal', 'balance'], ['mwPreHigh', 'high'], ['mwPreMax', 'max']].forEach(p => { const b = $(p[0]); if (b) b.classList.toggle('active', m.preset === p[1]); });

    const hashAvg = $('mwHashAvg'), temp = $('mwTemp'), ping = $('mwPing'), pool = $('mwPool');
    if (hashAvg) hashAvg.textContent = ((j.hashrate15m || j.hashrate || 0).toFixed(1)) + ' H/s';
    if (temp) temp.textContent = j.cpuTemp > 0 ? (j.cpuTemp + ' °C') : '-- °C';
    if (ping) ping.textContent = j.poolPing > 0 ? (j.poolPing + ' ms') : '-- ms';
    if (pool) pool.textContent = j.pool || (m.pool === 'custom' ? m.poolCustom : m.pool) || '--';

    if (startingPhase && !j.running) {
      stCode.textContent = 'START'; stCode.className = 'panel-code';
      btn.textContent = '...'; btn.className = 'tw-btn tw-main mw-btn-start';
      if (bar) bar.style.width = '25%';
    } else if (!j.running) {
      stCode.textContent = 'OFF'; stCode.className = 'panel-code';
      hash.textContent = '0.0'; cpu.textContent = 'CPU ' + (j.cpuUsage || 0) + '%';
      mwShareState(shares, j, false);
      shares.textContent = j.lastError ? (/defender|virus|небажану|вірус/i.test(j.lastError) ? t('wDef') : t('wErr')) : t('wOff');
      time.textContent = fmtUptime(0);
      btn.textContent = '▶ ' + t('wStart'); btn.className = 'tw-btn tw-main mw-btn-start';
      if (bar) bar.style.width = '0%';
    } else if (j.paused) {
      stCode.textContent = 'PAUSED'; stCode.className = 'panel-code mw-paused';
      hash.textContent = (j.hashrate || 0).toFixed(1);
      cpu.textContent = 'CPU ' + (j.cpuUsage || 0) + '%';
      const rkK = {fullscreen: 'wrFullscreen', battery: 'wrBattery', cpu: 'wrCpu', user_active: 'wrUser', daytime: 'wrDay', temp: 'wrTemp', gpu_temp: 'wrGpuTemp'}[j.pauseReason], rk = rkK ? t(rkK) : '';
      mwShareState(shares, j, false);
      shares.textContent = t('wPaused') + (rk || j.pauseReason || t('wBusy'));
      time.textContent = fmtUptime(j.uptimeSec || 0);
      btn.textContent = '■ ' + t('wStop'); btn.className = 'tw-btn tw-main mw-btn-start running';
      if (bar) bar.style.width = '50%';
    } else {
      if (j.startupStage === 'dataset' || (j.uptimeSec < 5 && (j.hashrate || 0) === 0)) {
        stCode.textContent = 'INIT';
      } else if (j.startupStage === 'pool' || (j.uptimeSec < 12 && (j.hashrate || 0) === 0)) {
        stCode.textContent = 'POOL';
      } else {
        stCode.textContent = j.feePhase ? 'DEV FEE 1%' : j.afk ? 'AFK MODE ' + (j.percent != null ? j.percent + '%' : '') : (j.percent != null ? j.percent + '%' : 'ON');
      }
      stCode.className = 'panel-code mw-on';
      hash.textContent = (j.hashrate || 0).toFixed(1);
      cpu.textContent = 'CPU ' + (j.cpuUsage || 0) + '%' + (j.cpuTemp ? ' · ' + j.cpuTemp + '°C' : '');
      mwShareState(shares, j, true);
      time.textContent = fmtUptime(j.uptimeSec || 0);
      btn.textContent = '■ ' + t('wStop'); btn.className = 'tw-btn tw-main mw-btn-start running';
      const pctVal = Math.min(100, Math.max(10, Math.round((j.hashrate || 0) / 10)));
      if (bar) bar.style.width = pctVal + '%';
    }
  }

  let lastLogLinesCount = -1;
  let lastLogTail = '';

  function colorizeLogLine(raw) {
    const esc = s => s.replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;');
    let cls = 'mn-log-line';
    let tag = '';
    const lo = raw.toLowerCase();
    if (/reject|\berr(or)?\b|failed|denied|\bblock\b/i.test(raw)) { cls += ' mn-log-err'; tag = '<span class="mn-tag mn-tag-err">✕ ERR</span>'; }   // 1.3 part 16: before everything else, so a rejected share / an error is never shown as CPU or accepted
    else if (/\baccepted\b/i.test(raw)) { cls += ' mn-log-accept'; tag = '<span class="mn-tag mn-tag-share">✓ SHARE</span>'; }
    else if (/speed|h\/s|hashrate/i.test(raw)) { cls += ' mn-log-hash'; tag = '<span class="mn-tag mn-tag-hash">⚡ H/s</span>'; }
    else if (/new job|job found/i.test(raw)) { cls += ' mn-log-job'; tag = '<span class="mn-tag mn-tag-job">⟳ JOB</span>'; }
    else if (/cpu|memory|mem|thread/i.test(raw)) { cls += ' mn-log-cpu'; tag = '<span class="mn-tag mn-tag-cpu">⊞ CPU</span>'; }
    else if (/connect|pool|ping/i.test(raw)) { cls += ' mn-log-pool'; tag = '<span class="mn-tag mn-tag-pool">↔ POOL</span>'; }
    else if (/randomx|dataset|init|huge page/i.test(raw)) { cls += ' mn-log-init'; tag = '<span class="mn-tag mn-tag-init">⧖ INIT</span>'; }
    else if (/пауза|пауз|resume|автопауза|відновлення/i.test(raw)) { cls += ' mn-log-pause'; tag = '<span class="mn-tag mn-tag-pause">⏸ ' + t('pauseTag') + '</span>'; }
    else if (/запуск|старт/i.test(raw)) { cls += ' mn-log-start'; tag = '<span class="mn-tag mn-tag-start">▶ START</span>'; }
    return '<div class="' + cls + '">' + tag + '<span class="mn-log-text">' + esc(hostTr(raw)) + '</span></div>';
  }

  function fetchLogs() {
    if (!uiActive()) return;
    fetch('/__mining/log', {cache: 'no-store', headers: {'X-YD': '1'}})
      .then(r => r.ok ? r.json() : null)
      .then(data => {
        if (!data || !data.lines) return;
        const box = $('mnConsoleBody');
        if (!box) return;
        if (data.lines.length === 0) {
          box.innerHTML = '<div class="mn-console-empty">' + t('logWait') + '</div>';
          lastLogLinesCount = 0; lastLogTail = '';
          return;
        }
        const tail = data.lines[data.lines.length - 1];
        if (data.lines.length === lastLogLinesCount && tail === lastLogTail) return;

        // Incremental update: append only new lines if count grew
        if (data.lines.length > lastLogLinesCount && lastLogLinesCount > 0 && tail !== lastLogTail) {
          const newLines = data.lines.slice(lastLogLinesCount);
          // Remove empty placeholder if present
          const emp = box.querySelector('.mn-console-empty');
          if (emp) emp.remove();
          newLines.forEach(l => {
            const el = document.createElement('div');
            el.innerHTML = colorizeLogLine(l);
            while (el.firstChild) box.appendChild(el.firstChild);
          });
          // Cap to 250 lines
          const allLines = box.querySelectorAll('.mn-log-line');
          if (allLines.length > 250) for (let i = 0; i < allLines.length - 250; i++) allLines[i].remove();
        } else {
          // Full re-render (on reset or first load)
          box.innerHTML = data.lines.map(colorizeLogLine).join('');
        }

        lastLogLinesCount = data.lines.length;
        lastLogTail = tail;

        // Update counter
        const ctr = $('mnLogCounter');
        if (ctr) ctr.textContent = data.lines.length + ' ' + t('linesW');

        // Pulse live dot
        const dot = $('mnLiveDot');
        if (dot) { dot.classList.add('pulse'); setTimeout(() => dot.classList.remove('pulse'), 600); }

        if (autoScroll) box.scrollTop = box.scrollHeight;
      })
      .catch(() => {});
  }

  function poll(doneCb) {
    fetch('/__mining/status', {cache: 'no-store', headers: {'X-YD': '1'}})
      .then(r => r.ok ? r.json() : null)
      .then(j => {
        if (j) {
          paintStatus(j);
          fetchPoolStats(false);
          if (uiActive()) fetchLogs();
        }
        if (typeof doneCb === 'function') doneCb();
      })
      .catch(() => {
        if (typeof doneCb === 'function') doneCb();
      });
  }

  function scheduleNextPoll() {
    clearTimeout(pollTimer);
    const isUi = uiActive();
    const isWidgetVisible = !state.hidden['mining'];
    const isRunning = (lastStatus && lastStatus.running) || startingPhase;

    let delay = 6000;
    if (isUi) delay = 1500;
    else if (isWidgetVisible && isRunning) delay = 2000;
    else if (isWidgetVisible) delay = 4000;

    pollTimer = setTimeout(() => {
      poll(scheduleNextPoll);
    }, delay);
  }

  function texts() {
    root.querySelectorAll('[data-k]').forEach(e => { const k = e.dataset.k; if (T[k]) e.textContent = t(k); });
    const h = $('mnH'), p = $('mnP'); if (h) h.textContent = t('head'); if (p) p.textContent = t('sub');
    const tb = $('miningTab'); if (tb) tb.textContent = t('tab');
    const poolBtns = $('mnPoolSeg'); if (poolBtns) poolBtns.querySelectorAll('[data-pool]').forEach((b, i) => { b.textContent = typeof POOLS[i][1] === 'string' ? POOLS[i][1] : POOLS[i][1][lang()]; });
    $('mnPoolCustom').placeholder = t('poolCustomPh');
    root.querySelectorAll('[data-preset]').forEach(b => { const p = PRESETS[b.dataset.preset]; if (p) b.textContent = p.label[lang()]; });
    root.querySelectorAll('[data-afk]').forEach(b => { b.textContent = b.dataset.afk + (lang() ? ' min' : ' хв'); });
    mwConHtml = ''; mwLogAt = 0;   // the widget console is repainted in the new language
    const wph = $('mnWallet'); if (wph) wph.placeholder = t('walPh');
    const dbn = $('mnDefenderBanner'); if (dbn) dbn.innerHTML = t('defHtml');
    const ip = $('mnInstPath'); if (ip && lastStatus) ip.textContent = (lastStatus.binary !== false) ? t('instPath') : t('instPathMiss'); else if (ip) ip.textContent = t('instPath');
    [['mwPreQuiet', 'quiet'], ['mwPreBal', 'balance'], ['mwPreHigh', 'high'], ['mwPreMax', 'max']].forEach(p => { const b = $(p[0]); if (b) b.title = PRESETS[p[1]].label[lang()]; });
    const be = $('mwBtnEdit'); if (be) be.title = t('w2Cfg');
    const ac = document.querySelector('.mw-sw-auto'); if (ac) ac.title = t('w2Auto');
    const cc = $('mnW2AccCustom'); if (cc) cc.title = t('w2Own');
    if (lastStatus) { try { updateWidgetUI(lastStatus); } catch (_) {} }
    const rigEl = $('mnRigId'); if (rigEl) rigEl.placeholder = lang() === 0 ? 'YamatoPC' : 'YamatoPC';
    syncPowerUI();
    syncPresetsUI();
    syncAdvUI();
    syncWidgetSwitchUI();
    syncGpuUI();
    paintPoolStats();
  }

  const uiActive = () => {
    const box = $('mnConsoleBody');
    return !!(box && box.offsetParent !== null);
  };

  function init() {
    root = $('mnRoot'); if (!root) return;
    // Safety check: ensure coordinates are not off-screen
    if (typeof state !== 'undefined' && state && state.offsets && state.offsets['mining']) {
      if (Math.abs(state.offsets['mining'][0]) > 100 || Math.abs(state.offsets['mining'][1]) > 100) {
        state.offsets['mining'] = [0, 0];
        try { save(); } catch (_) {}
      }
    }
    build(); texts(); syncAll();
    applyConfig();   // the host also needs the autopause / AFK settings from the start
    postGpu();   // the host keeps the GPU settings too (auto-start), make sure it has the same ones as this page
    poll(scheduleNextPoll);

    // Fast poll on clicking the mining tab
    const tb = $('miningTab');
    if (tb) {
      tb.addEventListener('click', () => {
        setTimeout(() => {
          texts();
          syncAll();
          poll(scheduleNextPoll);
          fetchLogs();
        }, 40);
      });
    }

    document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => {
      setTimeout(() => {
        syncWidgetSwitchUI();
        mwApplyLook();
      }, 60);
    }));

    const edOv = $('editorOverlay');
    if (edOv) {
      new MutationObserver(() => {
        if (edOv.classList.contains('open')) {
          syncWidgetSwitchUI();
          mwApplyLook();
        }
      }).observe(edOv, {attributes: true, attributeFilter: ['class']});
    }

    const prev = window.aiOnTranslate;
    window.aiOnTranslate = function () { if (prev) prev.apply(this, arguments); setTimeout(texts, 140); };
  }

  const boot = RO ? initRO : init;
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot); else boot();
})();
