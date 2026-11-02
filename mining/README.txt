YD Release 1.3 - ДОБРОВІЛЬНИЙ МАЙНІНГ XMR / VOLUNTARY XMR MINING
================================================================

UA
--
Майнінг вимкнений за замовчуванням. XMRig (офіційний майнер) у програму не входить:
він з'являється в цій папці лише якщо ти сам цього захотів.

Як отримати XMRig:
 - Інсталятор: познач галочку «Опційний майнінг» (вона вимкнена за замовчуванням, є попередження).
   Інсталятор завантажить XMRig з github.com/xmrig/xmrig.
 - Збірка з вихідного коду (Build.bat) завантажує XMRig сама, щоб працювала вкладка МАЙНІНГ.
 - Вручну: завантаж xmrig-X.X.X-msvc-win64.zip зі сторінки Releases github.com/xmrig/xmrig
   і поклади xmrig.exe в цю папку (...\Yamato Desktop\mining\xmrig.exe).

Як увімкнути:
 1. Відкрий Yamato Desktop -> Edit -> вкладка МАЙНІНГ.
 2. Введи СВІЙ гаманець Monero (XMR), обери пул і потужність (0.1% / 1% / 5% / свій відсоток).
 3. Натисни «Застосувати». Без твоєї адреси майнінг не стартує.

DEV FEE: 1% часу (1 хвилина зі 100 хвилин активного майнінгу) майнер працює на гаманець розробника.
Адреса видна у вкладці МАЙНІНГ (кнопка «Показати гаманець розробника»). У цей час статус показує
«Dev fee (1%)». Крім того, XMRig має власну вбудовану комісію 1%.
Вимкнути майнінг можна будь-коли однією кнопкою на тій самій вкладці; він також зупиняється при виході з програми.
Антивіруси часто позначають будь-який майнер як загрозу.

EN
--
Mining is off by default. XMRig (the official miner) is not bundled with the app:
it appears in this folder only if you ask for it.

How to get XMRig:
 - Installer: tick "Optional mining" (unticked by default, with a warning). Setup downloads XMRig from github.com/xmrig/xmrig.
 - Building from source (Build.bat) downloads XMRig by itself so the MINING tab works.
 - By hand: download xmrig-X.X.X-msvc-win64.zip from the Releases page of github.com/xmrig/xmrig
   and put xmrig.exe into this folder (...\Yamato Desktop\mining\xmrig.exe).

How to enable it:
 1. Open Yamato Desktop -> Edit -> MINING tab.
 2. Enter YOUR OWN Monero (XMR) wallet, pick a pool and CPU power (0.1% / 1% / 5% / custom).
 3. Press "Apply". Mining does not start without your address.

DEV FEE: 1% of the time (1 minute out of every 100 minutes of active mining) the miner works for the
developer's wallet. The address is shown on the MINING tab ("Show developer wallet"). The status reads
"Dev fee (1%)" during that minute. XMRig also has its own built-in 1% fee.
You can turn mining off at any time with one button on the same tab; it also stops when the app exits.
Antivirus software often flags any miner as a threat.
