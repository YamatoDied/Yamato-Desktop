# Yamato Desktop 2.0 — Поточний статус проєкту (`CURRENT_STATUS_2.0`)

**Останнє оновлення** 24.12.2026 · гілка `feat/daily-use` · версія 2.5.0 · конфігурація v8

Випуск 2.4.0, перший публічний після 1.4: [нотатки](RELEASE-2.4.md). [Галерея та циферблати](RELEASE-2.3.md) · [Перевірки 2.3](validation-2.3/README.md) · [Налаштування економії](RELEASE-2.2.md). Нижче збережено історичні записи.

### Версія 2.5.0 від 24.12.2026

Зроблено за відгуками першого тестувальника (у нього Windows 10). [Нотатки](RELEASE-2.5.md).

- **Масштаб.** Три розміри: усі віджети (`zoom`, 80–200 %), вікна, меню й кнопки (`uizoom`, 80–175 %), один віджет (`z` у місці віджета, 75–250 %). Місце віджета рахується у кроках сітки (`Place.Sw/Sh`), тому сусіди відсуваються, а «Скасувати» повертає все назад. Код: [DeskGrid.cs](../src/Desktop/DeskGrid.cs), [DeskStacks.cs](../src/Desktop/DeskStacks.cs), `Canvas.Magnify`.
- **Кнопки під мишкою.** `hover`: 0 завжди, 1 поки відкрите вікно налаштувань (початкове значення, діє й після оновлення з 2.4), 2 із Ctrl, 3 лише в редагуванні. Комбінацію редагування можна змінити (`hk.edit`).
- **Свої числа.** Клік по числу біля повзунка дає вписати його (`Panel.Num`, `NumBox`).
- **YouTube.** Гучність (`tvol`), субтитри (`tcc`), пауза. Зі звуком відео не зупиняється під вікнами, лише коли щось займає весь екран.
- **Ліміти ШІ.** [AiWidget.cs](../src/Widgets/AiWidget.cs): у кожного з 7 сервісів один або кілька лімітів (3 год, 5 год, доба, тиждень, місяць), зберігаються в `ais`. Відсоток вписує людина. Чат: `WebHost.Chat`, вікно WebView2 з сайтом сервісу.
- **Шпалери.** 8 нових сцен, разом 58.
- **Windows 10.** `W32.Win11`, `W32.Dress` (темний заголовок і кути), пошук шару за іконками без прихованих вікон, пояснення `LayerError` в «Огляді», сповіщення через Win+A, картка про WebView2.
- **Знайдено й виправлено під час перевірок:** після швидких змін розміру віджет міг опинитися за краєм екрана; вікно чату без видимої сторінки; субтитри, які плеєр вмикав сам.
- **Перевірено (L1/L2):** `Build.bat` у копії проєкту — код 0: шість наборів, 264 `OK`, 0 `FAIL`, `--shot` для 58 сцен, інсталятор. Новий тест робить 1500 випадкових змін розміру без накладань і виходу за екран. `--desk` і `--desk --lite`: 495 натискань з одним екраном і 96 з двома, 0 неробочих кнопок, 0 помилок розкладки й OpenGL. Обидві збірки для Linux компілюються. `--bench` поруч із 2.4: різниця в межах похибки.
- **Перевірено наживо (L3), Windows 11 (26300), RTX 3050:** 22 с на другому екрані з копією справжніх налаштувань 2.4, без помилок у журналі. YouTube на двох відео: звук 1 %, без звуку, субтитри видно на кадрі після ввімкнення й не видно після вимкнення. Чат: сайти всіх 7 сервісів відкриваються й малюються, вікно закривається.
- **Для перевірок:** `--chat <тека>` у тестовій збірці, потрібен інтернет.
- **Опубліковано 24.12.2026:** PR №2 злито в `main` (`0f88201`), тег `v2.5.0`, [випуск](https://github.com/YamatoDied/Yamato-Desktop/releases/tag/v2.5.0) з інсталятором, `YamatoCore.exe` і `SHA256SUMS.txt`. CI для PR пройшов на Windows і Linux. Завантажені з GitHub файли збігаються із сумами, `--update-check` у 2.4.0 бачить v2.5.0. На комп’ютері власника ще працює 2.4.0.
- **Не перевірено:** Windows 10 (зміни зроблено за кодом, такого комп’ютера немає), вхід у свій акаунт у вікні чату, розмір мишкою на двох справжніх моніторах, Ctrl справжньою клавіатурою, багатогодинне відео зі звуком, встановлення 2.5 поверх 2.4.

### Версія 2.4.0 від 24.12.2026

- **Відео з YouTube шпалерами.** Код: [Tube.cs](../src/Engine/Tube.cs) (посилання, помилки), [WebHost.cs](../src/Platform.Windows/WebHost.cs) (WebView2 з Windows через COM, без сторонніх бібліотек, окремий потік), [WinTube.cs](../src/Platform.Windows/WinTube.cs) (вікно поза екранами, Windows.Graphics.Capture → OpenGL без копії через пам’ять процесора). У налаштуваннях зберігається лише посилання: `own` і список `tubes` до 9 відео. Дані браузера лежать у `%LOCALAPPDATA%\YamatoDesktop\web`.
- **Повтор без стрибка.** Наступне коло починається за 7 с до кінця в другому програвачі під першим, далі плавний перехід. Відео до 14 с просто перемотується на початок. Кадр береться лише тоді, коли програвач уже не пише назву поверх відео (5 с після старту).
- **Старий баг відеошпалер.** Після кожного кадру головний цикл дивився на власне відео лише двічі на секунду. Замір наживо, 30 кадрів/с, 12 с, без спектра звуку: 104 кадри й 28 % одного ядра до виправлення, 417 кадрів і 20 % після.
- **Екран заблоковано або сон.** Відео (файл і YouTube) стає на паузу. Під вікнами відео з YouTube зупиняється через 12 с.
- **Годинник і монітор ПК.** Розміри годинника й «Рівень деталізації» тепер справді відрізняються на кожному розмірі.
- **Віджети на кількох екранах.** Код: [DeskScreens.cs](../src/Desktop/DeskScreens.cs). Віджет переходить на інший екран (значок на панелі віджета, меню, перетягування) або стоїть на обох: тоді на кожному екрані своя копія зі своїм місцем. У «Віджетах» є вибір для всіх одразу й «Поміняти екрани місцями», у пошуку дві такі самі команди. Групи сусідніх віджетів переходять разом і зберігають форму.
- **Монітор від’єднано.** Місце віджета діє для екрана й розміру його сітки (`on`), місця на інших екранах пам’ятаються (`was`, до 4; `fit` = місце вибрала програма). Копія зниклого екрана чекає й не з’являється вдруге. Раніше розкладка після такого лишалася збитою, як і після зміни роздільної здатності грою. Конфігурація та сама, v8.
- **`--sys` на машині без відеокарти.** Якщо в Linux немає карти, яка повідомляє навантаження, перевірка каже про це й не падає (так було на GitHub).
- **Для перевірок (лише тестова збірка).** `YAMATO_DATA=<тека>` дає живий запуск з окремими налаштуваннями поруч зі справжньою програмою; `--tube <посилання> <тека>` і `--tube-sheet <посилання> <png>` перевіряють YouTube наживо, потрібен інтернет.
- **Перевірено (L1/L2):** шість наборів, 248 `OK`, 0 `FAIL`; `--desk` і `--desk --lite` по 460 натискань з одним екраном і 90 з двома, 0 неробочих кнопок, 0 помилок розкладки й OpenGL; тестова й звичайна збірки для Linux компілюються.
- **Перевірено наживо (L3), Windows 11 (26300), RTX 3050, екран ноутбука:** відео з YouTube на справжньому столі під віджетами, 60 кадрів/с, приблизно 29 % одного ядра у процесах браузера під час гри й 0 % на паузі, пошук відео у вікні, відео з помилкою, коротке відео 19 с. Після виходу процесів браузера не лишається. Віджети: старт лише на екрані ноутбука з розкладкою на два екрани, копії не подвоїлися, місця збереглися.
- **Інсталятор:** тихе встановлення й видалення в тимчасовій теці, також поверх файлів 1.4 (`git archive v1.4`): старі файли прибрано, чужий файл лишився.
- **Опубліковано 24.12.2026:** PR №1 злито в `main` (`2ed60d5`), тег `v2.4.0`, [випуск](https://github.com/YamatoDied/Yamato-Desktop/releases/tag/v2.4.0) з інсталятором, `YamatoCore.exe` і `SHA256SUMS.txt`. CI пройшов на Windows і Linux. Завантажені з GitHub файли збігаються із сумами, `--update-check` бачить v2.4.0. На обох моніторах власника працює ця сама збірка, розкладка не змінилася.
- **Не перевірено:** перенесення віджета мишкою між двома справжніми моніторами й від’єднання кабелю, натискання «Поставити шпалерами» справжньою мишею (кнопку натискає сценарій `--tube`), вхід у Google, прямі ефіри, багатогодинна робота, блокування екрана під час відео, Windows 10, AMD та Intel, оновлення поверх 1.4.

### Локальне оновлення від 24.12.2026 · гілка `feat/daily-use`

Мета: дати причину відкривати Yamato щодня. Нових шпалер, пресетів і віджетів немає, головним став пошук.

- **Порядок результатів.** Першим іде розділ із найкращим збігом, тому Enter запускає програму, а не шпалери зі схожою назвою. Шпалери й віджети стоять після програм.
- **Як люди друкують.** Знаходить за неправильною розкладкою (`сркщьу`), першими літерами (`vsc`), словами в будь-якому порядку та українськими назвами відомих програм. Логіка в [Query.cs](../src/System/Query.cs), її ж використовує пошук у налаштуваннях.
- **Проєкти.** Тека з `.git`, `project.godot`, `*.csproj` тощо позначається як проєкт. Скануються й теки поруч із «Документами». Кожна тека має свою частку індексу, у проєкті читаються два рівні.
- **Нещодавнє.** Порожній пошук показує відкрите раніше, якщо запам'ятовування ввімкнене (початково вимкнене). Шляхи файлів лишаються в пам'яті, на диску лише хеші.
- **Клавіші.** `Alt+Space` можна вибрати в «Керуванні»; якщо її зайнято, працює `Ctrl+Alt+Y`. `Ctrl+Enter` відкриває термінал у проєкті або показує файл у папці, `Ctrl+Backspace` стирає слово. `YamatoCore.exe --search` відкриває пошук у запущеній копії.
- **Відкриті вікна.** Слово із заголовка (`ютуб` у вікні браузера) переводить у вже відкрите вікно. Назви вікон читаються, лише поки відкрито пошук, і ніде не зберігаються.
- **Дрібниці на щодень.** Пробачає одну помилку в назві програми (`chorme`). `Ctrl+C` копіює результат обчислення або шлях, `Ctrl+A` виділяє запит, `localhost:3000` відкривається в браузері, `2026-12-24` більше не рахується як віднімання.
- **Інтернет.** Останній рядок шукає в Google. Текст передається браузеру лише після вибору цього рядка.
- **Для перевірок.** `YAMATO_SCREEN=\\.\DISPLAY1` обмежує програму одним монітором.
- **Виправлено в другому колі (ніч, 03:34):**
  - Після запуску програми з пошуку наперед виходило випадкове старе вікно: список вікон «до запуску» був порожній, відколи прибрано док. Тепер він читається в момент запуску.
  - `Ctrl+X`, `Ctrl+W`, `Alt+F4` за відкритого пошуку діяли на програму під ним. Тепер ні.
  - Затиснутий Enter не проходить у запущену програму; пробіл не «залипає» після `Alt+Space`; `Alt+Tab` закриває пошук.
  - Список оновлюється сам, коли дочитано файли, програми чи вікна, а вибраний рядок лишається вибраним. Видалені файли не пропонуються.
  - Програми й файли читаються через 15 с після запуску; нові програми видно без перезапуску Yamato.
  - Фільм на весь екран на одному моніторі не вимикає гарячу клавішу на іншому.
  - Екранна клавіатура й віддалене керування можуть друкувати в пошук.
- **Перевірено (L1/L2):** шість наборів, 218 перевірок, 0 `FAIL`; `--desk` і `--desk --lite` по 458 натискань, 0 неробочих кнопок, 0 помилок розкладки й OpenGL; `--shot`; інсталятор. Клавіші перевіряє [KeyTests.cs](../src/Tests/KeyTests.cs): натискання подаються просто в обробник Windows, у систему нічого не друкується. Пошук серед 30 000 назв займає близько 7 мс.
- **Перевірено наживо (L3) на екрані ноутбука:** запуск, `Alt+Space` зайнята саме Yamato, `--search` відкриває й закриває пошук, вікно попереду не змінюється, індекс 10 516 назв і 28 проєктів, 0,9 % одного ядра з відкритим пошуком і 0 % у спокої.
- **Не перевірено наживо:** справжнє натискання `Alt+Space`, друк, запуск програми й перехід у вікно, `Ctrl+Enter`, рядок Google.

### Локальне оновлення від 23.12.2026

- **Автозапуск (Windows).** Якщо програми, на яку вказує запис `Run\YamatoCore`, уже немає, перемикач показує «вимкнено». Звичайний запуск переписує такий запис на поточний файл. Робочий запис на іншу копію, вимкнений автозапуск і запуск із тимчасової теки нічого не змінюють.
- **Іконки столу.** Віджети обходять іконки Windows. Сусідні віджети зсуваються разом. Розкладка зсувається один раз після запуску або зміни моніторів, коли два читання іконок поспіль однакові; порожньому столу програма вірить приблизно через 30 с. Рідне місце зберігається в `hx`/`hy`, віджет повертається туди, коли іконок немає. Віджет, поставлений на іконки вручну, лишається там (`ico`). Закріплені віджети не рухаються. «Скасувати» повертає попередню розкладку. Версія конфігурації та сама, v8.
- **Чіткість шпалер.** У журналі за 18.12 13 із 26 знижень роздільності не дали виграшу в часі GPU. Тепер зниження без виграшу скасовується, наступна спроба можлива через 1, 2, 4 … 16 хв. Важка сцена спершу малюється рідше, але не менш як ~60 разів на секунду, і лише потім втрачає роздільність. Після зміни сцени якість починається з повної.
- **Перевірено (L1/L2):** `Build.bat` — код 0, шість наборів, 179 `OK`, 0 `FAIL`, `--shot` та інсталятор зібрано. `--desk` і `--desk --lite` — код 0, по 458 натискань, 0 неробочих кнопок, 0 помилок розкладки й OpenGL. Набір `--test-desk` використовує координати 36 іконок зі справжнього столу: у 15 готових шаблонах під іконками було 9 із 43 віджетів, стало 0.
- **Не перевірено наживо (L3+):** виправлення запису автозапуску в реєстрі, зсув віджетів на справжньому столі після входу в Windows, чіткість під час гри. Програму після збірки не запускали.

### Локальне оновлення від 18.12.2026

- У Windows кнопка «Економія» знижує частоту сумісного вбудованого дисплея до 60 Гц. Вибір зберігається в `saver.display60`. Перевірка охоплює поточну роздільну здатність і режим драйвера. Відновлення враховує ручні зміни. FPS шпалер і ліміт RTSS залишаються окремими діями.
- Віджети перетягуються за картку без кнопки переміщення. «Розмір» перемикає доступні розміри, перетягування показує контур. У режимі сітки панель з’являється лише над активним віджетом. На столі й у налаштуваннях доступні «Скасувати» та «Зберегти». Автозбереження працює й без натискання кнопки.
- Перевірено `Build.bat setup` в окремому каталозі, шість наборів самотестів, 50 сцен, `--sys`, `--desk` та `--desk --lite`. Обидві перевірки інтерфейсу L1/L2 дали по 458 натискань, 0 неробочих кнопок та 0 помилок розкладки й OpenGL.
- На ноутбуці `--power-status` підтвердив поточні 144 Гц і підтримку 60 Гц через `CDS_TEST`. Застосування та відновлення перевірено на імітації пристрою. Реальну частоту не змінювали. Збірка й контрольні суми лежать у `out/widget-update/`. Активний процес і файли випуску в корені залишилися без змін.

---

## 1. Завершені етапи

- **Stage 0 — Технічний аудит і baseline:** **ЗАВЕРШЕНО**  
  - Звіти: [AI_AUDIT_2.0.md](specs/AI_AUDIT_2.0.md), [FEATURE_STATUS_2.0.md](FEATURE_STATUS_2.0.md), [TEST_BASELINE_2.0.md](specs/TEST_BASELINE_2.0.md).
- **Stage 1 — Product Vision, Design System, UX & 1:1 Concept Screens:** **ЗАВЕРШЕНО ТА ПОГОДЖЕНО**  
  - Документи: [PRODUCT_VISION_2.0.md](specs/PRODUCT_VISION_2.0.md), [DESIGN_SYSTEM_2.0.md](specs/DESIGN_SYSTEM_2.0.md), [UX_FLOWS_2.0.md](specs/UX_FLOWS_2.0.md), [CONCEPT_SCREENS_2.0.md](specs/CONCEPT_SCREENS_2.0.md), [IMPLEMENTATION_MAPPING_2.0.md](specs/IMPLEMENTATION_MAPPING_2.0.md).  
  - Макети 1:1: [concept-desktop.svg](specs/concepts/concept-desktop.svg), [concept-command-center.svg](specs/concepts/concept-command-center.svg), [concept-settings.svg](specs/concepts/concept-settings.svg).
- **Stage 2 — Release & Config Foundation:** **ЗАВЕРШЕНО** (специфікації: [CONFIG_MIGRATION_2.0.md](specs/CONFIG_MIGRATION_2.0.md), [BUILD_AND_RELEASE_2.0.md](specs/BUILD_AND_RELEASE_2.0.md)).
  - **Крок 2.1 (Безпека Shell, Safe Mode, `--guard`):**
    - У [WinInput.cs](../src/Platform.Windows/WinInput.cs) перехоплення клавіші `Win` (`0x5B/0x5C`) і `Alt+Space` вимкнені за замовчуванням (`WinKeyOptIn = false`, `AltSpaceOptIn = false`); додано реєстрацію та перевірку конфліктів глобальних хоткеїв (`RegisterHotKey` для `Ctrl+Alt+Y` і Quick Panel), блокування у повноекранному режимі (`FullInFront()`), а в `--safe` глобальні хуки миші/клавіатури не запускаються.
    - У [Program.cs](../src/Core/Program.cs), [App.cs](../src/Core/App.cs), [Scene.cs](../src/Engine/Scene.cs), [Shell.cs](../src/Panels/Shell.cs), [Desk.cs](../src/Desktop/Desk.cs) реалізовано `--safe` (без хуків, без Dock/Top Bar, без `Post.Blur` та `Bloom`, обмеження `30 FPS`) і crash-marker `boot.lock` (автоматичний перехід у Safe Mode після `>= 2` підряд падінь на старті; зняття після 60 с стабільної роботи або при чистому виході).
    - У [WinTasks.cs](../src/Platform.Windows/WinTasks.cs) та [WinOver.cs](../src/Platform.Windows/WinOver.cs) посилено `--guard <pid>`: фіксація активних AppBar у реєстрі (`AppBars`), автоматичний запуск `--guard` при приховуванні панелі/іконок або створенні AppBar, зняття завислих AppBar (`SHAppBarMessage(ABM_REMOVE)`) і відновлення taskbar/іконок при аварійному завершенні.
  - **Крок 2.2 (`Config.cs` v5, міграції, бекапи, `IL2026`):**
    - У [Config.cs](../src/Core/Config.cs) схему переведено на `Ver = 5` із новими полями (`Onboarded`, `SimpleMode`, `LiteGlass`, `ReducedMotion`, `CleanDesktop`, `IpGeoConsent = false`, `PaletteHotkey = "Ctrl+Alt+Y"`, `QuickPanelHotkey`, `WinKeyOptIn = false`, `AltSpaceOptIn = false`, `CornerTrigger = false`).
    - У [Data.cs](../src/System/Data.cs) примусово заборонено IP-геолокацію без `IpGeoConsent == true`.
    - Реалізовано `core.backup-v{old}.json` перед першим збереженням після апгрейду, карантин битого `core.json` (`core.corrupt-*`) + fallback на `.bak`, захист `ReadFailedWithoutBackup`, атомарний запис `.tmp` з `Flush(true)`, узгоджені межі `VizCount` (`16..160`), `VizGain` (`30..250`), `VizAlpha` (`20..100`).
    - Повністю прибрано `IL2026` у `Config.cs` та додано L1 self-test `--test-config` у [Test.cs](../src/Core/Test.cs).
  - **Крок 2.3 (Дефекти аудиту, ізоляція логів, попередження компіляції):**
    - У [WinSys.cs](../src/Platform.Windows/WinSys.cs) і [Test.cs](../src/Core/Test.cs) виправлено `WinSys.Front()` для порожнього фокусу (`GetForegroundWindow() == 0`) та екрана блокування без хибного `exit 1` у `--sys`.
    - Ізольовано логи `--text`, `--test-config`, `--shot`, `--desk`, `--sys` від робочого `%LOCALAPPDATA%\YamatoDesktop\core.log` ([App.cs](../src/Core/App.cs), [Test.cs](../src/Core/Test.cs), [Program.cs](../src/Core/Program.cs) з UTF-8 виводом).
    - Усунуто `CS0649` / `CS0414` у [Scene.cs](../src/Engine/Scene.cs), [Panel.cs](../src/Panels/Panel.cs) і [Wayland.cs](../src/Platform.Linux/Wayland.cs).
  - **Крок 2.4 (Канонічна збірка, staging та інсталятор):**
    - Вирівняно версії `2.0.0.0` у [native/app.manifest](../app.manifest) і [native/YamatoCore.csproj](../YamatoCore.csproj).
    - Оновлено [native/build.bat](../Build.bat) під staging-вихід `native/out/staging/win-x64` із підтримкою `--skip-tests` та `setup`; додано кореневу точку входу [build-native.bat](../Build.bat); архівні legacy-скрипти перенесено в `extras/legacy/` із deprecation-заглушкою в [Build.bat](../Build.bat).
    - Оновлено [extras/Build-Installer.iss](../installer/Build-Installer.iss) під `YamatoCore.exe` (UA/EN, без вимоги Edge/Chrome, upgrade поверх 1.4/1.5 зі збереженням даних користувача, відновлення Windows Shell при uninstall).
  - **Фактичні результати перевірок (2026-12-08):**
    - `cmd /c build-native.bat` → `exit 0` (`native/out/staging/win-x64/YamatoCore.exe`, `ProductVersion 2.0.0+...`, `FileVersion 2.0.0.0`); **0 помилок**, **0 `IL2026`**, **0 `CS0649`**, **0 `CS0414`**.
    - `--text` → `exit 0` (10/10 `OK`).
    - `--test-config` → `exit 0` (11/11 `OK`: `state.json`, `v2`, `v3`, `v4`, `core.backup-v*`, `Viz*` межі, карантин і fallback з `.bak`).
    - `--shot "%TEMP%\yamato-core-test"` → `exit 0` (усі 21 сцена `OK`, без помилок).
    - `--sys` → `exit 0` (`in front 1 ms: the desktop`, `OK`).
    - `--desk "%TEMP%\yamato-stage2-desk"` → `exit 0` (`gl error 0, layout problems 0`).
    - Робочий `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався (`log_unchanged=True`).
    - Наявність Inno Setup 6 (`ISCC.exe`): знайдено (`iscc_found=True`); тестовий staging-інсталятор не збирався й не публікувався без дозволу власника. Живе середовище та L4/L5 інсталятор/uninstall/crash-тести ще не запускалися.
- **Stage 3 — Design System у коді:** **ЗАВЕРШЕНО** (специфікації: [DESIGN_SYSTEM_2.0.md](specs/DESIGN_SYSTEM_2.0.md), [CONCEPT_SCREENS_2.0.md](specs/CONCEPT_SCREENS_2.0.md), [IMPLEMENTATION_MAPPING_2.0.md](specs/IMPLEMENTATION_MAPPING_2.0.md)).
  - **Крок 3.1 (`Theme.cs`):**
    - Створено [Theme.cs](../src/Desktop/Theme.cs) із `PaletteTheme` / `Theme.Cur` (`GraphiteDark` як базова палітра `Yamato Graphite` під майбутню світлу тему): поверхні `BgVoid..BgSurfacePressed`, акценти `AccentCyan`/`AccentViolet` + `AdaptiveAccent` і `InkOn`, текст/контури `InkPrimary..BorderFocus`, статуси `StatusOk`/`StatusWarn`/`StatusError`, відступи `Sp1..Sp8`, радіуси `RadiusWidget` (`20`, `WidgetRadius`), `RadiusOverlay` (`16`), `RadiusPanel` (`12`), `RadiusRow` (`10`), `RadiusCard` (`8`), та ролі типографіки `TypeHero..TypeMicro`.
  - **Крок 3.2 (Графітове тонування скла та `Lite Glass`):**
    - У [Canvas.cs](../src/Engine/Canvas.cs) додано опційний параметр `uint tint = 0` у `Canvas.Glass(...)` та змішування тону в шейдері `Canvas.FS` (`k == 4`), що дає холодний графіт (`#10151F`) без додаткових draw-викликів.
    - У [Theme.cs](../src/Desktop/Theme.cs) реалізовано `SurfaceL1` (L1 `Matte Canvas Glass` із кутовим сяйвом `<= 14%`, `1 px` `BorderHairline` та fallback-градієнтом `#D8111620 -> #CC0D121A` для `LiteGlass`) і `SurfaceL2` (L2 `Command Surface` для `Peek`, `Toast`, `Menu`).
    - У [Look.cs](../src/Desktop/Look.cs) оновлено `Style = 0` (`Yamato Graphite`, `Round(0) = 0.116f`, `Ink` через `AdaptiveAccent`, `Card` із `liteGlass`), збережено пресети сумісності `1..3` (`iOS`, `Pixel`, `Nothing`) із підтримкою `liteGlass`.
    - У [App.cs](../src/Core/App.cs) при `C.LiteGlass || SafeMode` пропускається `Post.Blur` і у `Canvas.Draw(...)` / `FrameOver(...)` передається `v.Scene.Tex` замість `Blur[1].Tex`.
  - **Крок 3.3 (`Reduced Motion` та уніфікація контролів):**
    - У [Ui.cs](../src/Desktop/Ui.cs), [App.cs](../src/Core/App.cs), [Desk.cs](../src/Desktop/Desk.cs) і [Panel.cs](../src/Panels/Panel.cs) реалізовано `C.ReducedMotion`: миттєві переходи hover/press у `Ui.Step`, без зсуву у `PeekDraw`/`Toast`, прискорені переміщення по сітці (`dt * 28`) та перемикання стеків (`dt * 26`), миттєвий скрол у `Panel`, скорочений `App.Animate`. Додано іконки `Ico.Lock` та `Ico.Warn`.
    - У [Theme.cs](../src/Desktop/Theme.cs) реалізовано уніфіковані 7-станові контролі (`Head`, `Button`, `Row`, `Chip`, `Switch`, `Pick`, `Slide`, `EmptyState`, `ErrorState`).
    - У [Panel.cs](../src/Panels/Panel.cs) переведено фон вікна (`BgBase`), бічну панель (`BgVoid`, індикатор `3×20 dp` + `AccentCyanSoft`), поле вводу та базові контролі (`Head`, `Switch`, `Pick`, `Slide`, `Chip`, `Button`) на токени `Theme`.
    - У [native/build.bat](../Build.bat) виправлено CRLF-переноси рядків (усунуто помилку `goto :after_tests` при `--skip-tests`); у [Program.cs](../src/Core/Program.cs) і [Test.cs](../src/Core/Test.cs) додано `--lite` для перевірки `--desk` у режимі `LiteGlass + ReducedMotion`.
  - **Фактичні результати перевірок (2026-12-08):**
    - `cmd /c build-native.bat` → `exit 0` (`native/out/staging/win-x64/YamatoCore.exe`); **0 помилок**, **0 `IL2026`**, **0 `CS0649`**, **0 `CS0414`**.
    - `--text` → `exit 0` (10/10 `OK`).
    - `--test-config` → `exit 0` (11/11 `OK`).
    - `--shot "%TEMP%\yamato-core-test"` → `exit 0` (усі 21 сцена `OK`).
    - `--sys` → `exit 0` (`in front 2 ms: the desktop`, `OK`).
    - `--desk "%TEMP%\yamato-stage3-desk"` → `exit 0` (`gl error 0, layout problems 0`).
    - `--desk "%TEMP%\yamato-stage3-desk-lite" --lite` (`LiteGlass = true`, `ReducedMotion = true`) → `exit 0` (`gl error 0, layout problems 0`).
    - Візуально перевірено згенеровані скріншоти (`desk0.png`, `yamato-stage3-desk-lite/desk0.png`, `panel-look.png`, `more-wx.png`).
    - Робочий `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався (`log_unchanged=True`).
- **Stage 4 — Desktop Canvas і віджети:** **ЗАВЕРШЕНО (L1–L3)** (специфікації: [UX_FLOWS_2.0.md](specs/UX_FLOWS_2.0.md), [DESIGN_SYSTEM_2.0.md](specs/DESIGN_SYSTEM_2.0.md), [CONCEPT_SCREENS_2.0.md](specs/CONCEPT_SCREENS_2.0.md), [IMPLEMENTATION_MAPPING_2.0.md](specs/IMPLEMENTATION_MAPPING_2.0.md)).
  - **Крок 4.1 (`Normal` / `Edit Mode`, динамічний `Bottom` + `WorkArea`, `Clean Desktop`):**
    - У [Desk.cs](../src/Desktop/Desk.cs) замінено фіксований `Bottom = 84` на `BottomOf(dockOn)` (`26 dp` без Dock / `84 dp` з Dock) та додано врахування `WorkArea` (`WX, WY, WW, WH`) у `GridOf(v, dockOn)` і `Toast(...)`.
    - Розділено **Normal Mode** і **Edit Mode** (`editMode`, `SetEditMode`, `Tidy`, `DrawEditBar`, `DrawEditPicker`): у Normal Mode випадковий drag вимкнений; в Edit Mode показується сітка блоків, рамки віджетів, кнопки видалення (з 6 с Undo-пігулкою) й ресайз за кутову ручку (клік перемикає розміри, drag показує preview блоків), верхня панель (`Додати віджет` / `Вирівняти` / `Готово`) та 3-колонковий швидкий пікер.
    - Реалізовано `CleanDesktop` (`SetCleanDesktop`, команда `"clean"`): приховує віджети й зупиняє зайвий polling без видалення `C.Places`. Інтегровано команди `"edit"` / `"clean"` у [WinInput.cs](../src/Platform.Windows/WinInput.cs) (меню трею та глобальний хоткей `Ctrl+Alt+E`), [App.cs](../src/Core/App.cs), [Panel.cs](../src/Panels/Panel.cs) і [Shell.cs](../src/Panels/Shell.cs).
  - **Крок 4.2 (Cooldown у Smart Stacks, виправлення таймера та `--test-desk`):**
    - У [Data.cs](../src/System/Data.cs) виправлено виклик `TickTimer()` (був випадково закоментований) та додано потокобезпечний `WxUpdated`.
    - У [Config.cs](../src/Core/Config.cs) і [Desk.cs](../src/Desktop/Desk.cs) додано `StackCooldown = 15.0` с, детермінований вибір `SmartWant`/`StepSmart` (`timer > rem > now > wx`), ручну паузу автовибору `SmartHold` при прокрутці колесом та візуальні індикатори `Auto`/`Locked` у `Desk.Stack` та контекстному меню стопки.
    - У [Test.cs](../src/Core/Test.cs), [Program.cs](../src/Core/Program.cs) і [native/build.bat](../Build.bat) додано L1 self-test `--test-desk` (19 перевірок без OpenGL).
  - **Крок 4.3 (Ручне місто в `Weather` та уніфікація 14 віджетів):**
    - У [Weather.cs](../src/Widgets/Weather.cs) і [Panel.cs](../src/Panels/Panel.cs) реалізовано пошук міста через Open-Meteo Geocoding API за явним запитом (`GeoCity`, `ParseGeo`, `SearchCity`, `wid:wx` пошук і скидання, перемикач `IpGeoConsent` вимкнений за замовчуванням) і чесні 3 стани (`Місто не вибрано` / `Погода недоступна` / `Оновлюю прогноз…`).
    - У [Widgets.cs](../src/Widgets/Widgets.cs), [Widgets2.cs](../src/Widgets/Widgets2.cs), [Weather.cs](../src/Widgets/Weather.cs) і [Activity.cs](../src/Widgets/Activity.cs) уніфіковано падінги (`16 dp` для `1×1`, `20 dp` для більших), семантичні токени `Theme`, `Draw.Empty` / `Draw.Error`, `TextT` для динамічних чисел, чесне `–` для недоступного датчика в `Pc`, обробку `Помилка`/`Error` в `Calc` та `Empty`-стан для `Act`.
  - **Крок 4.4 (Розширені headless-перевірки Stage 4):**
    - У [Test.cs](../src/Core/Test.cs) додано візуальні сценарії `stage4-edit.png`, `stage4-edit-picker.png`, `stage4-clean.png`, `stage4-en.png`, `stage4-empty-en.png`, `stage4-dpi150.png`, `stage4-dpi200.png`.
  - **Фактичні результати перевірок (2026-12-09):**
    - `cmd /c "C:\Users\yamat\Desktop\YamatoDesktop\build-native.bat"` → `exit 0` (`native/out/staging/win-x64/YamatoCore.exe`); **0 помилок**, **0 `IL2026`**, **0 `CS0649`**, **0 `CS0414`**.
    - `--text` → `exit 0` (10/10 `OK`).
    - `--test-config` → `exit 0` (11/11 `OK`).
    - `--test-desk` → `exit 0` (19/19 `OK`).
    - `--shot "%TEMP%\yamato-core-test"` → `exit 0` (усі 21 сцена `error 0`, `OK`).
    - `--sys` → `exit 0` (`OK`).
    - `--desk "%TEMP%\yamato-stage4-desk"` → `exit 0` (`gl error 0, layout problems 0`).
    - `--desk "%TEMP%\yamato-stage4-desk-lite" --lite` → `exit 0` (`gl error 0, layout problems 0`).
    - Візуально перевірено PNG (`desk0.png`, `desk2.png`, `stage4-edit.png`, `stage4-edit-picker.png`, `stage4-clean.png`, `stage4-en.png`, `stage4-dpi150.png`, `more-wx.png`, `stack-0.png`, `panel-wid-wx.png` та `--lite` скріншоти); робочий `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався (`Length = 81396`, `2026-12-08 20:05:39 UTC`).
    - Примітка: L4 жива взаємодія мишею/клавіатурою на реальному Windows Desktop для Edit Mode / Clean Desktop / `Ctrl+Alt+E` та живий мережевий виклик Open-Meteo Geocoding API ще не запускалися.
- **Stage 5 — Command Center (`QuickPanel`, `CommandPalette`, декомпозиція `Shell.cs`):** **ЗАВЕРШЕНО (L1–L3)** (специфікації: [UX_FLOWS_2.0.md](specs/UX_FLOWS_2.0.md), [DESIGN_SYSTEM_2.0.md](specs/DESIGN_SYSTEM_2.0.md), [CONCEPT_SCREENS_2.0.md](specs/CONCEPT_SCREENS_2.0.md), [IMPLEMENTATION_MAPPING_2.0.md](specs/IMPLEMENTATION_MAPPING_2.0.md)).
  - **Крок 5.1 (Декомпозиція `Shell.cs` і незалежність від Dock / Top Bar):**
    - У [Shell.cs](../src/Panels/Shell.cs) виділено самостійне overlay-вікно `Center` та окремі компоненти `Quick` ([QuickPanel.cs](../src/Panels/QuickPanel.cs)) і `Palette` ([CommandPalette.cs](../src/Panels/CommandPalette.cs)), які відкриваються незалежно від `DockOn` і `BarOn` (`DockOn = false`, `BarOn = false` залишаються вимкненими за замовчуванням).
    - У [App.cs](../src/Core/App.cs) та [Desk.cs](../src/Desktop/Desk.cs) додано `BgPaused`, брудний перерахунок `Shell.Center`, оновлення медіа-ключа `"now"` за відкритої Quick Panel та обробку команд `"quickpanel"`, `"palette"`, `"pausebg"`.
  - **Крок 5.2 (`QuickPanel`, `Profiles` і системний трей):**
    - У [Profiles.cs](../src/Core/Profiles.cs) додано `AutoHold`, фіксацію причини автоперемикання (`LastAuto`, `LastReason`), `StatusText()` і `QuickItems()` для 2×2 контекстних профілів.
    - Створено [QuickPanel.cs](../src/Panels/QuickPanel.cs) (`380×560 dp` + `24 dp` поле тіні на базі `Theme.SurfaceL2`): шапка (статус профілю + `AutoHold` + переходи в Command Palette і Settings), 2×2 контекстні профілі, 2×2 дії столу (`Редагувати стіл`, `Сховати/Показати віджети`, `Наступні шпалери`, `Пауза фону`), SMTC міні-картка медіа + майстер-гучність і вбудований вибір аудіовиходу (`T.Outs`), підвал зі статусом монітора/режиму і посиланням у Налаштування.
    - У [WinInput.cs](../src/Platform.Windows/WinInput.cs) лівий клік іконки трею відкриває `"quickpanel"` (з fallback на `Panel.Show()` у `--safe`), додано пункти трею `Центр керування` і `Палітра команд (Ctrl+Alt+Y)`; опційний кутовий тригер (`CornerTrigger = false` за замовчуванням) активується лише при явному ввімкненні після `0.28 с` утримання курсора.
  - **Крок 5.3 (`CommandPalette` і глобальні хоткеї):**
    - Створено [CommandPalette.cs](../src/Panels/CommandPalette.cs) (`580×470 dp` + `24 dp` поле тіні на базі `Theme.SurfaceL2`): фокусне поле пошуку `46 dp` (бейджик `Ctrl+Alt+Y`, кирилиця, миттєвий калькулятор `Calc.Eval`), порожній запит (4 швидкі дії + 4 часті програми), групована видача (`Обчислення`, `Команди й налаштування`, `Програми` з рейтингом `AppUse`, `Файли` з `Files.Find`) та повна клавіатурна навігація (`↑`/`↓`, `Tab` перехід між секціями, `Home`/`End`, `PgUp`/`PgDn`, `Enter`, `Esc`).
    - У [WinInput.cs](../src/Platform.Windows/WinInput.cs) додано `Tab` (`0x09 -> 11`), фільтрацію клавіатури для Quick Panel (перехоплює лише `Esc`) та незалежний запуск `Ctrl+Alt+Y` (`Alt+Space` і `Win` залишаються `false` opt-in та вимкнені у `SafeMode` і `FullInFront()`).
  - **Крок 5.4 (Headless L1–L3 тести Command Center):**
    - У [Test.cs](../src/Core/Test.cs), [Program.cs](../src/Core/Program.cs) і [native/build.bat](../Build.bat) додано `--test-shell` (14 перевірок `FakeOverPlatform`: незалежність від Dock/Bar, геометрія `380×560` / `580×470`, `Esc`, `SafeMode` fallback, порожня палітра 4+4, `Down`/`Tab`/`Home`/`Enter`, калькулятор `= 84,15`, click outside, `pausebg`, `AutoHold`, opt-in `CornerTrigger`) і 5 візуальних рендерів у `--desk`: `stage5-quickpanel.png`, `stage5-quickpanel-en.png`, `stage5-palette-empty.png`, `stage5-palette-search.png`, `stage5-palette-calc.png`.
  - **Фактичні результати перевірок (2026-12-09):**
    - `cmd /c "native\build.bat"` → `exit 0` (`native/out/staging/win-x64/YamatoCore.exe`); **0 помилок**, **0 `IL2026`**, **0 `CS0649`**, **0 `CS0414`**.
    - `--text` → `exit 0` (10/10 `OK`).
    - `--test-config` → `exit 0` (11/11 `OK`).
    - `--test-desk` → `exit 0` (19/19 `OK`).
    - `--test-shell` → `exit 0` (14/14 `OK`).
    - `--shot "%TEMP%\yamato-core-test"` → `exit 0` (усі 21 сцена `error 0`, `OK`).
    - `--sys` → `exit 0` (`OK`).
    - `--desk "%TEMP%\yamato-stage5-desk"` → `exit 0` (`gl error 0, layout problems 0`).
    - `--desk "%TEMP%\yamato-stage5-desk-lite" --lite` → `exit 0` (`gl error 0, layout problems 0`).
    - Візуально перевірено PNG (`stage5-quickpanel.png`, `stage5-quickpanel-en.png`, `stage5-palette-empty.png`, `stage5-palette-search.png`, `stage5-palette-calc.png`, `shell-idle.png` та `--lite` скріншоти); робочий `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався (`Length = 81396`, `2026-12-08 20:05:39 UTC`), `native/build.bat` зберіг `CRLF` (`LF = 0`).
    - Примітка: L4 жива взаємодія глобальних хоткеїв/трею/кутового тригера на реальному Windows Desktop і живий аудіо/SMTC-перемикач на реальних пристроях ще не запускалися.
- **Stage 6 — Settings, 2-кроковий Onboarding і Профілі (L1–L3):** **ЗАВЕРШЕНО**
  - **Крок 6.1 (`Config`, `Profiles` і базова структура `Panel`):**
    - У [Config.cs](../src/Core/Config.cs) додано `DetectDefaultEn()`, `BackupInfo()` та `ResetDefaults()` (збереження безпечних дефолтів: `DockOn = false`, `BarOn = false`, `WinKeyOptIn = false`, `AltSpaceOptIn = false`, `CornerTrigger = false`, `IpGeoConsent = false`).
    - У [Profiles.cs](../src/Core/Profiles.cs) додано `SwitchEvent`, журнал перемикань `History` та глибоке копіювання `Duplicate(Prof)` із фіксацією ручних/автоперемикань у `Go(...)`.
    - [Panel.cs](../src/Panels/Panel.cs) переведено на `sealed partial class Panel` (`940×640 dp`, токени `Theme.cs`, стартова сторінка `"home"`), оновлено навігацію (`Головна`, `Шпалери`, `Віджети`, `Вигляд` із підвкладками `Стиль і кольори` / `Годинник` / `Звук і спектр`, `Профілі`, `Керування і панелі`, `Система` та групою `МОЇ ЗАПИСИ`, нижній індикатор `v5 · Graphite` / `Lite` / `Safe Mode`), додано вбудований пошук по налаштуваннях (`SearchCatalog` / `SearchSettings` / `SearchResultsPage` з навігацією `↑`/`↓`/`Enter`/`Esc` і підсвіткою цільового параметра) та перемикач режимів `Простий / Експерт` (`C.SimpleMode`).
  - **Крок 6.2 (`PanelHome` — Головна, Керування, Профілі, Система):**
    - Створено [PanelHome.cs](../src/Panels/PanelHome.cs): банери `SafeMode` / recovery з `core.json.bak` / помилки читання, статус-картка `HomePage()` з 3 швидкими пресетами (`Баланс`, `Продуктивність`, `Чистий стіл`), ключовими перемикачами (`Запускати разом із Windows`, `Lite Glass`, `Reduced Motion`, приватність погоди) і безпечним скиданням; оновлено `ControlsPage()` (блочний вибір хоткеїв `Command Palette` і `Quick Panel` через `PickBlock`, індикація конфліктів, `CornerTrigger`, Експерт-опції `Alt+Space` / `Win` / `Top Bar`, опційний `Dock`); оновлено `ProfPage()` (`AutoHold`, `Duplicate`, журнал `History`).
  - **Крок 6.3 (2-кроковий Onboarding і автостарт):**
    - Створено [Onboarding.cs](../src/Panels/Onboarding.cs) (`StartOnboarding`, `NextOnboardStep`, `SetOnboardPreset`, `CompleteOnboarding`, `SkipOnboarding`): Крок 1 — мова (`Українська` / `English` з автовизначенням) і гарантії першого запуску; Крок 2 — вибір стартового пресета, `Lite Glass`, ручний вибір міста погоди (`Київ`, `Львів`, `Одеса`, `London` + пошук) із **строго вимкненим `IpGeoConsent = false`** за замовчуванням.
    - У [App.cs](../src/Core/App.cs) додано автоматичне відкриття Onboarding при реальному запуску (`!C.Onboarded && !SafeMode && !Report && !NoSave`).
  - **Крок 6.4 (L1–L3 тести та візуальний аудит):**
    - У [Test.cs](../src/Core/Test.cs), [Program.cs](../src/Core/Program.cs) і [native/build.bat](../Build.bat) додано `--test-panel` (13 перевірок `FakeOverPlatform`: стартова сторінка `Home` + `SimpleMode`, пошук UA/EN/хоткеїв, `ApplyPreset(0..2)`, Onboarding крок 1→2 з `IpGeoConsent == false`, `CompleteOnboarding`, `SkipOnboarding`, `ApplyHotkeys`, `Profiles.Duplicate`, запис у `History`, `Config.ResetDefaults`) та 6 сценаріїв візуального рендеру (`stage6-home.png`, `stage6-home-en.png`, `stage6-search.png`, `stage6-controls-expert.png`, `stage6-onboard-1.png`, `stage6-onboard-2.png`).
    - Виправлено 4 дефекти, виявлені при первинному візуальному аудиті PNG (очищення `searchText` у `Go(...)`, ширина заголовка в шапці `Panel.cs`, динамічна кнопка `"Редагувати стіл"` на `Home`, окремі 2-рядкові блоки `PickBlock` для хоткеїв у `ControlsPage`, висота картки приватності в `Onboarding`).
  - **Фактичні результати перевірок (2026-12-09):**
    - `cmd /c "native\build.bat"` → `exit 0` (`native/out/staging/win-x64/YamatoCore.exe`); **0 помилок**, **0 попереджень поза CA1416** (`IL2026`, `CS0649`, `CS0414` = 0).
    - `--text` → `exit 0` (10/10 `OK`).
    - `--test-config` → `exit 0` (11/11 `OK`).
    - `--test-desk` → `exit 0` (19/19 `OK`).
    - `--test-shell` → `exit 0` (14/14 `OK`).
    - `--test-panel` → `exit 0` (13/13 `OK`).
    - `--shot "%TEMP%\yamato-core-test"` → `exit 0` (усі 21 сцена `error 0`, `OK`).
    - `--sys` → `exit 0` (`OK`).
    - `--desk "%TEMP%\yamato-stage6-desk"` → `exit 0` (`gl error 0, layout problems 0`; desktop `376/404 MB`, panel `307/338 MB`).
    - `--desk "%TEMP%\yamato-stage6-desk-lite" --lite` → `exit 0` (`gl error 0, layout problems 0`; desktop `351/380 MB`, panel `284/315 MB`).
    - Повторно візуально перевірено виправлені PNG (`stage6-home.png`, `panel-dock.png`, `stage6-controls-expert.png`, `stage6-onboard-2.png` та `--lite` `stage6-home.png`) — накладань/обрізань немає; робочий `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався (`Length = 81396`, `2026-12-08 20:05:39 UTC`), `native/build.bat` зберіг `CRLF` (`LF_ONLY=0`).
    - Примітка: L4 жива взаємодія в реальній Windows-сесії (реальне перше відкриття Onboarding, інтерактивний вибір хоткеїв/міста, системний трей) і профілювання релізного контуру належать до **Stage 7**.
- **Stage 7 — Надійність, продуктивність і сумісність (L1–L3 + документація):** **ЗАВЕРШЕНО**
  - **Крок 7.1 (Життєвий цикл, Sleep/Wake, Lock/Unlock і відновлення після GPU reset):**
    - У [Platform.cs](../src/System/Platform.cs) додано `Paused`, `NeedsReset`, `AcknowledgeReset()` та `MonitorSig(List<View>)` (фіксація розширення, частоти `Hz`, масштабу DPI, `Main`, `WorkArea`).
    - У [WinPresent.cs](../src/Platform.Windows/WinPresent.cs) додано виявлення `Dx.DeviceLost` (`wglDXLockObjectsNV` 3 збої поспіль та DXGI `DXGI_ERROR_DEVICE_REMOVED`/`RESET`/`HUNG`).
    - У [WinInput.cs](../src/Platform.Windows/WinInput.cs) додано обробку `WM_POWERBROADCAST` (сон/пробудження), `WM_WTSSESSION_CHANGE` через `WTSRegisterSessionNotification` (Lock/Unlock Windows), `WM_DISPLAYCHANGE` і `SPI_SETWORKAREA`, пропуск `Icons()` при `Paused`/`FullInFront()`, rate-limited відновлення DXGI у `Check()` (макс. 2 перезапуски за 60 с із паузою ≥2 с і fallback на OpenGL) та повне звільнення ресурсів (`DestroyWindow(pad)` на thread-власнику, `CloseHandle(timer)`, `wglDeleteContext`, `WTSUnRegisterSessionNotification`) у `Dispose()`.
  - **Крок 7.2 (Оптимізація пам’яті, рендеру і frame pacing):**
    - У [App.cs](../src/Core/App.cs) додано `EvalBootLock`, `EffectiveFps`, перевикористовуваний буфер `lumScratch`, режим паузи у `Run()` (`P.Pump(400)`, `Data.SetPaused(true)`), негайну реакцію на `P.NeedsReset`, виклик `v.Free()` при завершенні, а також усунено зайві HDR/Glow/Blur витрати для вікна налаштувань `Desk.Panel.View` (перемальовка лише по `Dirty`/анімації з використанням розмитої текстури `Views[0]`).
    - У [Data.cs](../src/System/Data.cs) і [WinSys.cs](../src/Platform.Windows/WinSys.cs) додано зупинку/паузу опитування датчиків, `pdhBuf` для усунення постійних алокацій PDH та `PdhCloseQuery`/`Com.Free` у `Dispose()`.
  - **Крок 7.3 (Приватна діагностика без персональних даних):**
    - Створено [Diagnostics.cs](../src/Core/Diagnostics.cs): `Scrub` (маскування `%USERPROFILE%`, `%LOCALAPPDATA%`, шляхів `C:\Users\<name>\` і `/home/<name>/`, імені користувача/хоста із захистом слова `"Yamato"`), `BuildSnapshot` (виключно технічні прапори та телеметрія без `Note`, `Tasks`, `Rems`, `WCity`, `Own`, `Pins`, `Usage`), `WriteReport` (ротація до 5 файлів + `crash-latest.txt`).
    - У [Program.cs](../src/Core/Program.cs) підключено краш-репорти + негайне `WinTasks.RestoreAll()` у `UnhandledException`, `TaskScheduler.UnobservedTaskException` та CLI `--test-rel` / `--bench`.
    - У [PanelHome.cs](../src/Panels/PanelHome.cs) і [Panel.cs](../src/Panels/Panel.cs) додано кнопку `Зберегти діагностику` у `SysPage` і запис у `SearchCatalog`.
  - **Крок 7.4 (Тести `--test-rel`, бенчмарки `--bench` та документація):**
    - У [Test.cs](../src/Core/Test.cs) і [native/build.bat](../Build.bat) додано `--test-rel` (10 перевірок L1) і `--bench` / `--bench --lite` (9 сценаріїв профілювання включно з 400-кадровим soak і контролем steady-state пам’яті).
    - Створено [PERFORMANCE_REPORT_2.0.md](PERFORMANCE_REPORT_2.0.md), [TEST_PLAN_2.0.md](TEST_PLAN_2.0.md), [KNOWN_ISSUES_2.0.md](KNOWN_ISSUES_2.0.md).
  - **Фактичні результати перевірок (2026-12-09):**
    - `cmd /c "native\build.bat"` → `exit 0` (**0 помилок**, **0 попереджень поза `CA1416`**, `IL2026`/`CS0649`/`CS0414` = 0).
    - `--text` (10/10 `OK`), `--test-config` (11/11 `OK`), `--test-desk` (19/19 `OK`), `--test-shell` (14/14 `OK`), `--test-panel` (13/13 `OK`), `--test-rel` (10/10 `OK`).
    - `--shot "%TEMP%\yamato-core-test"` → `exit 0` (усі 21 сцена `error 0`, `OK`).
    - `--sys` → `exit 0`, `OK`.
    - `--desk "%TEMP%\yamato-stage7-desk"` → `exit 0`, `gl error 0, layout problems 0` (`desktop 329/358 MB`, `panel 267/298 MB`).
    - `--desk "%TEMP%\yamato-stage7-desk-lite" --lite` → `exit 0`, `gl error 0, layout problems 0` (`desktop 352/382 MB`, `panel 252/283 MB`).
    - `--bench` (Full Graphite, Intel Iris Xe): `Clean 15.10/18.98 ms`, `Typical 13.80/16.48 ms`, `Control Center 11.04/12.61 ms`, `Dual 17.47/18.89 ms`, `4K HiDPI 18.68/19.92 ms`; 400-frame soak: `f50=348/375(h0) -> f200=347/376(h0) -> f400=344/373(h0) MB` (`steady f200->400=-3/-3(h0) MB`, `glErr 0`).
    - `--bench --lite` (Lite Glass, Intel Iris Xe): `Clean 14.32/17.27 ms`, `Typical 4.94/5.58 ms`, `Control Center 5.43/6.12 ms`, `Dual 9.02/10.05 ms`, `4K HiDPI 8.70/9.17 ms`; 400-frame soak: `f50=290/318(h0) -> f200=289/319(h0) -> f400=286/315(h0) MB` (`steady f200->400=-3/-4(h0) MB`, `glErr 0`).
    - Візуально перевірено `panel-look.png`, `panel-wid.png`, `panel-sys.png`, `stage6-home.png` після оптимізації `Panel.View` — візуальних дефектів немає; `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався (`Length = 81396`, `2026-12-08 20:05:39 UTC`), `native/build.bat` зберіг `CRLF` (`LF_ONLY=0`).
    - Примітка: живий L4-чеклист у реальній Windows-сесії (див. [TEST_PLAN_2.0.md](TEST_PLAN_2.0.md)) залишається неперевіреним до прямого дозволу власника.
- **Stage 8 — Документація, staging інсталятор, контрольовані L4/L5 перевірки та Windows RC1:** **ЗАВЕРШЕНО**
  - **Крок 8.1 (Метадані, `--guard 0` і хеші релізу):**
    - У [YamatoCore.csproj](../YamatoCore.csproj) додано PE-метадані (`Product = Yamato Desktop`, `Company = YamatoDied`, `AssemblyTitle`, `Description`, `Copyright`).
    - У [WinTasks.cs](../src/Platform.Windows/WinTasks.cs) додано швидкий шлях `if (pid <= 0) { RestoreAll(); return 0; }` для миттєвого відновлення Windows Shell в інсталяторі/деінсталяторі (`--guard 0`).
    - У [native/build.bat](../Build.bat) виправлено парсинг `%ISCC%` та `%ProgramFiles(x86)%` у блоці `setup` (переходом `goto :after_setup`) і додано автоматичну генерацію `native/out/staging/SHA256SUMS.txt` (зі збереженням `CRLF`, `LF_ONLY=0`).
  - **Крок 8.2 (Оновлення користувацької документації 2.0 RC1):**
    - Повністю переписано під актуальну нативну 2.0 RC1: [README.md](../README.md), [README.uk.md](../README.uk.md), [README.txt](../README.txt), [RELEASE-2.0.md](RELEASE-2.0.md), оновлено [FEATURE_STATUS_2.0.md](FEATURE_STATUS_2.0.md), [TEST_PLAN_2.0.md](TEST_PLAN_2.0.md), [KNOWN_ISSUES_2.0.md](KNOWN_ISSUES_2.0.md).
  - **Крок 8.3 (Staging-артефакти і SHA-256):**
    - `cmd /c "native\build.bat setup"` → `exit 0` (**0 помилок**, **0 попереджень поза `CA1416`**, усі 77 перевірок L1 `OK`).
    - `native/out/staging/win-x64/YamatoCore.exe`: **15 533 472 Б**, `FileVersion = 2.0.0.0`, SHA-256 `cae55579f37308b5afe513c7014d78609e58572f9912bcc79aaa1cd78166f072`.
    - `native/out/staging/YamatoDesktop-2.0-Setup.exe`: **7 170 745 Б**, `FileVersion = 2.0.0.0`, SHA-256 `33714257849366cfc05d0d330cd4d78b9b40308aaf4143362818ae84022dfbb4`.
  - **Крок 8.4 (Контрольована жива перевірка L4 на Win 11 Build 26200 + RTX 3050, зі збереженням/відновленням конфігу):**
    - `--safe --for 6`: `exit 0`, `174` кадри, `private 335 MB / working set 156 MB`, `boot.lock` прибрано.
    - `--for 8`: `exit 0`, `\\.\DISPLAY5` (`1920x1080@180Hz`) `1406` кадрів за `8.5 s` (`gpu 1.33 ms`, `quality 1.00`, `private 387 MB`), перекритий `\\.\DISPLAY1` — `1` кадр (`gpu 0.00 ms`).
    - `single-instance` + `--quit`: перший процес завершився чисто (`ExitCode = 0`).
    - `boot.lock = "2"`: автоматичне ввімкнення `Safe Mode`, `screen check: 9 of 9 points match` (`\\.\DISPLAY5`), `boot.lock` видалено.
    - `--guard 0` (`exit 0`, `1037 ms`, очищено тестовий `AppBars`) та `--guard <pid>` (`exit 0`); зайвих процесів `0`.
  - **Крок 8.5 (Ізольована L5 перевірка інсталятора в `%TEMP%\yamato-l5-install`):**
    - Clean install: `exit 0`, встановлено лише 5 файлів (`YamatoCore.exe`, `README.txt`, `LICENSE`, `unins000.exe`, `unins000.dat`), встановлений exe пройшов `--text`, `--test-config`, `--test-rel`.
    - Simulated upgrade поверх 1.4/1.5: `exit 0`, legacy-файли та `app\` видалені, дані в `%LOCALAPPDATA%\YamatoDesktop` збережено.
    - Clean uninstall: `exit 0`, папка видалена повністю, `core.json` і `state.json` не змінено, записів автозапуску/процесів немає.
  - Примітка: ручні апаратні L4-сценарії (миша, жива 3D-гра, OS Sleep/Wake, Bluetooth-гарнітура) і Linux (**Stage 9**) лишаються відкритими згідно з [KNOWN_ISSUES_2.0.md](KNOWN_ISSUES_2.0.md). Staging RC не публікувався і не пушився.

- **Stage 9 — Linux stabilization (посилення коду, пакування, офлайн L0/L1, чесні UI-обмеження та матриця сумісності):** **ЗАВЕРШЕНО (в межах Windows-хоста)**
  - **Посилення Linux-бекенду та CLI/IPC:**
    - У [Unix.cs](../src/Platform.Linux/Unix.cs) розширено `MapKey` (`Tab` `0xff09`/`0xfe20 -> 11`, `PgUp` `0xff55 -> 9`, `PgDn` `0xff56 -> 10`, `Ctrl+V`, UTF-32 кирилиця), додано `IsAllowedIpcCommand` (`panel`/`quit`/`next`/`lock`/`edit`/`clean`/`pausebg`), виправлено `CloseSingle()` (не видаляє сокет без активного `server`) та винесено екранований XDG-генератор `BuildAutostartDesktop`.
    - У [X11.cs](../src/Platform.Linux/X11.cs) підключено `MonitorSig`, `FullFront()` (через `_NET_WM_STATE_FULLSCREEN`), `ParseDpiScale` (`Xft.dpi` + fallback на `GDK_SCALE`) і повний `Dispose()` (`glXDestroyContext`, `XDestroyWindow`, `XFreeCursor`, `XFreeColormap`, `XCloseDisplay`).
    - У [Wayland.cs](../src/Platform.Linux/Wayland.cs) підключено `MonitorSig`, виправлено витік некерованого рядка у `SetCursor` та розширено `Dispose()` (`Drop`, `xkb_*_unref`, `wl_cursor_theme_destroy`, `eglDestroyContext`, `eglTerminate`, `wl_display_disconnect`).
    - У [LinuxSys.cs](../src/Platform.Linux/LinuxSys.cs) додано `ShouldUseX11Front` (не запускає `xprop` у Wayland-сесії без `YAMATO_BACKEND=x11`).
    - У [Program.cs](../src/Core/Program.cs) (і паритетно в [WinInput.cs](../src/Platform.Windows/WinInput.cs)) додано CLI-команди `--edit` / `--clean` та тестований хелпер `PickLinuxBackend`.
  - **Чесні повідомлення інтерфейсу на Linux:**
    - У [PanelHome.cs](../src/Panels/PanelHome.cs) (`HomePage`, `SysPage`, `ControlsPage`) і [Onboarding.cs](../src/Panels/Onboarding.cs) (`DrawOnboardStep1`, `DrawOnboardStep2`) розділено текст для `!OperatingSystem.IsWindows()` (XDG autostart, банер і картка керування без неіснуючих Linux-хоткеїв/трею/Dock/Top Bar). Поведінка й скріншоти Windows лишилися без змін.
  - **Пакування, скрипти та документація Linux (строго LF, `CR=0`):**
    - Оновлено [native/build.sh](../installer/build-linux.sh) (`out/staging/linux-$ARCH`, усі 6 L1-тестів, опційний `--shot` за наявного дисплея, AppImage через `$ARCH`, `SHA256SUMS-linux-$ARCH.txt`) і створено user-space скрипти [native/install-linux.sh](../installer/install-linux.sh) та [native/uninstall-linux.sh](../installer/uninstall-linux.sh).
    - Створено [LINUX_COMPATIBILITY_2.0.md](LINUX_COMPATIBILITY_2.0.md), оновлено [native/README.md](../README.md), [README.md](../README.md), [README.uk.md](../README.uk.md), [RELEASE-2.0.md](RELEASE-2.0.md), [FEATURE_STATUS_2.0.md](FEATURE_STATUS_2.0.md), [KNOWN_ISSUES_2.0.md](KNOWN_ISSUES_2.0.md).
  - **Фактичні результати перевірок (2026-12-09):**
    - Офлайн Linux (`--source "%USERPROFILE%\.nuget\packages"`, без завантаження з мережі): `dotnet build -c Release -r linux-x64` і `dotnet publish -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true` → **`exit 0`**, **0 помилок**, **0 попереджень поза `CA1416`**, ELF (`7F 45 4C 46`) **`17 619 246` Б**, SHA-256 `fa2c3fb09d166a756fbc298ee6361ce71db496fe8c63f7809e8576aa6f0d1e0b`.
    - Повторна канонічна Windows staging-збірка `cmd /c "native\build.bat setup"` (відновлено `win-x64`) → **`exit 0`**, **0 помилок**, **0 попереджень поза `CA1416`**.
    - Усі **84 перевірки L1 OK** (`L1_FAIL=0`): `--text` **17/17 OK**, `--test-config` **11/11 OK**, `--test-desk` **19/19 OK**, `--test-shell` **14/14 OK**, `--test-panel` **13/13 OK**, `--test-rel` **10/10 OK**.
    - `--shot` → `exit 0` (**21/21 сцена `error 0`**, `OK`); `--desk` → `exit 0` (`gl error 0, layout problems 0`); `--sys` → `exit 0` (`OK`).
    - Оновлені staging-артефакти у `native/out/staging/`:
      - `win-x64/YamatoCore.exe`: **15 537 568 Б**, SHA-256 `be2dd6ade46380443ed0b3515d5f67ae830595efa0a9d2e07b709c108aa014bf`.
      - `YamatoDesktop-2.0-Setup.exe`: **7 173 873 Б**, SHA-256 `2062e4a4178078618aafb62c30c6b5df7d16aa101f6eb735c87b1c3b125bb2a1`.
    - Контроль безпеки й переносів: `native/build.bat` зберіг `CRLF` (`LF_ONLY=0`), усі `native/*.sh` — `LF` (`CR=0`), активних процесів `YamatoCore` = `0`, `%LOCALAPPDATA%\YamatoDesktop\core.log` не змінювався Stage 9 (`86 016` Б від 16:18:37 UTC зі Stage 8).
    - **Чесний блокер для живого Linux L4:** на поточному Windows-хості немає WSL і Docker, тому живі сесії X11/Wayland (L2–L5 на Linux) ще потребують запуску на реальній Linux-машині чи VM за інструкцією в [LINUX_COMPATIBILITY_2.0.md](LINUX_COMPATIBILITY_2.0.md).

- **Clean-up & Native 2.0 Overhaul (Після-Stage 9 ревізія та переробка ядра, UX і телеметрії):** **ЗАВЕРШЕНО (L0–L4 + L5 build)**
  - **Крок 1 (Видалення HTML/legacy та винесення GLSL-шейдерів):** видалено `app/`, `YamatoHost.cs`, `YamatoDesktop.exe`, `linux/`, `WinHand.cs`, архівні `extras/*` й root-доки 1.x; винесено 21 шейдер у `wallpapers/*.glsl` + `_header.glsl`/`_grade.glsl` і додано автоматичне завантаження папки `%LOCALAPPDATA%\YamatoDesktop\wallpapers\` (`Scenes.EnsureWallpapersDir`, `Scenes.LoadUserScenes`, `Scenes.UserWallpapers`, `Scenes.VerifyAll`).
  - **Крок 2 (Прибирання Dock/TopBar і P0-аудит):** прибрано Dock/TopBar/Launchpad/HideTaskbar/HideIcons/`netsh`, збережено незалежний Command Center (`Shell.cs`, `QuickPanel.cs`, `CommandPalette.cs`), замінено небезпечну міжпроцесну ін’єкцію іконок у `explorer.exe` (`VirtualAllocEx`) на read-only `IUIAutomation` у `WinInput.cs`, виправлено витоки ресурсів/дедлоки/device-lost цикли (`GL.cs`, `WinPresent.cs`, `Win.cs`, `WinTasks.cs`, `WinOver.cs`, `App.cs`, `Canvas.cs`, `Ui.cs`, `Font.cs`, `Decoder.cs`, `Picture.cs`, `Config.cs`, `Data.cs`, `Weather.cs`, `Activity.cs`, `Profiles.cs`, `Files.cs`, `AppUse.cs`, `Unix.cs`, `LinuxSys.cs`) та оптимізовано важкі шейдери (`glass`, `rain`, `blackhole`, `aurora`).
  - **Крок 3 (Професійний моніторинг ПК без прав адміністратора):** у [WinSys.cs](../src/Platform.Windows/WinSys.cs), [LinuxSys.cs](../src/Platform.Linux/LinuxSys.cs), [Data.cs](../src/System/Data.cs), [Widgets.cs](../src/Widgets/Widgets.cs) (`Pc`), [Desk.cs](../src/Desktop/Desk.cs) і [Panel.cs](../src/Panels/Panel.cs) додано: навантаження по кожному ядру CPU та частоту MHz (`NtQuerySystemInformation(8)` / `CallNtPowerInformation(11)`), модель CPU/GPU, commit пам’яті, DXGI VRAM + PDH рушії GPU (`3D/Video/Copy`), читання/запис диска `PhysicalDisk`, мережу `↓/↑ MB/s`, логічні диски та Top-5 процесів за CPU/RAM (`NtQuerySystemInformation(5)`), 5 адаптивних розмірів `Pc` (`1×1`..`4×2`) + панель деталей `520×480` Peek.
  - **Крок 4 (1-хвилинний Onboarding, папка шпалер, UX віджетів):** переписано [Onboarding.cs](../src/Panels/Onboarding.cs) (`UA|EN` у шапці + 4 візуальні пресети у Кроці 1; 4 живі мініатюри шпалер + кнопка папки шпалер + 8 швидких міст + пошук погоди з вимкненим `IpGeoConsent` + автозапуск і `Lite Glass` у Кроці 2); додано 4-й пресет `Ігри + Моніторинг` у [PanelHome.cs](../src/Panels/PanelHome.cs); у [Panel.cs](../src/Panels/Panel.cs) — браузер папки `wallpapers/`, кнопку `⚙` і бейдж розміру на кожній картці віджета, перенос чіпів у `WidOne`, фокус на `Yamato Graphite`; у [Desk.cs](../src/Desktop/Desk.cs) — `ShowTip`, `⚙` і бейдж розміру при ресайзі; фікси `Cal.Peek` (`грудня`), `Calc ^`, `QuickPanel` unmute-on-drag, `CommandPalette` `Ctrl+V`.
  - **Крок 5 (Збірка, інсталятор, тести, документація):** оновлено [Build.bat](../Build.bat) (`CRLF` збережено, перевірка помилки `SHA256SUMS`), [Build-Installer.iss](../installer/Build-Installer.iss) (`MinVersion=10.0.18362`, прибрано `mining\`), розширено [Test.cs](../src/Core/Test.cs) (`Scenes.VerifyAll()`, нові L1-перевірки й візуальні скріншоти), оновлено `README*` і `docs/*`.
  - **Крок 6 (Чиста коренева структура проєкту та фікс створення `wallpapers/`):**
    - Впорядковано корінь репозиторію: згруповано код у `src/{Core,Engine,Desktop,Widgets,Panels,System,Platform.Windows,Platform.Linux}`, винесено шейдери в кореневу папку `wallpapers/`, скрипти інсталяції в `installer/`, специфікації Stage 0–2 у `docs/specs/`, прибрано обгортки `native/` / `extras/` / `build-native.bat` і залишено єдиний кореневий [Build.bat](../Build.bat), що збирає `YamatoCore.exe` і `YamatoDesktop-2.0-Setup.exe` **прямо в корінь** (`bin/`/`obj/` у `%TEMP%\YamatoDesktop\`).
    - Виправлено баг у [Scene.cs](../src/Engine/Scene.cs): `EnsureWallpapersDir(dataDir)` тепер гарантовано створює `%LOCALAPPDATA%\YamatoDesktop\wallpapers\README.txt` (замість запису в корінь `YamatoDesktop\`), а також підтримує portable-папку `wallpapers\` поруч із `YamatoCore.exe`.
  - **Фактичні результати перевірок фінальної збірки (2026-12-09):**
    - `cmd /c "call .\Build.bat"` → **`exit 0`**, **0 помилок**, **0 попереджень поза `CA1416`** (`Build.bat` = `CRLF`, `installer/*.sh` = `LF` без `CR`, кореневі `bin/`/`obj/`/`out/` відсутні).
    - Артефакти у корені проєкту та хеші в [docs/SHA256SUMS.txt](SHA256SUMS.txt):
      - `YamatoCore.exe`: **`12 293 479` Б**, SHA-256 `7b5e86954f1f14cabe013ff6870a940341a8c1d4440ec0e87791d9ad45998803`.
      - `YamatoDesktop-2.0-Setup.exe`: **`7 763 740` Б**, SHA-256 `9b60fcb581fca1cdace712ceb1668148e7ce3f87f11a28da6921eeb233082f64`.
    - **90/90 перевірок L1 `OK`:** `--text` (`17/17`), `--test-config` (`12/12`, включно з `EnsureWallpapersDir` -> `wallpapers/README.txt`), `--test-desk` (`22/22`), `--test-shell` (`14/14`), `--test-panel` (`15/15`), `--test-rel` (`10/10`).
    - `--shot` → `exit 0` (`21/21` GLSL сцена `VerifyAll` + render `error 0`, `OK`).
    - Живі L4-прогони після переструктуризації: `--for 6` (`exit 0`, `279/147 MB`, підтверджено створення `%LOCALAPPDATA%\YamatoDesktop\wallpapers\README.txt`, активних процесів Yamato = `0`). (Бенчмарки `--bench` / `--desk` / `--sys` та візуальний аудит PNG пройдено безпосередньо перед переміщенням файлів із ідентичним C#/GLSL кодом: `--sys` OK, `--bench` Clean `0,97 ms` / Typical `1,06 ms` / 4K `1,48 ms` на RTX 3050, `--for 10` та `--safe --for 6` OK).

- **Yamato 2.1 — Stages A–E (коміт `e3de77d`, 2026-12-11):** **ЗАВЕРШЕНО (L1–L3)** (дизайн: [docs/stage-1.5/](stage-1.5/), план і критерії: [IMPLEMENTATION_MAPPING_2.1.md](stage-1.5/IMPLEMENTATION_MAPPING_2.1.md)).
  - **A — Основа:** конфіг `Ver 5 -> 6` (стилі iOS/Pixel/Nothing прибрано, бекап `core.backup-v5.json`), токени поверхонь і семантичні радіуси 2.1 у [Theme.cs](../src/Desktop/Theme.cs), моноширинний голос (`Cascadia Mono` / `Consolas`) у [Font.cs](../src/Engine/Font.cs).
  - **B — Desktop Horizon:** у [Desk.cs](../src/Desktop/Desk.cs) годинник-якір унизу ліворуч + структурна колонка праворуч угорі, drag віджетів лише в Edit Mode, L0-годинник у [ClockWidget.cs](../src/Widgets/ClockWidget.cs), профіль моніторингу ПК у [Profiles.cs](../src/Core/Profiles.cs).
  - **C — Command Center:** [QuickPanel.cs](../src/Panels/QuickPanel.cs) `400×590 dp` (живий заголовок, 5 профілів, дії столу, стан ПК, якість скла); [CommandPalette.cs](../src/Panels/CommandPalette.cs) `620×480 dp` (вкладки Усе/Команди/Програми/Файли, `=` калькулятор, `+` задача).
  - **D — Settings:** реальні прев’ю власних фото/відео, виправлено відсутню сцену `grid`, задачі/нагадування/нотатку винесено з бічної панелі (доступні з палітри), підписи версії 2.1 / v6.
  - **E — Onboarding:** Horizon-схеми і виправлена підказка Edit Mode.
  - Перевірки на момент коміту: усі самотести OK; `--bench` у середньому `1.15 ms` (`Full`) / `0.99 ms` (`Lite`) на 1080p, RTX 3050.
  - **Ще не підтверджено (критерії L3–L5 з `IMPLEMENTATION_MAPPING_2.1.md §5`):** багатогодинний прогін у живій сесії Windows 11, кілька моніторів і гаряча зміна DPI, батарейний тест, повторний бенчмарк на Iris Xe.

- **Релізна гігієна 2.1 (Фази 0–1 плану, 2026-12-12):** **ЗАВЕРШЕНО**
  - **Єдине джерело версії:** `<Version>2.1.0</Version>` у [YamatoCore.csproj](../YamatoCore.csproj) (`AssemblyVersion`/`FileVersion` похідні); у коді — `AppInfo.Full` / `AppInfo.Short` ([Program.cs](../src/Core/Program.cs)) для діагностики, бенчмарку, User-Agent погоди, підписів у Settings і Onboarding; [Build-Installer.iss](../installer/Build-Installer.iss) читає версію з `YamatoCore.exe` (`GetVersionComponents`); [build-linux.sh](../installer/build-linux.sh) читає її з `.csproj`; `app.manifest` → `2.1.0.0`.
  - **Інсталятор:** тепер `YamatoDesktop-2.1-Setup.exe` (назва з версії exe у [Build.bat](../Build.bat)).
  - **`SHA256SUMS.txt`:** виправлено формат (раніше обидва хеші в одному рядку) — тепер по рядку на файл, сумісно з `sha256sum -c`.
  - **Приватність `--sys`:** більше не визначає місце за IP (`ipwho.is` / `ipapi.co`); прогноз погоди для фіксованого міста лише з `--sys --net`.
  - **Документація:** README / README.uk оновлено до 2.1, створено [RELEASE-2.1.md](RELEASE-2.1.md), виправлено 131 бите посилання (`../native/…`, `specs/…`) у цьому файлі та `CONCEPT_SCREENS_2.0.md`; повернуто `CLAUDE.md` (вказівник на `GEMINI.md`).
  - **Фактичні результати перевірок (2026-12-12, Windows 11, RTX 3050):**
    - `cmd /c "call .\Build.bat"` → **`exit 0`**: 0 помилок, лише `CA1416`; усі 6 L1-наборів OK (`--text` 17, `--test-config` 12, `--test-desk` 22, `--test-shell` 14, `--test-panel` 15, `--test-rel` 10 = **90/90**), `--shot` OK.
    - `YamatoCore.exe`: `FileVersion 2.1.0.0`; `YamatoDesktop-2.1-Setup.exe`: `2.1.0.0`; обидва хеші з `docs/SHA256SUMS.txt` збігаються з файлами.
    - `--sys` → `exit 0`, `weather: skipped (no network without --net)`.
    - Не запускалися: `--desk`, `--bench`, живі L4/L5 сценарії, інсталятор.
- **Фази 2–5 плану (2026-12-12):** **ЗАВЕРШЕНО в межах цього ПК** (коміти `4e0674d` і наступний; кроки назовні — лише з дозволу)
  - **Фаза 2 — CI і якість:** [.github/workflows/ci.yml](../.github/workflows/ci.yml): Windows (`Build.bat --no-shot`) + Ubuntu 24.04 (`build-linux.sh`, `--shot` / `--desk` / `--sys` під Xvfb + Mesa llvmpipe), **ще не запускався** (гілка не запушена). `CA1416` → 0: `Win`, `WinSys`, `WinTasks` мають `[SupportedOSPlatform("windows")]`; увімкнено `TreatWarningsAsErrors`. Шляхи `bin/obj` перенесено в [Directory.Build.props](../Directory.Build.props) (усунуто `MSB3539` і появу `obj\` у корені). `Log.Once` ([Program.cs](../src/Core/Program.cs)): 44 порожні `catch` тепер пишуть перший збій кожного місця в `core.log`, решта 24 — свідоме best-effort прибирання (kill/delete/join/dispose, сам логер). `Build.bat --no-shot`; `build-linux.sh` більше не ховає збій `--shot` за конвеєром.
  - **Фаза 3 — живі перевірки (лише доступне тут):** `--desk` (`gl error 0, layout problems 0`, 78 PNG, візуально переглянуто), `--bench` / `--bench --lite` (`OK`, Full 0.81–1.55 ms, Lite 0.61–1.07 ms, сценарії 1–5), `--sys` OK. Багатогодинний прогін, кілька моніторів, сон, Windows 10 VM, Linux VM — **не виконувалися** (немає VM/WSL; потрібна людина біля ПК).
  - **Фаза 4 — реліз:** підготовлено [RELEASE_CHECKLIST.md](RELEASE_CHECKLIST.md) (кроки, назви файлів релізу для перевірки оновлень, варіанти підпису, чернетка PR); оновлено [RELEASE-2.1.md](RELEASE-2.1.md). Push / PR / тег / Release — **не виконувалися**.
  - **Фаза 5 — після релізу:**
    - Перевірка оновлень [Update.cs](../src/System/Update.cs): Налаштування → Система → «Перевірити оновлення» та `--update-check`; лише за натисканням, GitHub Releases `releases/latest`, лише файли цього репозиторію, інсталятор використовується тільки при збігу SHA-256 з `SHA256SUMS.txt` релізу. Наживо перевірено шлях помилки (ліміт GitHub API), решта — L1-тестом.
    - `Panel.cs` (714 → 405 рядків) розбито на [PanelWall.cs](../src/Panels/PanelWall.cs), [PanelWidgets.cs](../src/Panels/PanelWidgets.cs), [PanelNotes.cs](../src/Panels/PanelNotes.cs); `Desk.cs` (714 → 260) — на [DeskGrid.cs](../src/Desktop/DeskGrid.cs), [DeskStacks.cs](../src/Desktop/DeskStacks.cs), [DeskDraw.cs](../src/Desktop/DeskDraw.cs). Рядки перенесено без змін (звірено автоматично).
    - Самотести: L1-набори й `--desk` перенесено в [src/Tests/SelfTests.cs](../src/Tests/SelfTests.cs), компілюються лише з `-p:YamatoTests=true` (власні `obj-tests`/`bin-tests`). `Build.bat` і `build-linux.sh` збирають тестову збірку, ганяють на ній 6 наборів і перевіряють, що `YamatoCore.exe` для користувачів відмовляє (`exit 2`). Виграш у розмірі малий (~25 КБ), головне — у продукті немає тестового коду.
    - `#nullable enable` у перших файлах: `Update.cs`, `Diagnostics.cs`, `AppUse.cs`, `TaskSys.cs`, `Viz.cs`, `Look.cs`.
  - **Фактичні результати (2026-12-12, Windows 11, RTX 3050):** `Build.bat` → `exit 0`, 0 помилок і 0 попереджень; **92/92** L1 (`--test-rel` 12 з новими `Log.Once` і `Updates`); `--shot` OK; `YamatoCore.exe --test-rel` → `exit 2`; хеші з `docs/SHA256SUMS.txt` збігаються з файлами; крос-збірка `linux-x64` → 0 попереджень (запуск на Linux тут неможливий).

- **План UX 2.2 «кожна кнопка працює» (Фази 0–5, 2026-12-12)** — за аналізом власника: частина кнопок нічого не робила, налаштування криві, готові пресети слабкі.
  - **Фаза 0 — швидкі фікси: ЗАВЕРШЕНО**
    - Кнопка «Перетягнути» (✥) на панелі віджета тепер працює і поза режимом редагування ([Desk.cs](../src/Desktop/Desk.cs): `editMode || grab`); підказка першого запуску більше не обіцяє, що віджети просто тягнуться.
    - «F2» не існувало (зареєстровано лише `Ctrl+Alt+E`): усі тексти в Onboarding / Віджети / Desk виправлено; підказка онбордингу показує справжній хоткей палітри.
    - Обрізані кнопки «Відж…» / «Гот…» у панелі редагування: новий `Theme.ButtonWidth` міряє тим самим шрифтом, яким малює `Theme.Button`.
    - Прибрано «v5 OK» / «схема v5» — тепер `AppInfo.Short` і `Config.Ver`; прибрано марну картку «Yamato Graphite» зі сторінки «Вигляд» і застарілий пункт пошуку про iOS/Pixel/Nothing; виправлено опис годинника; Linux-банер більше не згадує Док і Верхню панель; пошук підсвічує «Редагувати на столі» і «Новий профіль».
    - Quick Panel і Command Palette на малих / HiDPI екранах більше не обрізаються знизу: `FitScale` зменшує масштаб, щоб уся панель влазила в робочу область.
    - «Наступні шпалери» (`next`) проходять і власні GLSL-сцени, і зі свого фото переходять на першу сцену; «Вимкнути Yamato Core» питає підтвердження.
    - Результати: тестова збірка в `%TEMP%` (корінний `YamatoCore.exe` запущено — його не чіпали): **96/96** L1 (`--test-desk` 26: +4 нові перевірки), `YamatoCore.exe --test-rel` → `exit 2`, `--shot` OK, `--desk` → `gl error 0, layout problems 0`, `stage4-edit.png` переглянуто (кнопки повні).
  - **Фаза 1 — конфіг v7 і профілі: ЗАВЕРШЕНО** (реєстр налаштувань перенесено у Фазу 4 разом із новою структурою сторінок — він залежить від неї)
    - [Config.cs](../src/Core/Config.cs) `Ver = 7`: більше не читаються й не пишуться Док / Верхня панель / `Pins` / `Dirs` (вилучені ще в 2.0), а також поля, яких не показував жоден екран (`music`, `clks`, `clkd`, `clkg`, `vizs`, `vizgp`, `vizgl`, `vizmg`, `vizt`, `vizr`, `vizpk`, `vizrf`, `pc.gr`, `prof.cs`). Перед першим збереженням лишається `core.backup-v6.json`. `Desk.GridOf` більше не залежить від доку.
    - [Profiles.cs](../src/Core/Profiles.cs): профіль тепер справді зберігає й повертає вигляд годинника, розмір віджетів, спектр (стиль / місце / колір / висота / дзеркало) і назви під віджетами (раніше ці поля писались у файл, але не застосовувались). Старі профілі без них нічого не змінюють.
    - Результати: **98/98** L1 (`--test-config` 13: +v6→v7; `--test-panel` 16: +профіль повертає вигляд), `--test-rel` → `exit 2` у збірці для людей, `--shot` OK, `--desk` → `gl error 0, layout problems 0`.
  - **Фаза 2 — один реєстр команд: ЗАВЕРШЕНО**
    - Новий [Commands.cs](../src/Core/Commands.cs): назви (і назви «коли увімкнено»), короткі підписи, іконки, слова для пошуку, `Keep`, `External`. З нього будуються: плитки Quick Panel, швидкі дії й команди Command Palette, меню трею (Windows), allowlist Linux-IPC; виконує все один `Desk.Command` (невідома команда пишеться в лог).
    - Прибрано «Закріпити віджети» (`C.Locked`, команда `lock`, перемикач на сторінці «Віджети», пункт трею й палітри): Edit Mode і ручка ✥ — уже явні дії, а замок лише робив кнопки панелі віджета «мертвими». Додано команду `autohold`.
    - Результати: **100/100** L1 (`--test-shell` 17: +id трею/Quick Panel/палітри існують і IPC = зовнішні команди; +кожна команда справді щось змінює; +підписи плиток), `--test-desk` 25 (перевірку замка видалено), `--test-rel` → `exit 2` у збірці для людей, `--shot` OK, `--desk` → `gl error 0, layout problems 0`, `stage5-quickpanel.png` переглянуто.
  - **Фаза 3 — «Набори» й «Скасувати»: ЗАВЕРШЕНО**
    - Один каталог `Profiles.Sets` (Щоденний, Фокус, Мінімал, Ігри, Музика, Моніторинг): сцена, кольори, затемнення, вигляд годинника, спектр, віджети. Його показують Головна (сітка 3×2 замість 4 «пресетів», що затирали стіл), сторінка профілів («Готові набори»), Quick Panel і палітра; онбординг бере назви й описи звідти ж.
    - `ApplySet` більше не руйнує стіл: набір стає окремим профілем, поточний стіл лишається «Мій стіл», повторний клік просто вмикає той самий набір. `Put` (лише перший запуск і скидання) кладе набір прямо на стіл.
    - Загальне «Скасувати» (`Desk.Remember`/`UndoLast`, 8 с): прибраний віджет чи стопка, застосований набір, видалений набір, «Скинути до стандартних» (стіл + набори). Пілюля на столі й така сама смуга внизу налаштувань.
    - Результати: **103/103** L1 (`--test-panel` 19: +набір окремим профілем і Undo, +6 наборів з існуючими віджетами/сценами, +Undo видаленого набору й віджета), `--test-rel` → `exit 2` у збірці для людей, `--shot` OK, `--desk` → `gl error 0, layout problems 0`; `stage6-home.png`, `panel-prof.png`, `onboard-1.png` переглянуто.
  - **Фаза 4 — структура налаштувань: ЗАВЕРШЕНО**
    - Перемикач «Простий / Експерт» і `C.SimpleMode` прибрано. Рідкісні параметри сторінки — під одним рядком «Додатково ▾» (Вигляд: світіння й назви; Шпалери: швидкість/яскравість/насиченість; Звук: де/кольори/висота/смужки; Керування: Alt+Space і Win). Пошук такого параметра сам відкриває «Додатково».
    - «Головна» → «Огляд»: стан столу, сітка наборів і швидкі дії з реєстру команд (Сховати, Шпалери, Пауза фону, Знайомство); дублікати перемикачів (автозапуск, Lite, рух), рядок погоди й скидання звідти прибрано. «Профілі» → «Набори».
    - «Система» розбита на секції: Мова, Запуск, Продуктивність (Lite, рух, батарея, FPS), Монітори (лише якщо їх більше одного), Діагностика й оновлення, Небезпечна зона (скидання з підтвердженням і «Скасувати» + вимкнення).
    - Пошуковий каталог став реєстром налаштувань `Panel.Settings` (сторінка, рядок, слова, «Додатково», поля Config).
    - Результати: **105/105** L1 (`--test-panel` 21: +реєстр покриває кожне поле-налаштування Config, називає лише існуючі поля й сторінки; +пошук знаходить і позначає параметр із «Додатково»), `--test-rel` → `exit 2` у збірці для людей, `--shot` OK, `--desk` → `gl error 0, layout problems 0`; `panel-sys.png`, `stage6-home.png`, `stage6-controls-expert.png` переглянуто.
  - **Фаза 5 — перевірки «кожна кнопка працює»: ЗАВЕРШЕНО**
    - `--desk` тепер робить аудит кнопок налаштувань (`ButtonAudit`): кожна зона з дією на 15 сторінках натискається, стан (Config, Panel, Desk, набори, Shell) порівнюється до/після. Кнопка без змін натискається ще раз після кожної іншої кнопки своєї сторінки (уже вибраний варіант), і лише та, що не змінює нічого ніколи, вважається «мертвою». Пропускаються кнопки, що чіпають справжню систему: автозапуск, глобальні клавіші, мережа, діалоги файлів, Провідник, закриття вікна. Результат: **284 натиснуто, 0 мертвих** (перевірено, що аудит ловить: до виправлення відбитка він знайшов 7 «мертвих» через невидимий стан, яких насправді не було).
    - `--desk` ловить текст, що не влазить у кнопку, перемикач чи рядок вибору (`Theme.Fits`, лише в тестах): **0**; перевірено навмисно задовгою назвою (1 проблема → відкочено).
    - Панель наведення віджета біля верхнього краю тепер стоїть усередині його верху, а не під ним, де лягала на панель віджета нижче.
    - Під час цієї фази я сам зламав підписи `Theme.Button` і назви `Theme.Switch` (масив PowerShell з'їв рядки `c.Text`); помітив на `stage4-edit.png` і відновив до коміту. Аудит кнопок і перевірка переповнення такого не ловлять (кнопки працювали, текст не малювався) — це видно лише на знімках.
    - Результати: **105/105** L1, `--test-rel` → `exit 2` у збірці для людей, `--shot` OK, `--desk` → `gl error 0, layout problems 0`, аудит 284/0; `stage4-edit.png`, `stage4-en.png`, `panel-sys.png` переглянуто.
  - **Повна збірка (2026-12-12):** з дозволу власника YamatoCore закрито штатно (`--quit`), повний `Build.bat` → `exit 0`: кореневий `YamatoCore.exe`, тестова збірка з L1-наборами, `YamatoDesktop-2.1-Setup.exe`, оновлений `docs/SHA256SUMS.txt`. Живі перевірки L4/L5 не проводились.

---

**Аудит від 17.12.2026** · [Висновки та відтворення](audit-2026-12-17/README.md) · [Повний звіт](audit-2026-12-17/index.html). Для `29fb686` виявлено чотири критичні проблеми продукту й окремий ризик перезапису двох файлів у тестовому `--desk`. До ізоляції тесту не запускати його на особистому профілі. Код продукту не змінювався.

- 17.12 · Виправлення № 01–06, 08, 21. Ізольовано прихований запуск, розділено стан відновлення та банер, захищено новіший формат, майстер працює на чернетці, панель запитує датчики й показує відсотки.

- 17.12 · № 07, 09–12, 17, 19, 22. Знімки налаштувань для скасування, захист діагностики, порядок відновлення DXGI, звільнення ресурсів медіа, обмеження FPS і пошук у всіх наборах.

- 17.12 · № 18, 20. Підвищено контраст, додано фокус із клавіатури, очищення й налаштування історії, керування індексом. Запуски враховуються після успішного виклику, за згодою.

- 17.12 · № 13–16. Версія 2.2.0. Інсталятор перевіряє доступ до конкретних файлів і просить закрити програму. Збірка створює суми для поточних артефактів. CI перевіряє маніфест та сценарії аудиту.

- 17.12 · Огляд із прев’ю розкладки, графітова і світла панель, кольори столу, три режими, дев’ять шаблонів, окрема автоматизація та сторінка продуктивності.

- 17.12 · Бібліотека сцен з улюбленими, історією, фільтрами, переглядом при наведенні та ротацією. Редактор віджетів отримав закріплення позиції, копії, напрямні, непрозорість та скасування змін.

- 18.12 · Сторінка «Економія» й кнопка на огляді та у швидкій панелі. Окремі ліміти FPS для фону та ігор, полегшена графіка, Windows AC/DC, ASUS через G-Helper, журнал відновлення. За замовчуванням змінюється тільки Yamato.

- 18.12 · Фінальна збірка 6738539. Windows Build.bat setup, 132 перевірки L1, 21 сцена, 17 сценаріїв попереднього аудиту, 13 додаткових перевірок, --desk, --bench у двох режимах і --sys пройшли. Звірено дві версії й SHA-256. Linux x64 скомпільовано. На ноутбуці перевірено читання стану, зовнішні зміни виконувалися лише на моделі. [Протокол](validation-2.2/README.md).

- 2.3 · 50 вбудованих GLSL-сцен, 29 нових авторських композицій. Категорії природи, міста, космосу й дизайну. Стабільні ключі 2.2 та побудова мініатюр біля видимої частини галереї.

- 2.3 · 15 пресетів. Відносні координати та резервний компактний режим для малих екранів, окреме застосування оригіналу зі збереженням персональних змін.

- 2.3 · Вісім нових циферблатів, стабільні індекси десяти попередніх. Кільця відображають реальні хвилини та години. Підписи дат українською та англійською.

- 2.3 · Окремі розділи «Пресети», «Годинник» і «Мої столи». Спільна геометрія для галереї, майстра та огляду, швидкий доступ до налаштувань шпалер.

- 2.3 · Перегляд пресетів клавішами ← → та вихід через Esc, пошук за назвою, перехід із Quick Panel. У тестових кадрах анімацію появи зупинено, щоб бачити готову розкладку.

## 2. Наступний крок

1. Перевірити інтеграцію Windows із реальним робочим столом, сон, зміну DPI, моніторів і відновлення драйвера. Пройти встановлення, оновлення з 2.1 та видалення у VM.
2. Перевірити зовнішні дії «Економії» під наглядом на ноутбуці з безпечною конфігурацією дисплеїв. Виміряти споживання енергії від батареї. Звичайний графічний тест не вимірює автономність.
3. Перевірити X11 і Wayland у Linux. Перед публікацією виконати [чекліст](RELEASE_CHECKLIST.md) для версії 2.2.0. Локальна гілка yamato-2.0, тег і реліз не публікувалися.

---

## 3. Дорожня карта далі (після 2.1)
- **Nullable:** далі невеликими файлами (`Files.cs`, `Data.cs`, `Config.cs`), кожен — окремим комітом з `Build.bat`.
- **Подальша декомпозиція:** `WinInput.cs` (35K), `WinTasks.cs` (42K), `PanelHome.cs` (32K) — лише перенесенням цілих розділів у `partial`-файли, як `Panel`/`Desk`.
- **Підпис коду** після рішення власника: крок підпису в `Build.bat` / CI до обчислення `SHA256SUMS.txt`.
