# Yamato Desktop — інструкція для Claude Code

Повні правила проєкту (структура, «Робимо далі», безпека та якість) — у [GEMINI.md](GEMINI.md). Дотримуйся їх так само.

Коротко:
- Відповідай українською, коротко й по суті.
- Перед роботою читай [docs/CURRENT_STATUS_2.0.md](docs/CURRENT_STATUS_2.0.md) і `git status -sb`; після кроку онови цей файл.
- Не роби `git push`, не публікуй релізи й не змінюй теги без прямого дозволу власника.
- Не завершуй і не перезапускай активний процес `YamatoCore` без дозволу; тести — через `%TEMP%` або `out\`.
- Чесні рівні L0–L5: `--desk` / `--shot` / `FakeTasks` — лише L1/L2. Ніколи не вигадуй результати тестів.
- Версія — лише `<Version>` у `YamatoCore.csproj` (+ `assemblyIdentity` в `app.manifest`); у коді використовуй `AppInfo.Full` / `AppInfo.Short`.
- `Build.bat` має переноси `CRLF`, `installer/*.sh` — лише `LF`.
- Після змін: `Build.bat` (збірка + тестова збірка з 6 L1-наборами + `--shot` + інсталятор). Самотести й `--desk` — лише в тестовій збірці (`%TEMP%\YamatoDesktop\publish-tests`).
