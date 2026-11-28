# Установщик Yamato Desktop Release 1.4

1. Запусти **Build.bat setup** у корені папки (або Build-Installer.bat) (двічі клік). Він сам:
   - збирає свіжий `YamatoDesktop.exe` з `YamatoHost.cs`;
   - знаходить Inno Setup 6 (якщо його немає - ставить через winget або відкриває сторінку завантаження);
   - збирає `extras\YamatoDesktop-Release-1.4-Setup.exe` (номер береться з `AppVersionNum` у `extras\Build-Installer.iss`).
2. Готовий один exe можна давати кому завгодно. Ставиться **без прав адміна** у `%LocalAppData%\Programs\Yamato Desktop`.

Що вміє інсталятор: вибір мови (укр / англ), перевірка Edge/Chrome, закриває запущену програму, оновлює поверх старої версії (налаштування зберігаються в `%LocalAppData%\YamatoDesktop`), ярлик у Пуску й (за бажанням) на столі, автозапуск (галочка), запуск після встановлення, видалення через Параметри -> Програми з питанням про налаштування.

Важливо: у пакет входять `YamatoHost.cs` і `Build.bat` - саме з них кнопка UPDATE (GitHub) перебудовує exe.
Тихе встановлення: `YamatoDesktop-Release-1.4-Setup.exe /VERYSILENT`. Іконка: `extras\icon.ico` (логотип YD) - Build.bat вшиває її в `YamatoDesktop.exe`, а інсталятор бере її для `Setup.exe` і кладе в папку програми, тому після оновлення кнопкою UPDATE exe теж лишається з логотипом. Не видаляй цей файл.
