# Установщик Yamato Desktop Release 1.1

1. Запусти **Build-Installer.bat** у корені папки (двічі клік). Він сам:
   - збирає свіжий `YamatoDesktop.exe` з `YamatoHost.cs`;
   - знаходить Inno Setup 6 (якщо його немає - ставить через winget або відкриває сторінку завантаження);
   - збирає `extras\YamatoDesktop-Release-1.1-Setup.exe`.
2. Готовий один exe можна давати кому завгодно. Ставиться **без прав адміна** у `%LocalAppData%\Programs\Yamato Desktop`.

Що вміє інсталятор: вибір мови (укр / англ), перевірка Edge/Chrome, закриває запущену програму, оновлює поверх старої версії (налаштування зберігаються в `%LocalAppData%\YamatoDesktop`), ярлик у Пуску й (за бажанням) на столі, автозапуск (галочка), запуск після встановлення, видалення через Параметри -> Програми з питанням про налаштування.

Важливо: у пакет входять `YamatoHost.cs` і `Build.bat` - саме з них кнопка UPDATE (GitHub) перебудовує exe. Мобільні файли в інсталятор не входять (`extras\mobile`).
Тихе встановлення: `YamatoDesktop-Release-1.1-Setup.exe /VERYSILENT`. Іконка (необов'язково): `extras\icon.ico`.
