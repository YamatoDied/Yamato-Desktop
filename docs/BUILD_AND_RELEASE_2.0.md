# Yamato Desktop 2.0 — Канонічна збірка, безпека Shell та релізна основа (`BUILD_AND_RELEASE_2.0`)

**Статус документа:** Етап 2 — технічна специфікація (код збірки та інсталятор ще не змінювалися).  
**Цілі:** єдиний шлях збірки для нативного `YamatoCore.exe`, staging без блокування активного процесу, інсталятор без браузерних залежностей, безпечне відновлення Windows Shell.

> **Важливе правило (Stage 1 Approval §6):** автоматичне оновлення (`Updater`) **НЕ реалізується** до того, як будуть завершені й перевірені надійний механізм відновлення (`--guard`, `--safe`) та перевірка цілісності пакета (SHA-256 / підпис).

---

## 1. Єдиний канонічний шлях збірки (Canonical Pipeline)

```
source (native/ + native/scenes/ + app/gl2.js)
  └─► dotnet publish native/YamatoCore.csproj -c Release -r win-x64 -p:PublishSingleFile=true
        └─► staging output: native/out/staging/win-x64/YamatoCore.exe
              └─► headless tests: --text, --test-config, --shot, --desk (ізольований лог)
                    └─► Inno Setup 6 (extras/Build-Installer.iss)
                          └─► YamatoDesktop-2.0-Setup.exe (staging artifact)
                                └─► L5 install / upgrade / uninstall verification
```

### 1.1. Усунення двозначності між Legacy та Native
| Файл | Стан зараз | План на Етап 2 |
|---|---|---|
| `native/YamatoCore.csproj` | `<Version>2.0.0</Version>`, `net10.0`, `PublishTrimmed=true` | Канонічний проєктний файл Yamato 2.0; додати `AssemblyVersion`/`FileVersion` `2.0.0.0` і усунути попередження `IL2026`/`CS0649`/`CS0414`. |
| `native/app.manifest` | `assemblyIdentity version="3.0.0.0"` (конфлікт!) | Вирівняти до `2.0.0.0`. |
| `native/build.bat` | Публікує в `native/out/win-x64` і запускає `--text` / `--shot` | Додати підтримку staging-виходу (`out\staging\win-x64`), щоб не блокувати запущений процес, а також параметри `--skip-tests` / `setup`. |
| Кореневий `Build.bat` і `Build-Installer.bat` | Збирають застарілий `YamatoDesktop.exe` через `.NET Framework csc.exe` і роблять `taskkill` | Вивести з канонічного шляху (перейменувати або перемістити в `extras/legacy/` із попередженням; у корені лишити чітку точку входу нативної збірки або явний скрипт `build-native.bat` → `native\build.bat`). |
| `YamatoDesktop.exe` у корені, `extras/YamatoDesktop-Release-1.4-Setup.exe` | Застарілі бінарники в робочому дереві | Не використовувати для релізу 2.0; прибрати з релізного пакета 2.0. |

### 1.2. Склад релізного staging-пакета Yamato 2.0 (Windows x64)
Усі шейдери (`native/scenes/*.glsl`, `app/gl2.js`) уже вшиті в `YamatoCore.exe` як `EmbeddedResource`. Для фінального пакета потрібні лише:
1. `YamatoCore.exe` (self-contained, без вимоги Edge/Chrome/WebView2 і без окремого .NET Runtime на ПК користувача);
2. `LICENSE` та `README.txt` (актуалізований під 2.0).

*(Папка `app/` і `YamatoHost.cs` **не входять** у релізний інсталятор 2.0, але зберігаються в репозиторії як архівна довідка до повного завершення міграції.)*

---

## 2. Безпечна поведінка Windows Shell, Safe Mode та виправлення ядра (Пріоритети 1–4)

### 2.1. Пріоритет 1: Безпека Windows Shell і клавіш
1. **Клавіша `Win`:** у `WinInput.Key()` (`native/src/WinInput.cs:112-121`) перехоплення `0x5B/0x5C` спрацьовує лише якщо `C.WinKeyOptIn == true` (за замовчуванням `false` → Windows завжди отримує стандартне натискання для Пуск).
2. **`Alt+Space` vs `Ctrl+Alt+Y`:**
   - Стандартна комбінація Command Palette: `Ctrl+Alt+Y`.
   - `Alt+Space` не перехоплюється за замовчуванням (`C.AltSpaceOptIn == false`).
   - Перед активацією будь-якої глобальної комбінації виконується перевірка конфліктів (`RegisterHotKey` або тестова реєстрація з чесним статусом у Settings, якщо комбінація вже зайнята іншою програмою).
3. **Повноекранний режим:** `FullInFront()` лишається жорстким бар’єром — у грі чи відео жодні кастомні хоткеї Yamato не перехоплюються.
4. **Стандартна Windows Taskbar:** видима за замовчуванням; приховування дозволене лише при opt-in увімкненні Dock із попередженням.

### 2.2. Пріоритет 2–3: Надійний `--guard` та `--safe` (Safe Mode)
1. **Посилення `--guard <pid>` (`WinTasks.cs:570-575`):**
   - Крім відновлення `IconList()` та `BarState()`/`Tray(false)`, необхідно перевіряти й знімати завислі `SHAppBarMessage(ABM_REMOVE)` (або повідомляти Shell про оновлення робочої області, якщо оверлейне вікно зникло аварійно).
   - `--guard` запускається при будь-якому приховуванні `HideBar`, `HideIcons` або реєстрації `AppBar` (якщо `DockOn` і не `DockAuto`).
   - Захист від зациклення або хибного невідновлення, якщо інший екземпляр `YamatoCore` не стартував протягом 4 с.
2. **Safe Mode (`--safe` та автодетекція аварійних запусків):**
   - Параметр CLI `--safe` запускає `YamatoCore.exe` із примусово вимкненими:
     - глобальними хуками клавіатури/миші (залишається взаємодія через звичайне вікно налаштувань/трей);
     - `Dock` і `Top Bar`;
     - `Post.Blur` та `Bloom` (`Lite` режим, `30 FPS`, статичний або базовий фон `glass`).
   - Лічильник швидких аварійних падінь (crash-marker у `%LOCALAPPDATA%\YamatoDesktop\boot.lock`, що знімається через 60 с стабільної роботи): при ≥ 2 підряд падіннях при старті пропонує/вмикає Safe Mode автоматично, щоб не зациклитись.

### 2.3. Пріоритет 4: Усунення `IL2026` та системних дефектів з аудиту
1. **`IL2026` у `Config.cs`:** повне усунення триммінг-попереджень у `DirsJson()` і `Save()`.
2. **`WinSys.Front()` (`native/src/WinSys.cs:45-64`):** усунути збій `YamatoCore.exe --sys` (`exit 1`, `FAIL: no program in front`), коли `GetForegroundWindow()` повертає `0` (порожній фокус / перехід вікна) або системний екран блокування — чітко розрізняти «немає активного вікна / робочий стіл» та реальну помилку API.
3. **Ізоляція логів тестів (`Program.cs`, `Test.cs`):** режими `--text`, `--shot`, `--desk`, `--sys`, `--test-config` не повинні дописувати у робочий `%LOCALAPPDATA%\YamatoDesktop\core.log` користувача (використовувати окремий шлях у папці тесту або `Console.Out` у UTF-8).
4. **Очищення попереджень компіляції (`CS0649`, `CS0414`):** `Tune.Tint`, `Panel.fx`/`fw`, `Wayland.outsChanged`.

---

## 3. Специфікація інсталятора Native-версії (`extras/Build-Installer.iss`)

Поточний `extras/Build-Installer.iss` орієнтований на Release 1.5 (Edge/Chrome, `YamatoDesktop.exe`, `YamatoHost.cs`, `Build.bat`, `app\*`). На Етапі 2 він оновлюється до нової схеми:

| Параметр інсталятора | Вимога Yamato 2.0 |
|---|---|
| **AppVersion / Output** | `2.0.0`, файл `YamatoDesktop-2.0-Setup.exe` у staging-папку `native/out/staging/` |
| **AppExe & Джерела** | Встановлює **тільки** `YamatoCore.exe` (+ `README.txt`, `LICENSE`). Ніяких `YamatoHost.cs`, `Build.bat` або `app\*`. |
| **Перевірка браузера (`BrowserFound`)** | **Повністю видалити** — нативне ядро працює без Edge/Chrome. |
| **Права та шлях** | `PrivilegesRequired=lowest`, каталог `{autopf}\Yamato Desktop` (без прав адміністратора). |
| **Мови** | Українська та англійська (автовизначення `uilanguage`). |
| **Автозапуск (`[Registry]`)** | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\YamatoCore` (опційна галочка `autostart`, за бажанням користувача). |
| **Upgrade поверх 1.4 / 1.5 (`YamatoDesktop.exe`)** | Коректно завершує як `YamatoCore.exe`, так і старий `YamatoDesktop.exe`; прибирає старий запис автозапуску `YamatoDesktop`, **зберігає** `%LOCALAPPDATA%\YamatoDesktop\state.json`, `media\`, `core.json` і дає нативному ядру виконати безпечну міграцію. |
| **Безпечне видалення (`Uninstall`)** | Перед видаленням відновлює стандартний стан Windows Taskbar / іконок столу (очищає прапорці `HideTaskbar`/`HideIcons`/`IconsWere`/`TaskbarWas`), завершує `YamatoCore.exe`, і лише за явним підтвердженням (`MB_DEFBUTTON2`) видаляє `%LOCALAPPDATA%\YamatoDesktop`. |

---

## 4. Критерії приймання Етапу 2 (перед переходом до Етапу 3)

1. З чистого checkout виконується одна документована команда staging-збірки без блокування активного `YamatoCore.exe` та з **0 помилок / 0 `IL2026`**.
2. Усі headless-перевірки (`--text`, `--test-config`, `--shot`, `--desk`, `--sys`) завершуються з `exit 0` і не смітять у `%LOCALAPPDATA%\YamatoDesktop\core.log`.
3. Збирається staging-інсталятор `YamatoDesktop-2.0-Setup.exe` без браузерних залежностей.
4. Перевірено на тестовому профілі / віртуальній або контрольній сесії (L4/L5):
   - чиста установка, upgrade поверх 1.4/1.5 зі збереженням налаштувань, uninstall;
   - збереження стандартної Windows Taskbar і клавіші `Win`;
   - запуск `--safe` та відновлення після примусового завершення процесу (`--guard`).
5. Механізм автооновлення проєктується й впроваджується лише **після** підтвердження всіх пунктів 1–4.
