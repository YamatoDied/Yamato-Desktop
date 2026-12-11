# Yamato Desktop 2.0 — Папка шпалер (`wallpapers/`)

Ця коренева папка містить **всі 21 вбудовану OpenGL 3.3 GPU-сцену** (`*.glsl` вшиваються у `YamatoCore.exe` під час збірки) і є стандартом структури для користувацьких шпалер.

## Вміст папки
- **`_header.glsl`** — спільні OpenGL 3.3 uniform-змінні (`R`, `T`, `M`, `D`, `A`, `S`, `N`, `G1`, `G2`, `GQ`) та швидкі функції шуму й аудіо (`vn`, `fbm`, `fbm3`, `spec`, `sunH`).
- **`common.glsl`** — HDR-утиліти (`starField`, `fbmN`, `ridgedN`, `grain`, `ggx`, `schlick`, `rot`, `cover`).
- **`_grade.glsl`** — загальний `main()`, що масштабує щільність, тонує, регулює насиченість і яскравість зі збереженням HDR-діапазону.
- **`<scene>.glsl`** — 21 жива GPU-шпалера (`aurora`, `blackhole`, `glass`, `rain`, `ocean` тощо). Файли з `#base <name>` повторно використовують базовий шейдер.

## Куди класти свої шпалери (без перезбірки)
Просто покладіть фото, відео чи свій `.glsl`-шейдер у папку користувача:
- **Windows:** `%LOCALAPPDATA%\YamatoDesktop\wallpapers\`
- **Linux:** `~/.local/share/YamatoDesktop/wallpapers/`
- **Portable-режим:** у підпапку `wallpapers\` поруч із `YamatoCore.exe`

Підтримувані формати:
- **Фото:** `.jpg`, `.jpeg`, `.png`, `.bmp`, `.webp`
- **Відео:** `.mp4`, `.webm`, `.mkv`, `.mov`
- **Власні шейдери:** `.glsl` (той самий простий формат `void main(){ ... }`, що й у файлах цієї папки)

Відкрити папку в один клік можна у **Налаштування → Шпалери → Відкрити**.
