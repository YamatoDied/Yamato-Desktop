# Yamato Desktop 2.0 — Звіт із продуктивності (`PERFORMANCE_REPORT_2.0`)

**Дата вимірів:** 2026-12-09  
**Гілка:** `yamato-2.0` (`YamatoCore.exe` staging build, `.NET 10`, `OpenGL 3.3`)  
**Обладнання тестування (L2/L3 headless/offscreen):** Windows 11, GPU `Intel(R) Iris(R) Xe Graphics` (`3.3.0 - Build 32.0.101.6790`), 1920×1080 @ 60 Hz.  
**Примітка щодо порівняння:** у [TEST_BASELINE_2.0.md](TEST_BASELINE_2.0.md) попередні виміри `--shot` проводилися на дискретній `NVIDIA GeForce RTX 3050 Laptop GPU`; поточні результати Stage 7 зафіксовані на інтегрованій `Intel(R) Iris(R) Xe Graphics`, тому прямі порівняння швидкодії нижче наведені між режимами **Full Graphite** та **Lite Glass** на одному й тому ж GPU. Усі тести ізольовані від `%LOCALAPPDATA%\YamatoDesktop\core.log`.

---

## 1. Оптимізації ядра, виконані на Stage 7

1. **Повне усунення зайвого рендеру для `Panel.View` ([App.cs](../src/Core/App.cs)):**
   - Вікно налаштувань/онбордингу (`Panel.View`, 940×640 dp / 1410×960 px) переведено на event-driven перемальовку (`Dirty` / анімація) і перевикористання вже готової розмитої текстури з `Views[0]` (`Blur[1].Tex` / `Scene.Tex`) замість окремого HDR-шейдера, 5-прохідного Glow та 4-прохідного Blur щокадру.
   - За вимірами `--desk`, до оптимізації вікно `Panel` витрачало `~9.5 ms GPU/frame` (зі зниженням `panel quality 1.00 -> 0.85`); після оптимізації `panel quality` більше не знижується, а в 400-кадровому тесті вихідна приватна пам’ять знизилася з `374→426 MB` (до `GL.Finish()` і fast-path) до стабільного плато `348 -> 344 MB`.
2. **Обнулення системного тику при сні й блокуванні (`Paused`):**
   - [WinInput.cs](../src/Platform.Windows/WinInput.cs): підписка на `WM_POWERBROADCAST` (`PBT_APMSUSPEND` / `PBT_APMRESUMESUSPEND` / `PBT_APMRESUMEAUTOMATIC`) та `WM_WTSSESSION_CHANGE` (`WTS_SESSION_LOCK` / `WTS_SESSION_UNLOCK`), призупинення фонового `Scan()` іконок столу при `Paused` або `FullInFront()`.
   - [Data.cs](../src/System/Data.cs) і [App.cs](../src/Core/App.cs): `App.EffectiveFps(...)` повертає `0` при `P.Paused`, цикл `Run()` переходить на `P.Pump(400)`, а фоновий потік опитування датчиків і WASAPI loopback (`Data.SetPaused(true)`) повністю спить до розблокування/пробудження.
3. **Усунення періодичних алокацій пам’яті:**
   - [App.cs](../src/Core/App.cs): перевикористання буфера `lumScratch` у `ReadLum(...)` (раз на 2 с на монітор).
   - [WinSys.cs](../src/Platform.Windows/WinSys.cs): перевикористання буфера `pdhBuf` у `Read(...)` при опитуванні PDH-лічильників GPU/CPU-термодатчиків та явне закриття PDH query і COM SMTC менеджеру в `Dispose()`.

---

## 2. Зведені виміри `--bench` та `--bench --lite` (`Intel(R) Iris(R) Xe Graphics`)

Час виміряно як повний цикл малювання кадру разом із завершенням команд GPU (`Stopwatch` + `GL.Finish()` на кожен заміряний кадр). Усі сценарії: `glErr 0`, `layout problems 0`.

| Сценарій (§7.3 Blueprint) | Full Graphite avg / p95 | Lite Glass avg / p95 | Примітка / перевірена політика |
|---|---:|---:|---|
| 1. Clean desktop (1080p, 1 віджет `clock`) | **15.10 / 18.98 ms** | **14.32 / 17.27 ms** | Шейдер `glass` у HDR (~11.2 ms) |
| 2. Typical desktop (1080p, пресет `Баланс`, 5 віджетів) | **13.80 / 16.48 ms** | **4.94 / 5.58 ms** | У Lite Glass `-64%` часу кадру (~3× швидше завдяки пропуску Blur + динамічній якості `0.85`) |
| 3. Control Center (`QuickPanel` поверх 1080p столу) | **11.04 / 12.61 ms** | **5.43 / 6.12 ms** | Менше часу на Blur фону |
| 4. Dual monitor (1080p@60 + 1080p@144) | **17.47 / 18.89 ms** | **9.02 / 10.05 ms** | Два повні кадри за ітерацію; у Lite Glass комфортно вкладається у <10 ms |
| 5. 4K HiDPI (`3840×2160 @ 200% DPI`, 5 віджетів) | **18.68 / 19.92 ms** | **8.70 / 9.17 ms** | Layout і межі сітки: 0 виходів/перекриттів |
| 6. Covered desktop (стіл перекритий вікном) | `skip=True`, `fps=60` | `skip=True`, `fps=60` | Кадр пропускається коли `!Dirty && !anim` (фактичні витрати GPU = 0) |
| 7. Fullscreen game cap (інший монітор) | `effectiveFps=30` | `effectiveFps=30` | Обмеження 30 FPS (до `60` лише при анімації) |
| 8. Battery Eco (робота від батареї) | `effectiveFps=30` | `effectiveFps=30` | Обмеження 30 FPS + аудіо-спектр вимкнено |

### 2.1. Стійкість у прогоні на 400 кадрів (`Soak`, з переключенням сторінок `Panel` + періодичним `GL.Finish()`)
- **Full Graphite (2.7 с):**
  - Кадр 50: Private **348 MB**, Working Set **375 MB**, Managed Heap **0 MB**
  - Кадр 200: Private **347 MB**, Working Set **376 MB**, Managed Heap **0 MB**
  - Кадр 400: Private **344 MB**, Working Set **373 MB**, Managed Heap **0 MB**
  - Приріст steady-state (`f200 -> f400`): **`-3 / -3 MB` (Managed Heap `+0 MB`), `glErr 0`** — витоків пам’яті не виявлено.
- **Lite Glass (2.2 с):**
  - Кадр 50: Private **290 MB**, Working Set **318 MB**, Managed Heap **0 MB**
  - Кадр 200: Private **289 MB**, Working Set **319 MB**, Managed Heap **0 MB**
  - Кадр 400: Private **286 MB**, Working Set **315 MB**, Managed Heap **0 MB**
  - Приріст steady-state (`f200 -> f400`): **`-3 / -4 MB` (Managed Heap `+0 MB`), `glErr 0`** — стабільне плато.

### 2.2. Повні перевірки `--shot`, `--desk`, `--sys`
- `--shot`: 21 сцена @ 1920×1080 (`error 0`, `OK`), час шейдерів на Iris Xe від `2.26 ms` (`clouds`) до `14.56 ms` (`rain`).
- `--desk`: `gl error 0, layout problems 0`, Private/WS `desktop 329/358 MB`, `panel 267/298 MB`.
- `--desk --lite`: `gl error 0, layout problems 0`, Private/WS `desktop 352/382 MB`, `panel 252/283 MB`.
- `--sys`: `exit 0`, `OK` (CPU 4%, GPU 2%, RAM 8.0/16 GB, SMTC `29/0 ms`, батарея `15 ms`, Open-Meteo `1095 ms`, активне вікно `110 ms`).

---

## 3. Контрольні заміри після фінальної 2.0-оптимізації (`NVIDIA GeForce RTX 3050 Laptop GPU`)

**Дата:** 2026-12-09 (докладний `--bench` / `--desk` / `--sys` прогін на `YamatoCore.exe` = `12 294 099` Б; після реорганізації кореня й фіксу `EnsureWallpapersDir` фінальний корінь `YamatoCore.exe` = `12 293 479` Б, `YamatoDesktop-2.0-Setup.exe` = `7 763 740` Б пройшов `Build.bat` 90/90 L1 + 21/21 `--shot`, OpenGL `3.3.0 NVIDIA 621.40`, Windows 11 Build 26200).  
Метадані сцени після вилучення HTML/WebView2/`app/`/`linux/` та розширення `WinSys` Pro-телеметрії (`16 ядер`, `VRAM`, `Disk R/W`, `Net ↓/↑`, `Top-5 процесів`):

| Сценарій (`--bench` / `--bench --lite`) | Full Graphite avg / p95 | Lite Glass avg / p95 |
|---|---:|---:|
| 1. Clean desktop (1080p, 1 віджет `clock`) | **0,97 / 2,21 ms** | **0,77 / 1,21 ms** |
| 2. Typical desktop (1080p, пресет `Баланс`, 5 віджетів) | **1,06 / 2,13 ms** | **0,87 / 1,41 ms** |
| 3. Control Center (`QuickPanel` поверх 1080p столу) | **1,34 / 2,45 ms** | **1,34 / 2,40 ms** |
| 4. Dual monitor (1080p@60 + 1080p@144) | **1,53 / 2,54 ms** | **1,34 / 2,46 ms** |
| 5. 4K HiDPI (`3840×2160 @ 200% DPI`) | **1,48 / 2,50 ms** | **1,26 / 2,22 ms** |
| 9. 400-frame soak (`0,5 s`, steady `f200→f400`) | **188→179 MB (`-11/-1 MB`, h0, glErr 0)** | **190→178 MB (`-11/+3 MB`, h0, glErr 0)** |

- **`--shot` (21/21 GLSL сцена @ 1920×1080):** `Scenes.VerifyAll` = OK, `error 0`; від `0,27 ms` (`dots`) і `0,32 ms` (`eq`) до `3,15 ms` (`nebula`) та `3,55 ms` (`bokeh`).
- **`--desk` / `--desk --lite`:** `gl error 0, layout problems 0`, Private/WS `225/141 MB` (Full) і `215/132 MB` (Lite Glass).
- **`--sys` (жива Win32/PDH/DXGI/Open-Meteo телеметрія):** `exit 0`, `OK` (CPU 22%, GPU 94%, 16 ядер 2500 MHz, VRAM `2,1/3,9 GB`, 3 диски, мережа `5,5/0,0 MB/s`, `topCpu=5`, `topRam=5`, Open-Meteo `770 ms`, SMTC `66/7 ms`, батарея `6 ms`, активне вікно `30 ms`).
- **`--for 10` / `--safe --for 6` (живий запуск під Progman/WorkerW Build 26200):** `exit 0`, `303/143 MB` (`--for 10`) і `287/137 MB` (`--safe --for 6`), при перекритих моніторах GPU `0,00 ms`, помилок у `core.log` немає.

---

## 4. Що ще потребує окремої тривалої перевірки
- Тривалий живий інтерактивний прогін на інтегрованому GPU ноутбука з 4K `.mp4` відеошпалерами та живим перемиканням фізичних аудіопристроїв. Див. [TEST_PLAN_2.0.md](TEST_PLAN_2.0.md).
