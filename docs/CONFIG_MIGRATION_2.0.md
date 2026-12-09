# Yamato Desktop 2.0 — Схема конфігурації та міграції (`CONFIG_MIGRATION_2.0`)

**Статус документа:** Етап 2 — технічна специфікація (до реалізації коду).  
**Цільовий модуль:** `native/src/Config.cs` (+ інтеграція з `Program.cs`, `WinInput.cs`, `Weather.cs`, `Panel.cs`).

---

## 1. Цілі Етапу 2 для конфігурації

1. Перевести `core.json` на явну версію схеми **`v = 5`** із повною зворотною сумісністю (`v = 1..4` та legacy `state.json` / `dock.json`).
2. Гарантувати **відсутність втрати даних** при частковому пошкодженні JSON або невдалій міграції.
3. Повністю прибрати триммінг-попередження **`IL2026`** у `Config.cs` (`PublishTrimmed=true`, `TrimMode=full`).
4. Виправити виявлену в аудиті невідповідність меж `VizCount`, `VizGain`, `VizAlpha` між `Config.Load()` і `Panel.VizPage()`.
5. Зафіксувати безпечні дефолти Yamato 2.0 (Windows Shell, `Win` key, `Ctrl+Alt+Y`, приватність геолокації, експериментальні Dock/Top Bar).

---

## 2. Поточний стан (`v = 4`) та виявлені дефекти

| Проблема в поточному `native/src/Config.cs` | Рядок / метод | Наслідок | Рішення у `v = 5` |
|---|---|---|---|
| `JsonValue.Create<T>` у `JsonArray.Add` | `DirsJson()` (:110), `Save()` (:184, :189) | 3 попередження `IL2026` при `TrimMode=full`; ризик зламу при серіалізації нових полів | Замінити на типізовані методи (`JsonValue.Create((string)...)` або пряме створення `JsonNode` через `Utf8JsonWriter` / source-generated `JsonSerializerContext`). |
| Жорсткіші межі в `Load()` ніж у `Panel` | `Load()` (:63) vs `Panel.VizPage()` (:370–372) | Крайні значення `VizCount` (16–23, 121–160), `VizGain` (30–49, 201–250), `VizAlpha` (20–29) тихо обрізаються після перезапуску | Узгодити межі в `Load()`: `VizCount` `16..160`, `VizGain` `30..250`, `VizAlpha` `20..100`. |
| Відсутність бекапу саме перед міграцією версії | `Load()` (:54–57), `Save()` (:192) | Якщо міграція змінила структуру, відкат до старого формату вручну неможливий | Перед першим записом після підвищення `ver < 5` зберігати `core.backup-v{old}.json`. |
| Неповний список сцен у `Import()` зі `state.json` | `Import()` (:142–143) | Перенесені лише перші 14 сцен (`FirstGl = 225..238`) | Додати мапінг до актуального списку `Scenes.All` / ключів без порушення порядку `FirstGl`. |
| Відсутність безпечних прапорців 2.0 | `Config` поля | Немає збереження згоди на IP-геолокацію, `LiteGlass`, `ReducedMotion`, `WinKeyOptIn`, `AltSpaceOptIn`, налаштовуваних хоткеїв | Додати поля схеми `v = 5` із безпечними значеннями за замовчуванням. |

---

## 3. Специфікація схеми `core.json` (`v = 5`)

Файл зберігається у `%LOCALAPPDATA%\YamatoDesktop\core.json` (Windows) або `$XDG_DATA_HOME/YamatoDesktop/core.json` (Linux).

### 3.1. Нові та уточнені поля `v = 5`
| Ключ JSON | Тип | За замовчуванням (`v = 5`) | Опис |
|---|---|---|---|
| `v` | `int` | `5` | Версія схеми конфігурації |
| `onboarded` | `bool` | `false` (для нових), `true` (після міграції з `v >= 2`) | Чи завершено 2-кроковий Onboarding |
| `simple` | `bool` | `true` | Режим налаштувань (`true` Простий, `false` Експерт) |
| `lite` | `bool` | `false` | Режим `Lite Glass` (без `Post.Blur` для економії GPU) |
| `rmotion` | `bool` | `false` | `Reduced Motion` (спрощені переходи) |
| `clean` | `bool` | `false` | Тимчасове приховування всіх віджетів (`Clean Desktop` без видалення `w`) |
| `style` | `int` (`0..3`) | `0` | `0` = `Yamato Graphite` (основний), `1..3` = другорядні пресети сумісності (`iOS`, `Pixel`, `Nothing`) |
| `ipgeo` | `bool` | `false` | **IP-геолокація вимкнена за замовчуванням** (`true` лише за згодою користувача) |
| `wx.city` / `wx.lat` / `wx.lon` | `string` / `double` | `""` / `NaN` | Ручний вибір міста — основне джерело координат погоди |
| `hk.pal` | `string` | `"Ctrl+Alt+Y"` | Хоткей Command Palette (перевірка конфліктів при реєстрації) |
| `hk.qp` | `string` | `""` (налаштовується) | Глобальний хоткей Quick Panel (основний доступ — трей) |
| `hk.win` | `bool` | `false` | **Opt-in** перехоплення клавіші `Win` (`false` = завжди Windows Start) |
| `hk.altsp` | `bool` | `false` | **Opt-in** перехоплення `Alt+Space` |
| `qp.corner` | `bool` | `false` | **Кутовий тригер Quick Panel вимкнений за замовчуванням** |
| `dock.on` / `dock.bar` | `bool` | `false` / `false` | Dock та експериментальний Top Bar вимкнені за замовчуванням |

> Усі наявні поля `v = 4` (`lang`, `scene`, `own`, `fit`, `fps`, `dim`, `eco`, `h12`, `sec`, `music`, `glow`, `sync`, `lock`, `pal`, `c1`, `c2`, `note`, `mon`, `tune`, `w`, `tasks`, `rem`, `wx`, `dock`, `clk`, `zoom`, `titles`, `viz*`, `wmusic`, `prof`, `pcur`, `pback`, `html`, `htmlAuto`) **зберігають свої імена та семантику** без руйнування.

---

## 4. Алгоритм міграції та резервного копіювання

### 4.1. Послідовність при `Config.Load(dir)`
1. **Читання з fallback:**
   - Спроба розпарсити `core.json`.
   - Якщо `core.json` існує, але пошкоджений (невалідний JSON або виняток парсера):
     - зафіксувати `ConfigRecoveredFromBackup = true` для показу попередження в `Settings → Головна`;
     - **не перезаписувати** пошкоджений файл одразу, скопіювати його в `core.corrupt-{timestamp}.json`;
     - завантажити `core.json.bak` (якщо валідний).
2. **Перший запуск / міграція з веб-версії (`ver < 2` або файл відсутній):**
   - Якщо існує `state.json` — виконати одноразовий `Import()` (тільки читання, `state.json` ніколи не змінюється!).
   - Міграція `style`: `ys == 4` (Yamato 2.0) або `0` → `Style = 0` (`Yamato Graphite`); `ys in 1..3` → зберігається у `Style = ys` як пресет сумісності.
   - Якщо `state.json` мав увімкнений віджет погоди з ручним містом — перенести `WCity`/`WLat`/`WLon`; `IpGeo = false` у будь-якому разі до підтвердження користувачем.
   - `DockOn = false`, `BarOn = false`, `WinKeyOptIn = false`, `AltSpaceOptIn = false`.
3. **Послідовна міграція версій `2 → 3 → 4 → 5`:**
   - Перед першим збереженням після апгрейду (`ver >= 2 && ver < 5`) створити разовий бекап: `core.backup-v{ver}.json`.
   - `ver < 3`: масштабувати `Place.X/Y` на `Desk.K` (`4`).
   - `ver < 4`: масштабувати `Place.X/Y` (включно з `Prof.Places`) на `Desk.K / 2` (`2`).
   - `ver < 5`: виставити `Onboarded = true` (щоб існуючих користувачів не змушувати проходити Onboarding повторно), `IpGeo = false` (якщо користувач не мав зафіксованих ручних координат, показати підказку обрати місто), `WinKeyOptIn = false`, `AltSpaceOptIn = false`, `CornerTrigger = false`, `PaletteHotkey = "Ctrl+Alt+Y"`.

### 4.2. Атомарне збереження (`Config.Save()`)
1. Якщо `ReadFailedWithoutBackup` (обидва файли `core.json` і `core.json.bak` пошкоджені, і користувач ще не підтвердив скидання) — не перезаписувати мовчки!
2. Запис у `core.json.tmp` з `Flush` на диск (`FileStream` + `Flush(true)`).
3. Копіювання валідного попереднього `core.json` → `core.json.bak`.
4. `File.Move("core.json.tmp", "core.json", overwrite: true)` (або `File.Replace`).

---

## 5. Критерії тестування конфігурації (L1)

При реалізації Етапу 2 обов’язкові автоматичні unit-перевірки (на кшталт `YamatoCore.exe --test-config`):
- міграція фікстур `v2`, `v3`, `v4` та `state.json` у `v5` зі збереженням позицій віджетів, профілів і задач;
- збереження крайніх значень `VizCount=16/160`, `VizGain=30/250`, `VizAlpha=20/100` після циклу `Save() → Load()`;
- відновлення з `core.json.bak` при битому `core.json` без втрати даних;
- 0 попереджень `IL2026` у `dotnet publish -c Release`.
