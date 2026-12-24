YAMATO DESKTOP 2.4 — ШВИДКИЙ ДОВІДНИК / QUICK GUIDE
===================================================

ЯК ЗАПУСТИТИ / HOW TO RUN
-------------------------
YamatoCore.exe — повністю автономна нативна програма (Windows 10/11 x64, OpenGL 3.3 + DXGI).
Браузер та окремий .NET Runtime НЕ потрібні (WebView2 з Windows потрібен лише для шпалер із YouTube).

1. Запустіть YamatoCore.exe (або ярлик Yamato Desktop у меню «Пуск»).
2. Під час першого старту відкриється швидкий 2-кроковий Onboarding (за 1 хвилину):
   - Крок 1: миттєвий вибір мови (UA / EN) та 1 із 4 пресетів робочого столу.
   - Крок 2: 4 живі шпалери або власне фото/відео, папка шпалер, вибір міста погоди, автозапуск і Lite Glass.
     (IP-геолокація вимкнена за замовчуванням; стандартні Windows Taskbar і клавіша Win не змінюються.)

ПРЕСЕТИ / PRESETS
-----------------
«Пресети» — другий пункт у налаштуваннях. Відкрийте картку, гортайте стрілками ← →,
натисніть «Застосувати». Esc поверне до списку. Персональні версії є в «Моїх столах».
«Годинник» — 18 циферблатів, 4 розміри й 9 позицій. «Шпалери» — 50 живих сцен.

In Settings, open Presets, preview a card, then choose Apply preset.
Use the arrow keys to browse and Esc to go back. My desktops keeps your own versions.
Clock offers 18 faces, 4 sizes and 9 positions. Wallpapers includes 50 live scenes.

ВІДЕО З YOUTUBE ШПАЛЕРАМИ / YOUTUBE WALLPAPER
--------------------------------------------
Налаштування -> Шпалери -> «Знайти відео» або «Вставити посилання». Також у пошуку: youtube дощ.
Без звуку, по колу. Потрібен інтернет, інколи може з’явитися реклама.
Settings -> Wallpapers -> Find a video, or Paste a link. No sound, plays over and over, needs the internet.

ВІДЖЕТИ НА ДВОХ ЕКРАНАХ / WIDGETS ON TWO SCREENS
------------------------------------------------
Наведіть мишку на віджет і натисніть значок екрана: він перейде на інший екран.
Правий клік -> «На обох екранах» ставить копію. Для всіх одразу: Налаштування -> Віджети.
Point at a widget and click the screen icon to move it to the other screen.
Right click -> On both screens. For all of them: Settings -> Widgets.

ЕКОНОМІЯ ОДНИМ НАТИСКАННЯМ / POWER SAVER
-----------------------------------------
Відкрийте «Економія» → «Перевірити сумісність». Виберіть дії для кнопки на сторінці «Огляд» та у швидкій панелі.
На сумісному ноутбуці вибрано «Вбудований екран · 60 Гц». Натисніть «Увімкнути», щоб знизити частоту.
«Відновити» поверне попередню частоту, якщо ви не змінили її вручну. Зовнішні екрани не перемикаються.
Окремо можна обмежити фон Yamato до 30, 45 або 60 FPS і спростити ефекти.
За бажанням додайте енергоефективність Windows 11, ASUS Silent і GPU Eco через G-Helper та загальний ліміт RTSS.
Для GPU Eco закрийте ігри, від’єднайте зовнішній екран, призначте Yamato вбудовану графіку й виберіть Standard у G-Helper.
Зовнішні налаштування можуть діяти й після закриття Yamato. Натисніть «Відновити», щоб повернути їх.
Power saver → Check compatibility lists available actions. On supported laptops, Enable switches the built-in
display to 60 Hz. Restore returns to the previous rate unless you changed it manually. Wallpaper FPS is separate.
Optional system changes persist until you press Restore. Close games and disconnect external displays before GPU Eco.

ОСНОВНІ КЛАВІШІ ТА КЕРУВАННЯ / CONTROLS
---------------------------------------
- Лівий клік по значку в системному треї  -> Quick Panel (профілі, гучність, вибір аудіовиходу, плеєр).
- Правий клік по значку в треї            -> меню керування, Налаштування, Пауза, Вихід.
- Ctrl + Alt + Y                          -> Command Palette (пошук програм, файлів, налаштувань; "=" калькулятор,
                                             "+" швидка задача; звідси ж відкриваються задачі, нагадування й нотатка).
- Перетягуйте віджет прямо на столі. Клік по «Розмір» перемикає розміри. Також можна тягнути нижній правий кут.
- «Скасувати» повертає останню зміну, «Зберегти» закриває плашку. Автозбереження залишається ввімкненим.
- F2 або Ctrl + Alt + E                   -> Сітка й куточки для зміни розміру віджетів.
- Drag widgets directly. Click Resize or drag the bottom-right corner. Undo reverts the last change.
  Save keeps it and closes the bar. Automatic saving remains enabled.
- Папка власних шпалер (.png/.mp4/.glsl)  -> %LOCALAPPDATA%\YamatoDesktop\wallpapers\

БЕЗПЕЧНИЙ РЕЖИМ І ВІДНОВЛЕННЯ / SAFE MODE & RECOVERY
----------------------------------------------------
Якщо після збою відеодрайвера або налаштувань потрібно безпечно запуститися без ефектів розмиття і хуків:
  YamatoCore.exe --safe
(Після 2 аварійних запусків поспіль Safe Mode вмикається автоматично.)

НАЛАШТУВАННЯ І ДІАГНОСТИКА / SETTINGS & DIAGNOSTICS
---------------------------------------------------
- Конфігурація та резервні копії: %LOCALAPPDATA%\YamatoDesktop\core.json (та core.json.bak)
- Автоматична міграція зі старої 1.x версії: %LOCALAPPDATA%\YamatoDesktop\state.json імпортується автоматично.
- Звіт без приватних даних: Налаштування -> Система -> «Зберегти діагностику»
  (зберігає лише технічні прапори й інформацію про GPU/монітори без нотаток, задач, міста й шляхів).

ВИДАЛЕННЯ / UNINSTALL
---------------------
Видаліть через «Параметри Windows -> Програми» або unins000.exe у папці встановлення.
Під час видалення стандартна панель завдань Windows і значки гарантовано відновлюються, а збережені
налаштування в %LOCALAPPDATA%\YamatoDesktop видаляються лише за вашим явним підтвердженням.

ЛІЦЕНЗІЯ / LICENSE
------------------
GNU General Public License v3.0 (див. LICENSE).
https://github.com/YamatoDied/Yamato-Desktop
