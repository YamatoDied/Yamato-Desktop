# Yamato Desktop — чекліст релізу (2.1 і далі)

> Кожен крок, що виходить за межі цього комп'ютера (`git push`, PR, тег, GitHub Release, підпис), — **лише з прямого дозволу власника** (див. [GEMINI.md](../GEMINI.md)).
> Стан 2.1 на 2026-12-12: усе до кроку 2 підготовлено локально, гілка `yamato-2.0` не запушена.

---

## 1. Локально (без мережі)
- [ ] `git status -sb` чистий, версія — лише в `<Version>` у [YamatoCore.csproj](../YamatoCore.csproj) і в `assemblyIdentity` [app.manifest](../app.manifest).
- [ ] `Build.bat` → `exit 0`: тестова збірка + 6 L1-наборів, `--shot` на exe для користувачів, інсталятор, [SHA256SUMS.txt](SHA256SUMS.txt).
- [ ] Звірити суми: `Get-FileHash YamatoCore.exe, YamatoDesktop-<X.Y>-Setup.exe` — збігаються з `docs\SHA256SUMS.txt`.
- [ ] `YamatoCore.exe --bench` і `--bench --lite` → `OK`, цифри внести в [RELEASE-<X.Y>.md](RELEASE-2.1.md).
- [ ] Живі перевірки з [TEST_PLAN_2.0.md](TEST_PLAN_2.0.md) (L4/L5): що не пройдено — чесно в розділ «Ще не перевірено» нотаток релізу.

## 2. GitHub (лише з дозволу)
- [ ] `git push -u origin yamato-2.0`.
- [ ] Дочекатися зеленого CI ([.github/workflows/ci.yml](../.github/workflows/ci.yml)): Windows (`Build.bat --no-shot`) і Linux (тести, `--shot` / `--desk` / `--sys` під Xvfb).
  Перший прогін Linux-частини — це перша перевірка на чистій Ubuntu: якщо впаде, це знахідка, а не привід вимикати крок.
- [ ] PR `yamato-2.0` → `main` (чернетка тексту нижче), рев'ю, merge.
- [ ] Тег `v<X.Y.Z>` на merge-коміті `main` (саме з `v`: перевірка оновлень розбирає `v2.1.0`).
- [ ] GitHub Release з тегу. Файли **саме з такими назвами** — інакше вбудована перевірка оновлень їх не знайде:
  - `YamatoDesktop-<X.Y>-Setup.exe`
  - `SHA256SUMS.txt` (з `docs\`; у ньому має бути рядок для Setup.exe)
  - `YamatoCore.exe` (за бажанням, портативний)
  Реліз не позначати як *pre-release*, якщо його мають отримати користувачі: перевірка бере лише `releases/latest`.
- [ ] Після публікації: `YamatoCore.exe --update-check` на старшій версії бачить новий тег; на новій — `up to date`.

## 3. Підпис коду (рішення власника)
Без підпису Windows SmartScreen показує «Невідомий видавець» при першому запуску інсталятора. SHA-256 у вбудованому оновленні захищає від пошкодженого чи підміненого завантаження, але **не** від скомпрометованого релізу — це робота підпису.
Варіанти (умови й ціни перевірити на сайтах на момент рішення):
- **SignPath Foundation** — безкоштовний підпис для open-source проєктів (GPL-3.0 підходить); потрібна заявка й збірка в CI з публічного репозиторію — CI вже є.
- **Azure Trusted Signing** (Microsoft) — платна підписка; перевірити, чи доступна для вашої країни та типу акаунта (фізична особа / організація).
- Класичний OV/EV-сертифікат від центру сертифікації — найдорожче.
Після вибору: додати крок підпису `YamatoCore.exe` і `Setup.exe` у `Build.bat`/CI **до** обчислення `SHA256SUMS.txt`.

---

## Чернетка опису PR `yamato-2.0` → `main`

**Yamato Desktop 2.1: native core, Horizon, Command Center, CI**

- Нативне ядро 2.0 (OpenGL 3.3 + DXGI/DirectComposition, X11/GLX, Wayland/EGL) і стабілізація (етапи 0–9).
- 2.1: композиція Yamato Horizon, Command Center (Quick Panel, Command Palette з `=` і `+`), реальні мініатюри шпалер, конфіг v6.
- Гігієна релізу: одне джерело версії, `SHA256SUMS.txt` у форматі `sha256sum -c`, `--sys` без IP-геолокації.
- Якість: CI (Windows + Linux під Xvfb), 0 попереджень (`TreatWarningsAsErrors`), `Log.Once` замість порожніх `catch`, L1-тести лише в тестовій збірці, Nullable у перших файлах, `Panel`/`Desk` розбито на частини.
- Перевірка оновлень вручну (GitHub Releases + SHA-256), без фонових запитів.

Перевірено: `Build.bat` (L1 + `--shot`), `--desk`, `--bench`, `--sys` на Windows 11 / RTX 3050. Не перевірено: живі L4/L5 сценарії, Linux на реальній машині (див. `docs/RELEASE-2.1.md`, розділ 4).
