# Yamato Desktop 2.0 — Звіт із продуктивності (`PERFORMANCE_REPORT_2.0`)

**Дата вимірів:** 2026-12-09  
**Гілка:** `yamato-2.0` (`YamatoCore.exe` staging build, `.NET 10`, `OpenGL 3.3`)  
**Обладнання тестування (L2/L3 headless/offscreen):** Windows 11, GPU `Intel(R) Iris(R) Xe Graphics` (`3.3.0 - Build 32.0.101.6790`), 1920×1080 @ 60 Hz.  
**Примітка щодо порівняння:** у [TEST_BASELINE_2.0.md](TEST_BASELINE_2.0.md) попередні виміри `--shot` проводилися на дискретній `NVIDIA GeForce RTX 3050 Laptop GPU`; поточні результати Stage 7 зафіксовані на інтегрованій `Intel(R) Iris(R) Xe Graphics`, тому прямі порівняння швидкодії нижче наведені між режимами **Full Graphite** та **Lite Glass** на одному й тому ж GPU. Усі тести ізольовані від `%LOCALAPPDATA%\YamatoDesktop\core.log`.

---

## 1. Оптимізації ядра, виконані на Stage 7

1. **Повне усунення зайвого рендеру для `Panel.View` ([native/src/App.cs](../native/src/App.cs)):**
   - Вікно налаштувань/онбордингу (`Panel.View`, 940×640 dp / 1410×960 px) переведено на event-driven перемальовку (`Dirty` / анімація) і перевикористання вже готової розмитої текстури з `Views[0]` (`Blur[1].Tex` / `Scene.Tex`) замість окремого HDR-шейдера, 5-прохідного Glow та 4-прохідного Blur щокадру.
   - За вимірами `--desk`, до оптимізації вікно `Panel` витрачало `~9.5 ms GPU/frame` (зі зниженням `panel quality 1.00 -> 0.85`); після оптимізації `panel quality` більше не знижується, а в 400-кадровому тесті вихідна приватна пам’ять знизилася з `374→426 MB` (до `GL.Finish()` і fast-path) до стабільного плато `348 -> 344 MB`.
2. **Обнулення системного тику при сні й блокуванні (`Paused`):**
   - [WinInput.cs](../native/src/WinInput.cs): підписка на `WM_POWERBROADCAST` (`PBT_APMSUSPEND` / `PBT_APMRESUMESUSPEND` / `PBT_APMRESUMEAUTOMATIC`) та `WM_WTSSESSION_CHANGE` (`WTS_SESSION_LOCK` / `WTS_SESSION_UNLOCK`), призупинення фонового `Scan()` іконок столу при `Paused` або `FullInFront()`.
   - [Data.cs](../native/src/Data.cs) і [App.cs](../native/src/App.cs): `App.EffectiveFps(...)` повертає `0` при `P.Paused`, цикл `Run()` переходить на `P.Pump(400)`, а фоновий потік опитування датчиків і WASAPI loopback (`Data.SetPaused(true)`) повністю спить до розблокування/пробудження.
3. **Усунення періодичних алокацій пам’яті:**
   - [App.cs](../native/src/App.cs): перевикористання буфера `lumScratch` у `ReadLum(...)` (раз на 2 с на монітор).
   - [WinSys.cs](../native/src/WinSys.cs): перевикористання буфера `pdhBuf` у `Read(...)` при опитуванні PDH-лічильників GPU/CPU-термодатчиків та явне закриття PDH query і COM SMTC менеджеру в `Dispose()`.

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

## 3. Що ще не виміряно (потребує L4 живої сесії)
- Реальні витрати в мульти-моніторному контурі з живим DXGI + DirectComposition swapchain (`--for`), включно з гарячим підключенням монітора, відеошпалерами (`.mp4`/`.webm`), живим переглядом поверх повноекранної 3D-гри та тривалим циклом `sleep/wake` OS. Див. [TEST_PLAN_2.0.md](TEST_PLAN_2.0.md).
