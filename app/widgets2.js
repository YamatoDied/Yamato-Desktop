'use strict';
/* YD Release - widgets2.js (loaded after music.js)
   1) "%" widget (day / week / month / year progress) and a MUSIC widget (spectrum + now playing), installed / removed in the WIDGETS tab
   2) WIDGETS tab: look of all widgets (corners, blur, background), clock and date settings (12/24 h, seconds, size, font, date format, analog dial)
   3) free dragging of widgets on the desktop WITHOUT the edit mode; hold Shift while dragging = grid (snap) */

Object.assign(i18n.EN, {tabSound: 'SOUND', tabEdges: 'SCREEN EDGES', edgesSub: 'Music glow along the edges of the screen: look (rings by default), height, colour and a live preview.', tabFx: 'EFFECTS', tabSystem: 'SYSTEM', soundSub: 'Music visualization: the spectrum at the bottom, colours and sensitivity. The glow of the screen edges has its own tab.', fxSub: 'Effects of the mouse cursor and clicks.', systemSub: 'System panel, updates and the program itself.', secMove: 'POSITION', secWidgets: 'WIDGETS', tabWidgets: 'WIDGETS', elPct: 'Laptop battery', elMusicW: 'Music widget', noteFontLabel: 'Note font size', noteFontHint: 'Tip: use **bold** or *italic* in the note text.'});
Object.assign(i18n.UA, {tabSound: 'ЗВУК', tabEdges: 'КРАЇ ЕКРАНА', edgesSub: 'Світіння музики по краях екрана: вигляд (за замовчуванням кільця), висота, колір і живий перегляд.', tabFx: 'ЕФЕКТИ', tabSystem: 'СИСТЕМА', soundSub: 'Візуалізація музики: спектр унизу, кольори й чутливість. Світіння країв екрана тепер у власній вкладці.', fxSub: 'Ефекти курсора миші та натискань.', systemSub: 'Панель системи, оновлення та сама програма.', secMove: 'ПОЛОЖЕННЯ', secWidgets: 'ВІДЖЕТИ', tabWidgets: 'ВІДЖЕТИ', elPct: 'Заряд ноутбука', elMusicW: 'Віджет музики', noteFontLabel: 'Розмір шрифту нотаток', noteFontHint: 'Підказка: **жирний** або *курсив* у тексті нотатки.'});
Object.assign(i18n.EN, {tabClock: 'CLOCK', clockSub: 'Everything about the clocks and the date: format, seconds, font, the dial and the size of both clocks.'});
Object.assign(i18n.UA, {tabClock: 'ГОДИННИК', clockSub: 'Усе про годинники й дату: формат, секунди, шрифт, циферблат і розмір обох годинників.'});
const W2L = {
  hdrSub: ['Увімкни потрібні віджети й відкрий плитку, щоб налаштувати її. Нижче: дизайн, розміри й вигляд усіх віджетів.', 'Switch on the widgets you need and open a tile to set it up. Below: design, sizes and look of all widgets.'],
  pctT: ['// ВІДЖЕТ ЗАРЯДУ', '// BATTERY WIDGET'], pctSub: ['Заряд батареї ноутбука окремим віджетом.', 'Laptop battery as a separate widget.'],
  artWeb: ['Шукати обкладинку в інтернеті', 'Find the cover online'], artWebS: ['Якщо плеєр не дає картинку, назва треку й виконавець надсилаються в публічний пошук Apple iTunes (без акаунта), щоб знайти обкладинку. Вимкни, якщо не хочеш.', 'If the player gives no picture, the track name and artist are sent to the public Apple iTunes search (no account) to find the cover. Turn off if you do not want that.'],
  mwT: ['// ПЛЕЄР РОБОЧОГО СТОЛУ', '// DESKTOP MEDIA PLAYER'], mwSub: ['Плеєр на робочому столі: кнопки плей/пауза, -10s / +10s, гучність, перемотка повзунком, спектр та обкладинка.', 'Desktop media player: play/pause, -10s / +10s buttons, volume, seekbar slider, spectrum and album cover.'],
  inst: ['ВСТАНОВИТИ', 'INSTALL'], uninst: ['ДЕІНСТАЛЮВАТИ', 'UNINSTALL'], isOn: ['ВСТАНОВЛЕНО', 'INSTALLED'], isOff: ['НЕ ВСТАНОВЛЕНО', 'NOT INSTALLED'],
  size: ['Розмір', 'Size'], dDay: ['День', 'Day'], dWeek: ['Тиждень', 'Week'], dMonth: ['Місяць', 'Month'], dYear: ['Рік', 'Year'],
  stl: ['Вигляд', 'Style'], stBars: ['СМУЖКИ', 'BARS'], stRing: ['КІЛЬЦЯ', 'RINGS'], stBig: ['ЦИФРИ', 'NUMBERS'], dec: ['Знаків після коми', 'Decimals'],
  eq: ['Спектр', 'Spectrum'], art: ['Обкладинка / іконка', 'Cover / icon'], lvl: ['Рівень гучності', 'Loudness level'], eqSt: ['Стиль спектра', 'Spectrum style'], eqBars: ['СМУЖКИ', 'BARS'], eqMir: ['ДЗЕРКАЛО', 'MIRROR'], eqDots: ['КРАПКИ', 'DOTS'],
  lookT: ['КУТИ, СКЛО Й ФОН', 'CORNERS, GLASS & BACKGROUND'], lookSub: ['Діє на панелі, таймер, щоденні задачі, калькулятор та нові віджети.', 'Applies to panels, timer, daily tasks, calculator and the new widgets.'],
  wsz: ['Розмір усіх віджетів (однаковий)', 'Size of all widgets (the same)'], rad: ['Заокруглення кутів', 'Corner radius'], blur: ['Розмиття фону (скло)', 'Background blur (glass)'], bg: ['Щільність фону (0 = як у теми)', 'Background strength (0 = theme default)'], bd: ['Рамка віджетів', 'Widget border'],
  cxT: ['ЕФЕКТИ КУРСОРА', 'CURSOR EFFECTS'], cxSub: ['Ефект за мишею й ефект при натисканні. Працює лише на головному екрані.', 'An effect that follows the mouse and an effect on click. Main screen only.'],
  cxCur: ['Ефект за курсором', 'Cursor effect'], cxCurs: ['ВИМК', 'OFF', 'СЛІД', 'TRAIL', 'ІСКРИ', 'SPARKLES', 'КОМЕТА', 'COMET', 'КІЛЬЦЕ', 'RING', 'БУЛЬБАШКИ', 'BUBBLES', 'АУРА', 'AURA'],
  cxClk: ['Ефект при натисканні', 'Click effect'], cxClks: ['ВИМК', 'OFF', 'ХВИЛЯ', 'RIPPLE', 'ВИБУХ', 'BURST', 'ЗІРКИ', 'STARS', 'УДАР', 'SHOCKWAVE', 'КОНФЕТІ', 'CONFETTI'],
  cxCol: ['Колір', 'Colour'], cxCols: ['ТЕМА', 'THEME', 'БІЛИЙ', 'LIGHT', 'ВЕСЕЛКА', 'RAINBOW', 'СВІЙ', 'CUSTOM'], cxHex: ['Свій колір', 'Custom colour'],
  cxSz: ['Розмір ефекту', 'Effect size'], cxAm: ['Тривалість і щільність', 'Duration and density'],
  wzT: ['РОЗМІР КОЖНОГО ВІДЖЕТА', 'SIZE OF EACH WIDGET'], wzSub: ['Наведи мишу на віджет і тягни його правий край, нижній край або кут. Ширина й висота ставляться окремо, розмір прилипає до опорних точок (ліній) і до розмірів інших віджетів. Alt = без прилипання, подвійний клік по ручці = розмір за замовчуванням, Esc = скасувати.', 'Hover a widget and drag its right edge, bottom edge or corner. Width and height are set separately and snap to guide lines and to the sizes of other widgets. Alt = no snapping, double-click a handle = default size, Esc = cancel.'],
  wzOn: ['Ручки зміни розміру на віджетах', 'Resize handles on widgets'], wzOnS: ['З’являються, коли наводиш мишу на віджет.', 'They appear when you hover a widget.'], wzReset: ['СКИНУТИ РОЗМІРИ ВСІХ ВІДЖЕТІВ', 'RESET ALL WIDGET SIZES'],
  fmT: ['ВІЛЬНЕ ПЕРЕСУВАННЯ', 'FREE MOVING'], fmSub: ['Тягни віджети мишею прямо на робочому столі, без режиму редагування. Шифт під час перетягування вмикає сітку.', 'Drag widgets with the mouse right on the desktop, no edit mode needed. Shift while dragging turns the grid on.'],
  fmOn: ['Вільне пересування віджетів', 'Free moving of widgets'], fmOnS: ['Тягни за порожнє місце віджета (кнопки працюють як і раніше).', 'Drag by an empty spot of the widget (buttons work as before).'],
  fmSh: ['Сітка по Shift', 'Grid on Shift'], fmShS: ['Тримай Shift під час перетягування: показується сітка й віджет прилипає до неї.', 'Hold Shift while dragging: the grid shows and the widget snaps to it.'], fmCell: ['Густота сітки', 'Grid density'], fmCells: ['ВЕЛИКА', 'COARSE', 'СЕРЕДНЯ', 'MEDIUM', 'ДРІБНА', 'FINE', 'ДУЖЕ ДРІБНА', 'VERY FINE'],
  clkT: ['ГОДИННИКИ Й ДАТА', 'CLOCKS AND DATE'], clkSub: ['Налаштування цифрового й стрілкового годинників, дати.', 'Settings of the digital and analog clocks and the date.'],
  h12: ['12-годинний формат (AM/PM)', '12-hour format (AM/PM)'], sec: ['Показувати секунди', 'Show seconds'], cs: ['Розмір цифрового годинника', 'Digital clock size'], font: ['Шрифт цифр', 'Digits font'],
  fonts: ['ЗА ТЕМОЮ', 'THEME', 'МОНО', 'MONO', 'ТОНКИЙ', 'LIGHT', 'З ЗАСІЧКАМИ', 'SERIF', 'ВУЗЬКИЙ', 'NARROW'],
  dfmt: ['Формат дати', 'Date format'], dfmts: ['ПОВНИЙ', 'LONG', 'КОРОТКИЙ', 'SHORT', 'ЦИФРАМИ', 'NUMERIC', 'СХОВАТИ', 'HIDE'],
  as: ['Розмір стрілкового годинника', 'Analog clock size'], hand: ['Секундна стрілка', 'Second hand'], smooth: ['Плавний хід секундної', 'Smooth second hand'], ticks: ['Поділки циферблата', 'Dial marks'], tickN: ['4 ЗА ЗВИЧАЄМ', '4 DEFAULT', '12 ПОДІЛОК', '12 MARKS', 'БЕЗ ПОДІЛОК', 'NONE'],
  reset: ['СКИНУТИ ЦІ НАЛАШТУВАННЯ', 'RESET THESE SETTINGS'], track: ['СИСТЕМНИЙ ЗВУК', 'SYSTEM AUDIO'], wait: ['Очікування звуку…', 'Waiting for sound…'], play: ['Звук грає', 'Sound is playing'], quiet: ['Тиша', 'Silence'], load: ['Гучність', 'Loudness'],
  bLap: ['Заряд ноутбука', 'Laptop battery'], bLapS: ['Показується, якщо в пристрої є батарея.', 'Shown when the device has a battery.'], bDev: ['Заряд миші, навушників…', 'Mouse, headphones… battery'], bDevS2: ['Миша, навушники, клавіатура, геймпад, телефон: усе, що повідомляє рівень заряду.', 'Mouse, headphones, keyboard, gamepad, phone: everything that reports a battery level.'], bDevHelp: ['Телефон по USB: увімкни «Налагодження USB» і підтверди запит на екрані телефона (adb програма завантажить сама). Навушники й миші з радіо-донглом (Logitech G435, Lenovo Legion) Windows не показує, їхній заряд бачить лише фірмова програма. Список оновлюється раз на хвилину.', 'Phone over USB: turn on USB debugging and confirm the prompt on the phone (the program fetches adb by itself). Headphones and mice with a radio dongle (Logitech G435, Lenovo Legion) are not shown by Windows, only the maker\'s own app sees their battery. The list refreshes once a minute.'], bDevS: ['Bluetooth-пристрої, які повідомляють рівень заряду (потрібен оновлений YamatoDesktop.exe: запусти Build.bat).', 'Bluetooth devices that report a battery level (needs the rebuilt YamatoDesktop.exe: run Build.bat).'], bLapN: ['Ноутбук', 'Laptop'],
  batCh: ['Заряджається', 'Charging'], batFull: ['Повністю заряджено', 'Fully charged'], batDis: ['Від батареї', 'On battery'], batLeft: ['залишилось', 'left'], hh: ['г', 'h'], mm: ['хв', 'min'],
  seek: ['Перемотування', 'Seek'], volT: ['Гучність', 'Volume'], mute: ['Без звуку', 'Mute'],
  oldT: ['ІНШІ ВІДЖЕТИ (СТАРІ ПАНЕЛІ)', 'OTHER WIDGETS (OLD PANELS)'], oldSub: ['Старі панелі внизу: встановлюй, прибирай і міняй розмір так само, як нові.', 'The old bottom panels: install, remove and resize them the same way as the new ones.'],
  oN: ['Нотатки й список справ.', 'Notes and to-do list.'], oA: ['ШІ-помічник (Ollama або хмара).', 'AI assistant (Ollama or cloud).'], oP: ['Прогрес дня, тижня й року та номер дня.', 'Day, week and year progress and the day number.'], oS: ['CPU, RAM, GPU, диск і мережа.', 'CPU, RAM, GPU, disk and network.'], oM: ['Плеєр Wallpaper Engine.', 'The Wallpaper Engine player.'],
  ctl: ['Кнопки й повзунки (плей/пауза, -10s/+10s, перемотка, гучність, сердечко)', 'Buttons and sliders (play/pause, -10s/+10s, seek, volume, heart)'],
  ctlS: ['Повний контроль медіа: Spotify, YouTube, браузер або живі шпалери.', 'Full media control: Spotify, YouTube, browser or live wallpapers.'],
  hNoHost: ['Заряд ноутбука й гаджетів показує окрема програма YamatoDesktop.exe (у Wallpaper Engine цього немає).', 'Laptop and gadget battery is shown by the standalone YamatoDesktop.exe (Wallpaper Engine cannot do it).'],
  hOld: ['Потрібен оновлений YamatoDesktop.exe: запусти Build.bat.', 'Needs the rebuilt YamatoDesktop.exe: run Build.bat.'],
  hNoLap: ['У цьому пристрої немає батареї (це стаціонарний ПК?).', 'This device has no battery (a desktop PC?).'], hScan: ['Шукаю гаджети й телефон…', 'Looking for gadgets and phones…'],
  bNoLvl: ['підключено, але заряд не віддає', 'connected, but gives no battery level'], bOffl: ['зараз не підключено', 'not connected now'], bRef: ['ОНОВИТИ СПИСОК', 'REFRESH LIST'], bRefing: ['Шукаю пристрої…', 'Searching devices…'],
  hNoDev: ['Гаджетів із рівнем заряду не знайдено. Підключи мишу, навушники або телефон (Bluetooth, USB чи Wi-Fi).', 'No gadget with a battery level found. Connect your mouse, headphones or phone (Bluetooth, USB or Wi-Fi).'],
  mOld: ['Потрібен оновлений YamatoDesktop.exe (Build.bat)', 'Needs the rebuilt YamatoDesktop.exe (Build.bat)'], mNone: ['Нічого не грає', 'Nothing is playing'], mPaused: ['ПАУЗА', 'PAUSED'], mPlaying: ['ГРАЄ', 'PLAYING'], mSrc: ['ДЖЕРЕЛО', 'SOURCE'],
  noHost: ['Спектр працює в окремій програмі (YamatoDesktop.exe) або в Wallpaper Engine.', 'The spectrum works in the standalone program (YamatoDesktop.exe) or in Wallpaper Engine.']
};
Object.assign(W2L, {
  wdT: ['// КОЛЬОРИ Й ОФОРМЛЕННЯ', '// COLOURS & FINISH'],
  wdSub: ['Обери вигляд для всіх віджетів і панелей. Нижче можна дати окремому віджету свій дизайн. Кути, розмиття й фон з блоку «КУТИ, СКЛО Й ФОН» діють поверх дизайну.', 'Pick a look for all widgets and panels. Below you can give a single widget its own design. Corners, blur and background from \u201cCORNERS, GLASS & BACKGROUND\u201d work on top of the design.'],
  wdPerT: ['ОКРЕМИЙ ВІДЖЕТ', 'ONE WIDGET ON ITS OWN'], wdSame: ['Як для всіх', 'Same as all'], wdReset: ['СКИНУТИ ДИЗАЙН (ВСІ ВІДЖЕТИ)', 'RESET DESIGN (ALL WIDGETS)'],
  wdNames: ['Стандарт', 'Default', 'Скло', 'Glass', 'Матове', 'Solid', 'Контур', 'Outline', 'Неон', 'Neon', 'Мінімал', 'Minimal', 'М\u2019яке', 'Soft', 'Градієнт', 'Gradient', 'Кути', 'Corners', 'Термінал', 'Terminal', 'Папір', 'Paper', 'Ретро', 'Retro', 'Сяйво', 'Aurora', 'Лінія', 'Line', 'Кіберпанк', 'Cyberpunk', 'Комікс', 'Comic', 'Класика 95', 'Classic 95', 'Блюпринт', 'Blueprint', 'Капсула', 'Pill', 'Дим', 'Smoke', 'Золото', 'Gold', 'Крига', 'Frost', 'Сканер', 'Scanner', 'Арт-деко', 'Deco', 'Квиток', 'Ticket', 'Магма', 'Magma', 'Океан', 'Ocean', 'Пікселі', 'Pixel', 'Матриця', 'Matrix', 'Цукерка', 'Candy', '\u0414\u0435\u0440\u0435\u0432\u043e \u00b7 \u0434\u0443\u0431', 'Wood \u00b7 oak', '\u0414\u0435\u0440\u0435\u0432\u043e \u00b7 \u0433\u043e\u0440\u0456\u0445', 'Wood \u00b7 walnut', '\u0414\u0435\u0440\u0435\u0432\u043e \u00b7 \u0441\u043e\u0441\u043d\u0430', 'Wood \u00b7 pine', '\u0414\u0435\u0440\u0435\u0432\u043e \u00b7 \u0447\u043e\u0440\u043d\u0435', 'Wood \u00b7 ebony'],
  wzSubW: ['Наведи мишу на віджет і тягни його правий край, нижній край або кут. Ширина й висота ставляться окремо, розмір прилипає до опорних точок і до розмірів інших віджетів. Alt = без прилипання, подвійний клік по ручці = розмір за замовчуванням, Esc = скасувати. Розміри годинників тепер у вкладці ГОДИННИК.', 'Hover a widget and drag its right edge, bottom edge or corner. Width and height are set separately and snap to guide lines and to the sizes of other widgets. Alt = no snapping, double-click a handle = default size, Esc = cancel. The clock sizes are now in the CLOCK tab.'],
  wzResetW: ['СКИНУТИ РОЗМІРИ ВІДЖЕТІВ', 'RESET WIDGET SIZES'],
  ckSizeT: ['РОЗМІР ГОДИННИКІВ', 'SIZE OF THE CLOCKS'], ckSizeSub: ['Тягни куточок годинника на шпалері: розмір сам прилипає до готових (Alt = вільно). Або тицьни готовий розмір чи впиши число. ↺ = авто.', 'Drag the corner of a clock on the wallpaper: the size snaps to ready values (Alt = free). Or tap a ready size or type a number. \u21ba = auto.'],
  ckReset: ['СКИНУТИ РОЗМІРИ ГОДИННИКІВ', 'RESET CLOCK SIZES'],
});
const w2 = k => { const a = W2L[k]; return state.uiLang === 'UA' ? a[0] : a[1]; };
const w2i = (k, i) => W2L[k][i * 2 + (state.uiLang === 'UA' ? 0 : 1)];
const w2El = (tag, cls, html) => { const e = document.createElement(tag); if (cls) e.className = cls; if (html != null) e.innerHTML = html; return e; };
const w2Ranges = {size: [.8, .9, 1, 1.1, 1.2]};

/* ---------- battery widget (laptop) ---------- */
let pctSig = '';
const PB = {lap: null, dev: [], scan: false, t: 0, got: false, hostOk: null};
function pbPoll(force) {
  if (state.hidden.pct && state.hidden.batr && !force) return;   // 2.0: the square battery rings (sq2.js) need the same data
  if (!force && PB.t && performance.now() - PB.t < 10000) return; PB.t = performance.now();
  const web = () => navigator.getBattery ? navigator.getBattery().then(b => { PB.lap = {p: Math.round(b.level * 100), c: !!b.charging, e: b.charging ? (isFinite(b.chargingTime) ? b.chargingTime : -1) : (isFinite(b.dischargingTime) ? b.dischargingTime : -1)}; }).catch(() => {}) : Promise.resolve();
  if (HOST) fetch('/__battery' + (force ? '?force=1' : ''), {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject(new Error('old exe'))).then(j => { PB.hostOk = true; PB.lap = j.lap || null; PB.dev = Array.isArray(j.dev) ? j.dev : []; PB.scan = !!j.scan; PB.busy = !!j.busy; PB.bt = j.bt !== false; if (PB.ui) PB.ui(); })
    .catch(() => { PB.hostOk = false; return web(); }).then(() => { PB.got = true; });
  else web().then(() => { PB.got = true; });
}
function pbSub() {
  const L = PB.lap; if (!L) return '';
  const f = s => { const m = Math.round(s / 60), h = Math.floor(m / 60); return (h ? h + ' ' + w2('hh') + ' ' : '') + (m % 60) + ' ' + w2('mm'); };
  if (L.c) return '⚡ ' + (L.p >= 100 ? w2('batFull') : w2('batCh') + (L.e > 0 ? ' · ' + f(L.e) : ''));
  return w2('batDis') + (L.e > 0 ? ' · ' + w2('batLeft') + ' ' + f(L.e) : '');
}
function pbIcon(n) {
  n = String(n).toLowerCase();
  if (/buds|airpods|earbud|enco|freebuds/.test(n)) return '\u{1F3A7}';   // Stage 1: "OPPO Enco Buds2" are headphones, not a phone (the phone test below matches "oppo")
  if (/iphone|ipad|phone|телефон|galaxy|pixel|redmi|xiaomi|poco|oneplus|honor|huawei|oppo|realme|nothing|moto|sm-[a-z0-9]/.test(n)) return '\u{1F4F1}';
  if (/buds|airpods|headphone|headset|навуш|wh-|wf-|jbl|sony|bose|beats|earbud|tws|freebuds|soundcore|anker/.test(n)) return '\u{1F3A7}';
  if (/mouse|миш|mx master|mx anywhere|g\d{3}|razer|logitech|pebble|trackpad|trackball/.test(n)) return '\u{1F5B1}\uFE0F';
  if (/keyboard|клав|k\d{3}|keychron|mx keys|craft/.test(n)) return '\u2328\uFE0F';
  if (/speaker|колонк|soundbar|charge|flip|boom|xtreme/.test(n)) return '\u{1F50A}';
  if (/watch|годинник|band|fit|mi band|garmin/.test(n)) return '\u231A';
  if (/gamepad|controller|dualsense|dualshock|xbox|joy-con|джойстик/.test(n)) return '\u{1F3AE}';
  return '\u{1F50B}';
}
function pbShown() { const P = state.pct, out = []; if (P.lap && PB.lap) out.push({k: 'l', n: '\u{1F4BB} ' + w2('bLapN'), p: PB.lap.p, c: PB.lap.c, lap: true}); if (P.dev) PB.dev.forEach((d, i) => { if (d.p >= 0 && !P.ex.includes(d.n)) out.push({k: 'd' + i, n: pbIcon(d.n) + ' ' + d.n, p: d.p, c: false}); }); return out; }
function pctHint() { return pbShown().length || !PB.got ? '' : !HOST ? w2('hNoHost') : PB.hostOk === false ? w2('hOld') : w2('hNoLap'); }
function pctBuild() {
  const el = $('pctWidget'), P = state.pct, items = pbShown(), has = items.length;
  let hint = pctHint(); if (!has && P.dev && !P.lap && HOST && PB.hostOk && PB.got) hint = PB.scan ? w2('hNoDev') : w2('hScan');
  const sig = [P.st, state.uiLang, hint, items.map(i => i.k + i.n).join('~')].join('|');
  if (sig === pctSig && el.firstChild) return; pctSig = sig;
  let h = `<div class="w2-inner" id="pwInner"><div class="pw-head panel-head"><span>${state.uiLang === 'UA' ? '// БАТАРЕЯ' : '// BATTERY'}</span><span class="panel-code">LIVE</span></div>`;
  if (has) {
    const one = i => P.st === 1 ? `<div class="pw-ring" data-k="${i.k}"><svg viewBox="0 0 64 64"><circle class="pw-bgc" cx="32" cy="32" r="27" pathLength="100"/><circle class="pw-fgc" cx="32" cy="32" r="27" pathLength="100" stroke-dasharray="0 100"/></svg><b>0%</b><span>${w2Esc(i.n)}</span></div>`
      : P.st === 2 ? `<div class="pw-big" data-k="${i.k}"><b>0%</b><span>${w2Esc(i.n)}</span></div>`
      : `<div class="pw-row" data-k="${i.k}"><div><span>${w2Esc(i.n)}</span><b>0%</b></div><div class="bar"><i></i></div></div>`;
    h += `<div class="pw-body pw-st${P.st}${P.st ? ' pw-grid' : ''}">${items.map(one).join('')}</div>`;
    if (items[0].lap) h += `<div class="pw-sub" id="pwSub"></div>`;
  }
  if (hint) h += `<div class="pw-hint">${hint}</div>`;
  el.innerHTML = h + '</div>';
  w2Zoom();
}
function w2Esc(s) { return String(s).replace(/[&<>"]/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;'}[c])); }
function pctTick() {
  if (state.hidden.pct) return; pbPoll(); pctBuild();
  const items = pbShown(); if (!items.length) return;
  const root = $('pctWidget');
  items.forEach(it => {
    const n = root.querySelector('[data-k="' + it.k + '"]'); if (!n) return;
    const v = Math.max(0, Math.min(100, it.p)), txt = Math.round(v) + '%', b = n.querySelector('b'); n.classList.toggle('pw-low', v <= 20 && !it.c);
    if (b._v !== txt) { b._v = txt; b.textContent = txt; }
    const bar = n.querySelector('.bar i'); if (bar) bar.style.width = v + '%';
    const fg = n.querySelector('.pw-fgc'); if (fg) fg.setAttribute('stroke-dasharray', v.toFixed(2) + ' 100');
  });
  const sb = $('pwSub'), tx = pbSub(); if (sb && sb._v !== tx) { sb._v = tx; sb.textContent = tx; }
}

/* ---------- music widget ---------- */
const W2A = {b: new Array(16).fill(0), lv: 0, we: false, weOk: false, col: '115,168,212', colT: 0, last: ''};
let mwBuilt = false;
function w2MusicWanted() { return !state.hidden.musicw; }   // part 24: the little bars next to the volume use the sound too
const MD = {web: '', webFor: '', vv: 50, vsent: 50, artAt: 0, artTries: 0, ok: false, t: '', a: '', app: '', st: 0, pos: 0, pos0: 0, len: 0, n: -2, an: -2, art: '', at: 0, hostOk: null, busy: false, vol: -1, mute: 0, volHold: 0, drag: false, seekHold: 0, tlv: -1, np: -1};
const MW_ICO = {
  prev: '<svg viewBox="0 0 24 24"><path d="M6 5h2v14H6zM20 5v14L9.5 12z"/></svg>',
  next: '<svg viewBox="0 0 24 24"><path d="M16 5h2v14h-2zM4 5v14l10.5-7z"/></svg>',
  play: '<svg viewBox="0 0 24 24"><path d="M7 4.5v15l13-7.5z"/></svg>',
  pause: '<svg viewBox="0 0 24 24"><path d="M6.5 4.5h4v15h-4zM13.5 4.5h4v15h-4z"/></svg>',
  rew10: '<svg viewBox="0 0 24 24"><path d="M12.5 3a9 9 0 0 0-8.2 5.3L2 6v6h6l-2.4-2.4A7 7 0 1 1 5.5 12H3.5a9 9 0 1 0 9-9z"/><text x="12.2" y="15" font-size="7.5" font-weight="bold" font-family="system-ui,sans-serif" text-anchor="middle" fill="currentColor">10</text></svg>',
  fwd10: '<svg viewBox="0 0 24 24"><path d="M11.5 3a9 9 0 0 1 8.2 5.3L22 6v6h-6l2.4-2.4A7 7 0 1 0 18.5 12h2a9 9 0 1 1-9-9z"/><text x="11.8" y="15" font-size="7.5" font-weight="bold" font-family="system-ui,sans-serif" text-anchor="middle" fill="currentColor">10</text></svg>',
  heart: '<svg viewBox="0 0 24 24"><path d="M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z"/></svg>',
  vol: '<svg viewBox="0 0 24 24"><path d="M3 9.5v5h4l5 4v-13l-5 4z"/><path d="M15.5 8.5a5 5 0 010 7M18 6a8.5 8.5 0 010 12" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" fill="none"/></svg>',
  mute: '<svg viewBox="0 0 24 24"><path d="M3 9.5v5h4l5 4v-13l-5 4z"/><path d="M15.5 9.5l5 5M20.5 9.5l-5 5" stroke="currentColor" stroke-width="2" stroke-linecap="round" fill="none"/></svg>'
};
const mwPost = q => { if (HOST) fetch(q, {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {}); };
const mwCmd = (c, v) => mwPost('/__mediacmd?c=' + c + '&v=' + Math.max(0, Math.round(v)));
function mwStep(delta) {
  const n = performance.now();
  let cur = MD.pos0;
  if (MD.st === 4 && MD.at) cur += (n - MD.at) / 1000;
  let target = Math.max(0, Math.round(cur + delta));
  if (MD.len > 0 && target > MD.len) target = MD.len;
  MD.pos0 = target;
  MD.at = n;
  MD.seekHold = n + 2500;
  mwCmd('seek', target);
  const sk = $('mwSeek');
  if (sk && MD.len > 0) {
    sk.value = Math.round(target / MD.len * 1000);
    mwFill(sk, sk.value / 10);
  }
  const posEl = $('mwPos');
  if (posEl) posEl.textContent = mwFmt(target);
  const vid = document.querySelector('#myBg video');
  if (vid && (!HOST || !MD.ok || MD.len <= 0)) {
    try { vid.currentTime = Math.max(0, Math.min(vid.duration || 9999, vid.currentTime + delta)); } catch (_) {}
  }
  mdBurst();
}
function mwToggleFav() {
  if (!state.favMusic) state.favMusic = [];
  const track = (MD.t || '').trim(), artist = (MD.a || '').trim();
  if (!track && !artist) {
    if (typeof toast === 'function') toast(state.uiLang === 'UA' ? 'Зараз нічого не грає' : 'Nothing is playing');
    return;
  }
  const idx = state.favMusic.findIndex(x => (x.track || x.title) === track && (x.artist || '') === artist);
  const btn = $('mwFav');
  if (idx >= 0) {
    state.favMusic.splice(idx, 1);
    if (btn) btn.classList.remove('active');
    save();
    if (typeof toast === 'function') toast(state.uiLang === 'UA' ? 'Видалено з плейлиста музики' : 'Removed from music playlist');
  } else {
    state.favMusic.push({
      track: track,
      artist: artist,
      app: MD.app || '',
      url: '',
      addedAt: Date.now()
    });
    if (btn) btn.classList.add('active');
    save();
    if (typeof toast === 'function') toast((state.uiLang === 'UA' ? '❤️ Додано в Плейлист музики: ' : '❤️ Added to Music Playlist: ') + (track || artist));
  }
}
function mwKey(k) {
  mwPost('/__mediakey?k=' + k);
  const n = performance.now();
  if (k === 'play') {
    if (MD.st === 4) MD.pos0 += (n - MD.at) / 1000;
    MD.at = n;
    MD.st = MD.st === 4 ? 5 : 4;
    const vid = document.querySelector('#myBg video');
    if (vid) { try { if (vid.paused) vid.play(); else vid.pause(); } catch (_) {} }
  } else if (k === 'next' || k === 'prev') {
    MD.pos0 = 0;
    MD.at = n;
    MD.st = 4;
    MD.sw = n + 3000;
    MD.swT = MD.t + '|' + MD.a;
  }
  mwText();
  mdBurst();
}
function mdBurst() { [150, 320, 520, 800, 1150, 1600, 2200, 3000].forEach(ms => setTimeout(() => { MD.again = true; mdPoll(); }, ms)); }   // the player needs a moment to answer: ask often right after a key
const mwFill = (el, pct) => el.style.setProperty('--v', Math.max(0, Math.min(100, pct)) + '%');
let mwVolTimer = 0;
function mwBuild() {
  const el = $('mwWidget'); if (mwBuilt) return; mwBuilt = true;
  el.innerHTML = `<div class="w2-inner" id="mwInner"><div class="pw-head panel-head"><span data-i18n="hPlayer">${t('hPlayer')}</span><span id="mwSt" class="panel-code">AUDIO</span></div>
    <div class="mw-body"><div id="mwAlbum" class="mw-album">&#9835;</div><div class="mw-main"><div id="mwTrack" class="mw-track"></div><div id="mwArtist" class="mw-artist"></div><div id="mwApp" class="mw-app"></div></div></div>
    <div id="mwTl" class="mw-tl">
      <button type="button" id="mwRew10" class="mw-skip-btn" title="Перемотати назад на 10 сек" aria-label="-10s"><span class="mw-sec">-10</span></button>
      <span id="mwPos">0:00</span>
      <input id="mwSeek" class="mw-range" type="range" min="0" max="1000" value="0" aria-label="Seek">
      <span id="mwLen">0:00</span>
      <button type="button" id="mwFwd10" class="mw-skip-btn" title="Перемотати вперед на 10 сек" aria-label="+10s"><span class="mw-sec">+10</span></button>
    </div>
    <div class="mw-row"><div id="mwCtl" class="mw-ctl">
      <button type="button" data-k="prev" id="mwPrev" class="mw-btn mw-pn" title="Попередній" aria-label="Previous">${MW_ICO.prev}</button>
      <button type="button" data-k="play" id="mwPlay" class="mw-big" title="Плей / Пауза" aria-label="Play / pause">${MW_ICO.play}</button>
      <button type="button" data-k="next" id="mwNext" class="mw-btn mw-pn" title="Наступний" aria-label="Next">${MW_ICO.next}</button>
      <button type="button" data-k="fav" id="mwFav" class="mw-btn mw-fav" title="Додати в плейлист музики (Сердечко)" aria-label="Favorite">${MW_ICO.heart}</button>
    </div>
    <div id="mwVol" class="mw-vol"><button type="button" id="mwMute" class="mw-mute-btn" title="Вимкнути звук" aria-label="Mute">${MW_ICO.vol}</button><input id="mwVolR" class="mw-range" type="range" min="0" max="100" value="50" aria-label="Volume"><span id="mwVolT">50%</span></div><div id="mwNow" class="mw-now" aria-hidden="true"><i></i><i></i><i></i><i></i><i></i></div></div>
    <canvas id="mwEq" class="mw-eq" width="360" height="72"></canvas><div id="mwLv" class="mw-lv"></div></div>`;
  const r10 = $('mwRew10'), f10 = $('mwFwd10');
  if (r10) r10.onclick = e => { e.stopPropagation(); mwStep(-10); };
  if (f10) f10.onclick = e => { e.stopPropagation(); mwStep(10); };
  el.querySelectorAll('.mw-ctl button').forEach(b => {
    b.onclick = e => {
      e.stopPropagation();
      const k = b.dataset.k;
      if (k === 'fav') mwToggleFav();
      else mwKey(k);
    };
  });
  const sk = $('mwSeek'), vr = $('mwVolR');
  sk.addEventListener('input', () => { MD.drag = true; mwFill(sk, sk.value / 10); $('mwPos').textContent = mwFmt(sk.value / 1000 * MD.len); });
  sk.addEventListener('change', () => { const sec = Math.round(sk.value / 1000 * MD.len); MD.pos0 = sec; MD.at = performance.now(); MD.seekHold = MD.at + 2500; mwCmd('seek', sec); setTimeout(() => { MD.drag = false; setTimeout(mdPoll, 100); }, 300); });
  vr.addEventListener('input', () => {   // Release 1.2 part 2: only the volume of the playing program (YouTube / YT Music / Spotify...), never the Windows master volume
    MD.vol = +vr.value; MD.vv = MD.vol; MD.mute = 0; MD.volHold = performance.now() + 2500; mwFill(vr, MD.vol); $('mwVolT').textContent = MD.vol + '%';
    if (!mwVolTimer) mwVolTimer = setTimeout(() => { mwVolTimer = 0; mwCmd('vol', MD.vv); if (window.ydLogLocal) ydLogLocal('volume slider -> ' + MD.vv); }, 110);   // many small steps while dragging, but not more than ~9 a second
  });
  vr.addEventListener('change', () => { clearTimeout(mwVolTimer); mwVolTimer = 0; MD.vv = +vr.value; MD.volHold = performance.now() + 2500; mwCmd('vol', MD.vv); if (window.ydLog) ydLog('volume slider released at ' + MD.vv); });   // the final value always goes out
  const muteBtn = $('mwMute');
  if (muteBtn) {
    muteBtn.onclick = e => {
      e.stopPropagation();
      MD.mute = MD.mute ? 0 : 1;
      MD.volHold = performance.now() + 2500;
      mwCmd('mute', MD.mute);
      muteBtn.classList.toggle('is-muted', !!MD.mute);
      muteBtn.innerHTML = MW_ICO[MD.mute ? 'mute' : 'vol'];
      muteBtn.title = MD.mute ? (state.uiLang === 'EN' ? 'Unmute' : 'Увімкнути звук') : (state.uiLang === 'EN' ? 'Mute' : 'Вимкнути звук');
      $('mwVolT').textContent = MD.mute ? '0%' : (MD.vol >= 0 ? MD.vol : MD.vv) + '%';
    };
  }
  w2Zoom();
}
function mdPoll() {   // now playing + volume from the Windows media session (any player: Spotify, browser, ...)
  if (!HOST || (state.hidden.musicw && !window.ydMdWant)) return;   // part 30: the Workshop player also needs the poll while the standard player is hidden
  if (window.ydPf && ydPf.mdSkip(MD)) return;   // Release 1.2: slower while nothing plays / on the extra monitor
  if (MD.busy) { MD.pend = 1; return; } MD.busy = true; MD.pend = 0; const t0 = performance.now();
  fetch('/__media', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject(new Error('old exe'))).then(j => {
    MD.hostOk = true;
    MD.vp = j.vp || ''; MD.dg = j.dg || '';
    if (j.sc !== MD._sc) { MD._sc = j.sc; if (window.ydLog) ydLog('player volume source: ' + j.sc + (j.vp ? ' (' + j.vp + ')' : '') + (j.dg ? ' | ' + j.dg : '')); }
    if (performance.now() > MD.volHold) { if (j.sc === 'app' && typeof j.vol === 'number') { MD.vol = MD.vv = j.vol; MD.mute = j.mute ? 1 : 0; } else { MD.vol = -1; MD.mute = 0; } }   // part 2: no own audio session -> the slider keeps its value and waits (the host applies it as soon as the program has a session)
    MD.ok = !!j.ok; if (!j.ok) { MD.t = MD.a = MD.app = ''; MD.st = 0; MD.pos = MD.pos0 = MD.len = 0; if (MD.art) MD.art = ''; MD.an = -2; return; }
    const nt = j.t || '', nst = j.st | 0, nlen = j.len | 0, changed = nt !== MD.t || nst !== MD.st || nlen !== MD.len;
    MD.t = nt; MD.a = j.a || j.al || ''; if (changed) setTimeout(mwText, 0); MD.app = (j.app || '').replace(/\.exe$/i, '').replace(/^.*!/, ''); MD.st = nst; MD.len = nlen;
    const now = performance.now(), half = Math.min(400, (now - t0) / 2);   // the answer is already old by half of the round trip
    if (!MD.drag && now > MD.seekHold) {   // the program sends whole seconds (cut down): the real position is about np + .5
      const est = MD.pos0 + (MD.st === 4 ? (now - MD.at) / 1000 : 0), np = j.pos | 0, tgt = np + (MD.st === 4 ? .5 + half / 1000 : 0), diff = tgt - est;
      /* Part 7 (the "counts 2 seconds and jumps back" bug): many players (browsers, Spotify...) give Windows a position only once in a while,
         so np stays the SAME number for many polls while the song plays on. Such a number is old, not a seek: the local count keeps running. */
      const stale = !changed && MD.st === 4 && np === MD.np;
      MD.np = np;
      if (changed || MD.st !== 4) { MD.pos0 = tgt; MD.at = now; }       // new track / pause / play: take the real position
      else if (stale) { MD.pos0 = est; MD.at = now; }                   // old number: keep counting by ourselves, never go back
      else if (diff > 2.5 || diff < -4) { MD.pos0 = tgt; MD.at = now; } // a real jump (seek in the player itself)
      else { MD.pos0 = est + diff * .12; MD.at = now; }                 // small drift is eased in gently
    }
    if (j.an !== MD.an) { MD.an = j.an; MD.artTries = 0; mwArt(); }
    else if (!MD.art && MD.artTries < 45 && now - MD.artAt > 1800) mwArt();   // part 24: the cover often arrives a few seconds after the title: keep asking for a while
  }).catch(() => { MD.hostOk = false; MD.ok = false; }).then(() => { MD.busy = false; if (MD.pend) { MD.pend = 0; setTimeout(mdPoll, 60); } else if (MD.sw && performance.now() < MD.sw) setTimeout(mdPoll, 250); else mwText(); });
}
let MW_J = 0;
function mwJsonp(url, ok) {   // part 24c: a tiny JSONP helper (the cover search needs no key); gives null on any error / after 7 s
  const cb = 'ydJ' + (++MW_J) + '_' + (Date.now() % 100000), sc = document.createElement('script'); let fin = false;
  const done = r => { if (fin) return; fin = true; try { delete window[cb]; } catch (e) { window[cb] = undefined; } sc.remove(); ok(r); };
  window[cb] = j => done(j); sc.onerror = () => done(null); setTimeout(() => done(null), 7000);
  sc.src = url + (url.indexOf('?') < 0 ? '?' : '&') + 'callback=' + cb; document.head.appendChild(sc);
}
function mwWebArt() {   // part 24c: no cover from the player -> look for one by the name: Apple iTunes, then Deezer; first "artist + title", then the title alone; retries every 25 s
  const key = (MD.t || '') + '|' + (MD.a || '');
  if (MD.webFor === key) { if (MD.web || MD.webBusy || performance.now() - (MD.webAt || 0) < 25000) return; } else { MD.webFor = key; MD.web = ''; MD.webAt = 0; }
  const cl = x => (x || '').replace(/\([^)]*\)|\[[^\]]*\]|official.*$|lyrics?|audio|video|hd|4k|- topic/ig, ' ').replace(/[-–—|_~]/g, ' ').replace(/\s+/g, ' ').trim();
  const t1 = (cl(MD.a) + ' ' + cl(MD.t)).trim(), t2 = cl(MD.t), terms = t1 ? (t2 && t2 !== t1 ? [t1, t2] : [t1]) : (t2 ? [t2] : []); if (!terms.length) return;
  const steps = [], enc = encodeURIComponent;
  terms.forEach(tm => {
    steps.push(cb => mwJsonp('https://itunes.apple.com/search?media=music&entity=song&limit=1&term=' + enc(tm), j => { const r = j && j.results && j.results[0]; cb(r && r.artworkUrl100 ? r.artworkUrl100.replace(/\/\d+x\d+bb\./, '/300x300bb.') : ''); }));
    steps.push(cb => mwJsonp('https://api.deezer.com/search?output=jsonp&limit=1&q=' + enc(tm), j => { const r = j && j.data && j.data[0]; cb((r && r.album && (r.album.cover_big || r.album.cover_medium)) || ''); }));
  });
  MD.webBusy = true;
  const run = i => {
    if (MD.webFor !== key) { MD.webBusy = false; return; }
    if (i >= steps.length) { MD.webBusy = false; MD.webAt = performance.now(); return; }
    steps[i](u => { if (MD.webFor !== key) { MD.webBusy = false; return; } if (u) { MD.web = u; MD.webBusy = false; mwText(); } else run(i + 1); });
  };
  run(0);
}
/* Release 1.2 part 3b: Windows often hands over a rectangular cover already padded into a SQUARE with black (or plain) bars. The bars are cut off here,
   so a 16:9 picture is shown 16:9 and a really square one stays square. Only data: pictures (the player's own); anything unreadable is left as it is. */
function mwTrim(src) {
  if (!/^data:image\//.test(src)) return src;
  const k = src.length + ':' + src.slice(-48), T = MD._tr;
  if (T && T.k === k) return T.v || src;
  MD._tr = {k, v: ''};
  const fin = v => { if (MD._tr && MD._tr.k === k) { MD._tr.v = v; mwText(); } };
  const im = new Image();
  im.onerror = () => fin(src);
  im.onload = () => {
    try {
      const W = im.naturalWidth, H = im.naturalHeight; if (W < 24 || H < 24) return fin(src);
      const sc = Math.min(1, 200 / Math.max(W, H)), w = Math.max(1, Math.round(W * sc)), h = Math.max(1, Math.round(H * sc));
      const cv = document.createElement('canvas'); cv.width = w; cv.height = h; const g = cv.getContext('2d'); g.drawImage(im, 0, 0, w, h);
      const d = g.getImageData(0, 0, w, h).data, P = (x, y) => (y * w + x) * 4;
      const near = (a, b, t) => Math.abs(d[a] - d[b]) <= t && Math.abs(d[a + 1] - d[b + 1]) <= t && Math.abs(d[a + 2] - d[b + 2]) <= t;
      const dark = a => { const v = (d[a] + d[a + 1] + d[a + 2]) / 3; return v < 48 || v > 238; };   // only black / white bars
      const row = (y, ref) => { const f = P(0, y); if (!dark(ref) || !near(f, ref, 10)) return false; for (let x = 1; x < w; x++) if (!near(P(x, y), f, 16)) return false; return true; };
      const col = (x, ref) => { const f = P(x, 0); if (!dark(ref) || !near(f, ref, 10)) return false; for (let y = 1; y < h; y++) if (!near(P(x, y), f, 16)) return false; return true; };
      let t = 0, b = h - 1, l = 0, r = w - 1;
      while (t < h - 2 && row(t, P(0, 0))) t++;
      while (b > t + 1 && row(b, P(0, h - 1))) b--;
      while (l < w - 2 && col(l, P(0, 0))) l++;
      while (r > l + 1 && col(r, P(w - 1, 0))) r--;
      if (t + (h - 1 - b) < h * .08) { t = 0; b = h - 1; }   // thin edges are part of the picture
      if (l + (w - 1 - r) < w * .08) { l = 0; r = w - 1; }
      const cw = r - l + 1, ch = b - t + 1;
      if ((cw > w * .96 && ch > h * .96) || cw < w * .25 || ch < h * .25) return fin(src);
      const ox = Math.round(l / sc), oy = Math.round(t / sc), ow = Math.min(W - ox, Math.round(cw / sc)), oh = Math.min(H - oy, Math.round(ch / sc)), k2 = Math.min(1, 700 / Math.max(ow, oh));
      const o = document.createElement('canvas'); o.width = Math.round(ow * k2); o.height = Math.round(oh * k2); o.getContext('2d').drawImage(im, ox, oy, ow, oh, 0, 0, o.width, o.height);
      if (window.ydLog) ydLog('cover bars cut: ' + W + 'x' + H + ' -> ' + ow + 'x' + oh);
      fin(o.toDataURL('image/jpeg', .92));
    } catch (e) { fin(src); }
  };
  im.src = src; return src;
}
function mwFrame(img) {   // part 24c: the cover frame takes the shape of the picture: a square cover -> a square frame, a wide one -> a wide frame
  /* Release 1.2 part 3: before, a picture that was already "complete" but not yet decoded (naturalWidth 0) was never measured, so a rectangular cover stayed in the square frame.
     Now: measure on load AND by a short timer, and the whole picture is always shown (object-fit: contain over a blurred copy, see ui4.css). */
  const wd = $('mwWidget'); if (!wd) return;
  const set = r => {
    r = Math.max(.6, Math.min(2.2, r)); if (Math.abs(r - 1) < .08) r = 1; const v = r.toFixed(3);
    if (wd.style.getPropertyValue('--mwa-r') !== v) { wd.style.setProperty('--mwa-r', v); if (window.ydLog) ydLog('cover frame ratio ' + v + (img ? ' (picture ' + img.naturalWidth + 'x' + img.naturalHeight + ')' : '')); }
  };
  if (!img) { set(1); return; }
  const go = () => { if (img.naturalWidth > 0 && img.naturalHeight > 0) { set(img.naturalWidth / img.naturalHeight); return true; } return false; };
  img.addEventListener('load', go); img.addEventListener('error', () => { set(1); if (window.ydLog) ydLog('cover picture failed to load: ' + String(img.src).slice(0, 80)); MD.badPic = img.src; });
  if (!go()) { let n = 0; const iv = setInterval(() => { if (go() || ++n > 25 || !img.isConnected) clearInterval(iv); }, 160); }
}
function mwArt() {   // part 24
  MD.artAt = performance.now(); MD.artTries++;
  fetch('/__mediaart', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.text()).then(x => {
    x = (x || '').trim(); if (/^data:[^;,]*;base64,/.test(x) && !/^data:image\//.test(x)) x = x.replace(/^data:[^;,]*/, 'data:image/jpeg');
    const art = /^data:image\//.test(x) && x.length > 200 ? x : ''; if (art !== MD.art) { MD.art = art; mwText(); }
  }).catch(() => {});
}
const mwFmt = s => { s = Math.max(0, Math.floor(s)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };
if (!HOST && typeof window.wallpaperRegisterAudioListener === 'function') {   // Wallpaper Engine: 128 values (64 left + 64 right)
  window.wallpaperRegisterAudioListener(a => {
    if (!a || a.length < 64 || state.hidden.musicw) return; W2A.we = true;
    let sum = 0; for (let i = 0; i < 16; i++) { let s = 0; for (let j = 0; j < 4; j++) s += (a[i * 4 + j] + (a[64 + i * 4 + j] || 0)) / 2; const v = Math.min(1, Math.sqrt(s / 4) * 1.15); W2A.b[i] += (v - W2A.b[i]) * .5; sum += v; }
    W2A.lv = sum / 16;
  });
}
/* part 47: the source of the sound ("SOURCE · Spotify"). The host gives the Windows app id (Chrome, MSEdge, SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify, ...): turn it into a name a person knows. */
const MW_SRC = [[/^spotify/i, 'Spotify'], [/^(chrome|google\s*chrome)/i, 'Chrome'], [/^(msedge|microsoft\.?edge|edge)/i, 'Edge'], [/^firefox|^mozilla/i, 'Firefox'], [/^opera/i, 'Opera'], [/^brave/i, 'Brave'], [/^vivaldi/i, 'Vivaldi'], [/^vlc/i, 'VLC'],
  [/^(zunemusic|microsoft\.zunemusic|groove)/i, 'Groove'], [/^(microsoft\.media\.player|zunevideo|microsoft\.zunevideo)/i, 'Media Player'], [/^itunes|^applemusic/i, 'Apple Music'], [/^youtube.?music|^ytmusic/i, 'YouTube Music'], [/^yandex/i, 'Yandex'],
  [/^(aimp)/i, 'AIMP'], [/^(foobar2000)/i, 'foobar2000'], [/^(winamp)/i, 'Winamp'], [/^(potplayer)/i, 'PotPlayer'], [/^(mpc-?hc|mpc-?be)/i, 'MPC'], [/^mpv/i, 'mpv'], [/^discord/i, 'Discord'], [/^telegram/i, 'Telegram'], [/^tidal/i, 'TIDAL'], [/^deezer/i, 'Deezer'], [/^soundcloud/i, 'SoundCloud']];
function mwSrcName(raw) {
  let a = String(raw || '').trim(); if (!a) return '';
  a = a.replace(/\.exe$/i, '').replace(/^.*!/, '');                       // "Pkg_hash!App" -> "App"
  for (const [re, nm] of MW_SRC) if (re.test(a) || re.test(String(raw))) return nm;
  a = a.replace(/_[a-z0-9]{10,}$/i, '').replace(/^[A-Za-z0-9]+\.(?=[A-Za-z])/, '').replace(/[._-]+/g, ' ').replace(/([a-z])([A-Z])/g, '$1 $2').trim();   // "SomeVendor.CoolPlayer_abc123xyz0" -> "Cool Player"
  return a.length > 28 ? a.slice(0, 27) + '…' : a;
}
window.mwSrcName = mwSrcName;
function mwText() {
  const T = $('mwTrack'), A = $('mwArtist'), S = $('mwSt'), P = $('mwApp'); if (!T) return;
  const lvl = (typeof MX !== 'undefined' && MX.got) ? (MX.play ? w2i('play', 0) : w2i('quiet', 0)) : w2i('wait', 0);
  let tr, ar, st, app = '';
  if (HOST) {
    if (MD.ok && (MD.t || MD.a)) { tr = MD.t || mwSrcName(MD.app); ar = MD.a; app = mwSrcName(MD.app) ? w2('mSrc') + ' · ' + mwSrcName(MD.app) : ''; st = MD.st === 4 ? w2('mPlaying') : MD.st === 5 ? w2('mPaused') : 'AUDIO'; }
    else if (MD.hostOk === false) { tr = w2('mOld'); ar = lvl; st = 'AUDIO'; }
    else { tr = w2('mNone'); ar = lvl; st = 'IDLE'; }
  } else { const t0 = $('track'), a0 = $('artist'); tr = t0 ? t0.textContent : w2i('track', 0); ar = a0 ? a0.textContent : ''; st = $('mediaStatus') ? $('mediaStatus').textContent : 'AUDIO'; }
  const swOn = !!MD.sw && performance.now() < MD.sw && (MD.t + '|' + MD.a) === MD.swT; if (!swOn && MD.sw && performance.now() >= MD.sw) MD.sw = 0;
  const wd = $('mwWidget'); if (wd && wd.classList.contains('mw-switching') !== swOn) wd.classList.toggle('mw-switching', swOn);
  if (T._v !== tr) { T._v = tr; T.textContent = tr; } if (A._v !== ar) { A._v = ar; A.textContent = ar; } if (P._v !== app) { P._v = app; P.textContent = app; }
  if (S._v !== st) { S._v = st; S.textContent = st; }
  const al = $('mwAlbum'); al.style.display = state.mw.art ? '' : 'none';
  if (state.mw.art) {
    if (HOST) { if (MD.ok && !MD.art && state.mw.web && MD.artTries >= 2) mwWebArt();
      const pic0 = MD.art ? mwTrim(MD.art) : (state.mw.web && MD.ok ? MD.web : ''), pic = pic0 && pic0 !== MD.badPic ? pic0 : '', h = pic ? `<img class="bg" alt="" referrerpolicy="no-referrer" src="${pic}"><img class="fg" alt="" referrerpolicy="no-referrer" src="${pic}">` : '&#9835;'; if (al._h !== h) { al._h = h; al.innerHTML = h; mwFrame(pic ? al.querySelector('img.fg') : null); }
      al.classList.toggle('noart', !pic); }
    else if ($('album')) { const h = $('album').innerHTML; if (al._h !== h) { al._h = h; al.innerHTML = h; } }
  }
  const lv = $('mwLv'); lv.style.display = state.mw.lvl ? '' : 'none';
  $('mwEq').style.display = state.mw.eq ? '' : 'none';
  const live = HOST && state.mw.ctl && MD.hostOk !== false;
  $('mwCtl').style.display = live ? '' : 'none';
  const pl = $('mwPlay'); if (pl) { const ic = MD.st === 4 ? 'pause' : 'play'; if (pl._i !== ic) { pl._i = ic; pl.innerHTML = MW_ICO[ic]; } }
  const favEl = $('mwFav');
  if (favEl) {
    const track = (MD.t || '').trim(), artist = (MD.a || '').trim();
    const isFav = !!(track && state.favMusic && state.favMusic.some(x => (x.track || x.title) === track && (x.artist || '') === artist));
    favEl.classList.toggle('active', isFav);
  }
  const tl = $('mwTl'), showTl = live && MD.ok && MD.len > 0; tl.style.display = showTl ? '' : 'none';
  mwTimeline();
  const vb = $('mwVol'), showV = live; vb.style.display = showV ? '' : 'none';   // part 24: always shown (if Windows does not give the level, the slider works by the volume keys)
  if (showV) {
    const vbox = $('mwVol'); if (vbox) { const nv = MD.vol < 0, en = state.uiLang === 'EN', tt = nv ? (en ? 'This program has no volume of its own - the Windows volume is not touched' : 'Немає окремої гучності програми — системну гучність Windows не чіпаю') + (MD.dg ? '\n' + MD.dg : '') : (en ? 'Program volume: ' : 'Гучність програми: ') + (MD.vp || MD.app); if (vbox._nv !== nv) { vbox._nv = nv; vbox.style.opacity = nv ? '.55' : ''; } if (vbox.title !== tt) vbox.title = tt; }
    const lv0 = MD.vol >= 0 ? MD.vol : MD.vv, vr = $('mwVolR'); if (document.activeElement !== vr) { vr.value = lv0; mwFill(vr, lv0); }
    const t2 = MD.mute ? '0%' : lv0 + '%'; if ($('mwVolT')._v !== t2) { $('mwVolT')._v = t2; $('mwVolT').textContent = t2; }
    const ic = MD.mute ? 'mute' : 'vol', mb = $('mwMute');
    if (mb) {
      if (mb._i !== ic) { mb._i = ic; mb.innerHTML = MW_ICO[ic]; }
      mb.classList.toggle('is-muted', !!MD.mute);
      mb.title = MD.mute ? (state.uiLang === 'EN' ? 'Unmute' : 'Увімкнути звук') : (state.uiLang === 'EN' ? 'Mute' : 'Вимкнути звук');
    }
  }
}
function mwTimeline() {   // runs every frame: the slider moves smoothly instead of once a second
  if (MD.drag || !$('mwTl') || $('mwTl').style.display === 'none' || !(MD.len > 0)) return;
  const pos = Math.min(MD.len, Math.max(0, MD.pos0 + (MD.st === 4 ? (performance.now() - MD.at) / 1000 : 0))), v = Math.round(pos / MD.len * 1000);
  if (v === MD.tlv && Math.floor(pos) === MD.tls) return; MD.tlv = v; MD.tls = Math.floor(pos);
  const sk = $('mwSeek'); sk.value = v; mwFill(sk, v / 10);
  const a = mwFmt(pos), b = mwFmt(MD.len), pe = $('mwPos'), le = $('mwLen'); if (pe._v !== a) { pe._v = a; pe.textContent = a; } if (le._v !== b) { le._v = b; le.textContent = b; }
}
function mwNowBars() {   // part 24: five small bars next to the volume: they dance when something plays
  const box = $('mwNow'); if (!box) return; const bs = box.children, playing = MD.st === 4 || (typeof MX !== 'undefined' && MX.play && !MD.ok);
  if (box._p !== playing) { box._p = playing; box.classList.toggle('on', playing); }
  const G = [[0, 2], [2, 5], [5, 8], [8, 12], [12, 16]];
  for (let i = 0; i < 5; i++) { let s = 0; for (let j = G[i][0]; j < G[i][1]; j++) s += W2A.b[j]; const v = playing ? Math.min(1, .18 + Math.pow(s / (G[i][1] - G[i][0]), .8) * 1.15 + (typeof MX === 'undefined' || !MX.got ? .25 * (.5 + .5 * Math.sin(performance.now() / 170 + i * 1.7)) : 0)) : .14; bs[i].style.transform = 'scaleY(' + v.toFixed(2) + ')'; }
}
function mwDraw() {
  const cv = $('mwEq'); if (!cv) return; const dr = !!state.mw.eq, g = cv.getContext('2d'), W = cv.width, H = cv.height, N = 16, st = state.mw.st;
  const src = HOST && typeof MX !== 'undefined' ? MX.tb : null; let sum = 0;
  const now2 = performance.now(), dt2 = Math.min(80, now2 - (W2A.t || now2)), k2 = dt2 / 32, gn = Math.max(.15, Math.min(3, ((state.music && state.music.gain) || 60) / 100)); W2A.t = now2;   // 4.1: same sensitivity as the music settings, calmer rise and fall
  for (let i = 0; i < N; i++) { const tgt = src ? Math.min(1, (src[i] || 0) * gn) : W2A.b[i]; if (src) W2A.b[i] += (tgt - W2A.b[i]) * (tgt > W2A.b[i] ? 1 - Math.pow(((state.music && state.music.vm === 1) ? .06 : .62), k2) : 1 - Math.pow(((state.music && state.music.vm === 1) ? .6 : .9), k2)); sum += W2A.b[i]; }
  W2A.lv = sum / N;
  if (performance.now() - W2A.colT > 1500) { W2A.colT = performance.now(); const c = getComputedStyle(document.documentElement).getPropertyValue('--a').trim(); if (c) W2A.col = c; }
  mwNowBars();
  if (!dr) return;
  g.clearRect(0, 0, W, H); const gap = 6, bw = (W - gap * (N - 1)) / N;
  for (let i = 0; i < N; i++) {
    const v = Math.max(.04, Math.min(1, W2A.b[i])), x = i * (bw + gap); g.fillStyle = `rgba(${W2A.col},${.45 + v * .55})`;
    if (st === 1) { const h = v * H / 2; g.fillRect(x, H / 2 - h, bw, h * 2); }
    else if (st === 2) { const n = Math.max(1, Math.round(v * 6)); for (let k = 0; k < n; k++) { g.beginPath(); g.arc(x + bw / 2, H - 6 - k * 11, Math.min(bw / 2, 4.5), 0, 6.283); g.fill(); } }
    else { const h = v * H; g.fillRect(x, H - h, bw, h); }
  }
  const pc = Math.round(W2A.lv * 100); if (state.mw.lvl) { const t = `${w2('load')} ${pc}%`; const lv = $('mwLv'); if (lv._v !== t) { lv._v = t; lv.textContent = t; } }
}
function mwLoop() {
  const on = !state.hidden.musicw && !document.hidden;
  if (on) { mwBuild(); const n = performance.now(); if (n - (mwLoop._d || 0) > 33) { mwLoop._d = n; mwDraw(); } mwTimeline(); }   // the bars ~30 fps, the time and the slider every frame
  const nw = performance.now(); if (on && (MD.st === 4 || (typeof MX !== 'undefined' && MX.got))) mwLoop._hot = nw + 2000;   // part 39: 60 Hz only while playing / heard (+2 s tail)
  if (on) { if (nw < (mwLoop._hot || 0)) requestAnimationFrame(mwLoop); else setTimeout(mwLoop, 250); } else setTimeout(mwLoop, 600);
}

/* ---------- apply everything ---------- */
/* Release 1.3 part 32: own layout of the player widget. state.mw.lay = null (standard) or {o: [part ids in order], h: [hidden ids]}. Only CSS order + a hide class, nothing is rebuilt. */
const MW_PARTS = ['head', 'cover', 'tl', 'ctl', 'vol', 'now', 'eq', 'lv'], MW_SEL = {head: '.pw-head', cover: '.mw-body', tl: '#mwTl', ctl: '#mwCtl', vol: '#mwVol', now: '#mwNow', eq: '#mwEq', lv: '#mwLv'};
function mwLayApply() {
  const inner = $('mwInner'); if (!inner) return; const L = null;   // part 16: the editor window is gone, the layout is always the standard one
  inner.classList.toggle('mw-cus', !!L); inner.dataset.skin = 'classic';
  MW_PARTS.forEach(k => { const e = inner.querySelector(MW_SEL[k]); if (!e) return; e.style.order = L ? String(L.o.indexOf(k)) : ''; e.classList.toggle('mw-lhide', !!(L && L.h.includes(k))); });
}
function w2Zoom() { const a = $('pwInner'), b = $('mwInner'); if (a) a.style.zoom = w2Ranges.size[state.pct.size]; if (b) b.style.zoom = w2Ranges.size[state.mw.size]; }
let w2CkSig = '';
function w2Apply() {
  try { mwLayApply(); } catch (e) {}
  const B = document.body, r = document.documentElement.style, L = state.wl, C = state.clk, F = state.fm;
  r.setProperty('--wgs', (Math.max(.7, Math.min(1.35, innerWidth / 1920)) * L.sz / 100).toFixed(3)); r.setProperty('--w2r', L.r + 'px'); r.setProperty('--w2bl', L.bl + 'px'); r.setProperty('--w2ba', (L.bg / 100).toFixed(2));
  B.classList.toggle('w2-r', L.r > 0); B.classList.toggle('w2-bl', L.bl > 0); B.classList.toggle('w2-bg', L.bg > 0); B.classList.toggle('w2-nobd', !L.bd);
  B.classList.toggle('w2-fm', !!F.on && !SECONDARY);
  B.classList.toggle('clk-nosec', !C.sec); B.classList.toggle('clk-nodate', C.dfmt === 3); B.classList.toggle('clk-nohand', !C.hand);
  B.classList.toggle('clk-t1', C.ticks === 1); B.classList.toggle('clk-t2', C.ticks === 2);
  for (let i = 1; i <= 4; i++) B.classList.toggle('clk-f' + i, C.font === i);
  if (window.ckApply) ckApply();
  const ck = $('clock'); if (ck) { ck.style.zoom = C.cpx ? 1 : C.cs / 100; ck.style.fontSize = C.cpx ? C.cpx + 'px' : ''; }
  const an = document.querySelector('.analog-clock'); if (an) { an.style.zoom = C.apx ? 1 : C.as / 100; an.style.width = C.apx ? C.apx + 'px' : ''; }
  const cksig = C.cpx + '|' + C.apx + '|' + C.cs + '|' + C.as; if (w2CkSig && cksig !== w2CkSig && typeof lockLayout === 'function') lockLayout(); w2CkSig = cksig;   // Release 1: the clocks changed size -> re-measure the reserved hero block
  let ap = $('clkAp'); if (!ap && $('cs')) { ap = w2El('span', 'clk-ap'); ap.id = 'clkAp'; $('cs').after(ap); }
  if (ap) { ap.style.display = C.h12 ? '' : 'none'; if (C.h12) ap.textContent = new Date().getHours() < 12 ? 'AM' : 'PM'; }
  try { if (typeof window.forceClockUpdate === 'function') window.forceClockUpdate(); } catch (_) {}
  r.setProperty('--note-fs', (state.wl.nfs || 16) + 'px');   // Part 6: notes font size
  ['pct', 'musicw'].forEach(k => setOffsetStyle(k)); w2Zoom(); pctSig = ''; pctTick(); mwText();
  if (window.wzApply) window.wzApply();
  wdApply();
}

/* ---------- WIDGETS tab ---------- */
let W2S = [];
const w2Commit = () => { save(); w2Apply(); W2S.forEach(f => f()); };
function w2Card(title, sub) { const c = w2El('div', 'layout-card move-card w2-card'); c.append(w2El('div', 'card-title', title)); if (sub) c.append(w2El('p', '', sub)); return c; }
function w2Sw(card, label, sub, get, set) {
  const r = w2El('div', 'switch-row'); r.innerHTML = `<div class="switch-text"><b>${label}</b>${sub ? `<small>${sub}</small>` : ''}</div>`;
  const b = w2El('button', 'switch', '<i></i>'); b.type = 'button'; b.setAttribute('role', 'switch'); b.onclick = () => { set(get() ? 0 : 1); w2Commit(); }; r.append(b); card.append(r);
  W2S.push(() => { const on = !!get(); b.classList.toggle('on', on); b.setAttribute('aria-checked', String(on)); });
}
function w2Range(card, label, min, max, step, get, set, fmt) {
  const f = w2El('label', 'ex-field'), sp = w2El('span'), val = w2El('span'); sp.append(label + ' · ', val);
  const inp = w2El('input', 'tw-range'); inp.type = 'range'; inp.min = min; inp.max = max; inp.step = step;
  inp.oninput = () => { set(+inp.value); val.textContent = fmt(+inp.value); save(); w2Apply(); };
  f.append(sp, inp); card.append(f);
  W2S.push(() => { if (document.activeElement !== inp) inp.value = get(); val.textContent = fmt(get()); });
}
function w2Seg(card, label, names, get, set) {
  const f = w2El('div', 'ex-field'); f.append(w2El('span', '', label)); const seg = w2El('div', 'seg tw-seg');
  names.forEach((n, i) => { const b = w2El('button', 'mini-btn', n); b.type = 'button'; b.onclick = () => { set(i); w2Commit(); }; seg.append(b); });
  f.append(seg); card.append(f); W2S.push(() => [...seg.children].forEach((b, i) => b.classList.toggle('active', i === get())));
}
function w2Size(card, label, get, set) {
  const r = w2El('div', 'size-row'); r.innerHTML = `<span class="size-row-name">${label}</span><div class="size-controls"><button type="button" aria-label="Smaller">&minus;</button><span class="size-value">M</span><button type="button" aria-label="Larger">+</button></div>`;
  const [dn, up] = r.querySelectorAll('button'), v = r.querySelector('.size-value');
  dn.onclick = () => { set(Math.max(0, get() - 1)); w2Commit(); }; up.onclick = () => { set(Math.min(4, get() + 1)); w2Commit(); }; card.append(r);
  W2S.push(() => { v.textContent = ['XS', 'S', 'M', 'L', 'XL'][get()]; dn.disabled = get() <= 0; up.disabled = get() >= 4; });
}
function w2Inst(card, key) {
  card.dataset.wkey = key;   // ui2.js: the widget list shows ON / OFF for this card
  const bar = w2El('div', 'inst-bar'), st = w2El('span', 'inst-status'), bi = w2El('button', 'wide-btn primary inst-btn', w2('inst')), bu = w2El('button', 'wide-btn inst-btn uninst', w2('uninst'));
  bi.type = bu.type = 'button'; bi.onclick = () => { state.hidden[key] = false; setOffsetStyle(key); w2Commit(); }; bu.onclick = () => { state.hidden[key] = true; setOffsetStyle(key); w2Commit(); };
  bar.append(st, bi, bu); card.append(bar);
  W2S.push(() => { const on = !state.hidden[key]; st.textContent = on ? w2('isOn') : w2('isOff'); st.classList.toggle('on', on); bi.style.display = on ? 'none' : 'block'; bu.style.display = on ? 'block' : 'none'; card.classList.toggle('w2-on', on); });
}
/* ---------- Release 1.1: DESIGNS of the widgets ----------
   state.wl.ds = design of all widgets (0 = standard), state.wl.pd = {key: design} for single widgets. The design is only a data-wd="N" attribute on the widget, the looks are in style.css (body [data-wd="N"]).
   The sliders (corners / blur / background / frame) still work on top of any design. */
const WD_EL = {notesPanel: '#notesPanel', progressPanel: '#progressPanel', sysPanel: '#sysPanel', mediaPanel: '#mediaPanel', timer: '#timerWidget', daily: '#dailyWidget', calc: '#calcWidget', pct: '#pctWidget', musicw: '#mwWidget', aiPanel: '#aiPanel', weather: '#weatherWidget', chaos: '#chaosWidget', mediaHub: '#mediaHubWidget', wk1: '#wkWidget1', wk2: '#wkWidget2', wk3: '#wkWidget3', wk4: '#wkWidget4'};
const WD_N = 33;
function wdApply() {
  const L = state.wl || {}, pd = L.pd || {}, g = L.ds | 0;
  for (const k in WD_EL) {
    const e = document.querySelector(WD_EL[k]); if (!e) continue;
    const d = pd[k] !== undefined ? pd[k] : g;
    if (d) { if (e.getAttribute('data-wd') !== String(d)) e.setAttribute('data-wd', d); } else if (e.hasAttribute('data-wd')) e.removeAttribute('data-wd');
  }
}
window.wdApply = wdApply;
function wdBuild(root) {
  const L = state.wl; if (!L.pd) L.pd = {};
  let c = w2Card(w2('wdT'), w2('wdSub')); c.classList.add('w2-wide');
  const grid = w2El('div', 'wd-grid'), cards = [];
  for (let i = 0; i <= WD_N; i++) {
    const b = w2El('button', 'wd-card', `<div class="panel wd-prev"${i ? ' data-wd="' + i + '"' : ''}><b>Aa 12:30</b><i></i></div><span>${w2Esc(w2i('wdNames', i))}</span>`); b.type = 'button';
    b.onclick = () => { state.wl.ds = i; w2Commit(); }; grid.append(b); cards.push(b);
  }
  c.append(grid); W2S.push(() => cards.forEach((b, i) => b.classList.toggle('active', (state.wl.ds | 0) === i)));
  root.append(c);
  c = w2Card(w2('wdPerT'), '');   // part 5: the single-widget designs are a card of their own (it sat under the grid and pushed the page out of shape)
  Object.keys(WD_EL).filter(k => k === 'timer' || k === 'daily' || k === 'calc' || k === 'pct' || k === 'musicw' || chipKeys.includes(k)).forEach(k => {
    const row = w2El('div', 'wd-row', `<span>${w2Esc(t(chipNames[k]))}</span>`), sel = w2El('select', 'wd-sel');
    const o0 = w2El('option', '', w2Esc(w2('wdSame'))); o0.value = '-1'; sel.append(o0);
    for (let i = 0; i <= WD_N; i++) { const o = w2El('option', '', w2Esc(w2i('wdNames', i))); o.value = String(i); sel.append(o); }
    sel.onchange = () => { const v = +sel.value; if (!state.wl.pd) state.wl.pd = {}; if (v < 0) delete state.wl.pd[k]; else state.wl.pd[k] = v; w2Commit(); };
    row.append(sel); c.append(row); W2S.push(() => { const pd = state.wl.pd || {}; const v = pd[k] === undefined ? '-1' : String(pd[k]); if (sel.value !== v) sel.value = v; });
  });
  const rd = w2El('button', 'wide-btn', w2('wdReset')); rd.type = 'button'; rd.onclick = () => { state.wl.ds = 0; state.wl.pd = {}; w2Commit(); }; c.append(rd);
  root.append(c);
  // look sliders (they were a separate card before; they sit right under the designs now)
  c = w2Card(w2('lookT'), '');
  w2Range(c, w2('wsz'), 60, 150, 5, () => state.wl.sz, v => state.wl.sz = v, v => v + '%');
  w2Range(c, w2('rad'), 0, 28, 1, () => state.wl.r, v => state.wl.r = v, v => v + 'px');
  w2Range(c, w2('blur'), 0, 30, 1, () => state.wl.bl, v => state.wl.bl = v, v => v + 'px');
  w2Range(c, w2('bg'), 0, 90, 5, () => state.wl.bg, v => state.wl.bg = v, v => v ? v + '%' : 'AUTO');
  w2Sw(c, w2('bd'), '', () => state.wl.bd, v => state.wl.bd = v);
  const rb = w2El('button', 'wide-btn', w2('reset')); rb.type = 'button'; rb.onclick = () => { ['r', 'bl', 'bg', 'bd', 'sz'].forEach(k => state.wl[k] = W2_DEF.wl[k]); w2Commit(); }; c.append(rb);
  root.append(c);
}
function w2Build() {
  const root = $('w2Root'); if (!root) return; const pre = $('w2Pre'); if (pre) root.querySelectorAll('.w2-static').forEach(x => pre.append(x));   // 4.2: the static widget cards (timer, calculator, daily) are kept and put back each time
  const lay = $('w2Lay') || root, fx = $('w2Fx') || root; root.innerHTML = ''; if (lay !== root) lay.innerHTML = ''; if (fx !== root) fx.innerHTML = ''; W2S = [];
  const head = w2El('div', 'page-heading', `<div><h2>${t('tabWidgets')}</h2><p>${w2('hdrSub')}</p></div>`); root.append(head);
  wdBuild(root);   // Release 1.1: designs of the widgets + the look sliders
  if (pre) pre.querySelectorAll(':scope > .layout-card').forEach(x => { x.classList.add('w2-static'); root.append(x); });   // timer, calculator, daily first
  // % widget
  let c = w2Card(w2('pctT'), w2('pctSub')); w2Inst(c, 'pct');
  const pb = w2El('div', 'w2-box'); c.append(pb); const P = state.pct;
  w2Seg(pb, w2('stl'), [w2('stBars'), w2('stRing'), w2('stBig')], () => P.st, v => P.st = v);
  w2Sw(pb, w2('bLap'), w2('bLapS'), () => state.pct.lap, v => state.pct.lap = v);
  w2Sw(pb, w2('bDev'), w2('bDevS2'), () => state.pct.dev, v => state.pct.dev = v);
  const dl = w2El('div', 'w2-devs'); pb.append(dl);   // 4.9: every Bluetooth device the PC is connected to (with or without a level); switch off the ones you do not want
  const rf = w2El('button', 'w2-devref', ''); rf.type = 'button'; pb.append(rf);
  pb.append(w2El('small', 'w2-devnote keep', w2('bDevHelp')));
  rf.onclick = () => { PB.busy = true; PB.scan = false; PB.t = 0; dl._s = ''; dRender(); pbPoll(true); setTimeout(() => pbPoll(true), 9000); };
  const dRender = () => {
    const known = PB.dev.map(d => d.n), gone = state.pct.ex.filter(n => !known.includes(n));
    const sig = PB.dev.map(d => d.n + ':' + d.p).join('~') + '|' + gone.join('~') + state.uiLang + PB.scan + PB.busy;
    rf.textContent = PB.busy ? w2('bRefing') : w2('bRef'); rf.disabled = !!PB.busy; rf.style.display = HOST ? '' : 'none';
    if (dl._s === sig) return; dl._s = sig; dl.innerHTML = '';
    if (!PB.dev.length && !gone.length) { dl.append(w2El('small', 'w2-devnone', PB.scan ? w2('hNoDev') : (HOST ? w2('hScan') : w2('hNoHost')))); return; }
    const row = (n, sub, dim) => {
      const r = w2El('div', 'switch-row' + (dim ? ' w2-dim' : '')); r.innerHTML = `<div class="switch-text"><b>${pbIcon(n)} ${w2Esc(n)}</b><small>${sub}</small></div>`;
      const sw = w2El('button', 'switch', '<i></i>'); sw.type = 'button'; sw.setAttribute('role', 'switch'); const on = () => !state.pct.ex.includes(n);
      const paint = () => { sw.classList.toggle('on', on()); sw.setAttribute('aria-checked', String(on())); }; paint();
      sw.onclick = () => { const x = state.pct.ex, i = x.indexOf(n); if (i >= 0) x.splice(i, 1); else x.push(n); paint(); save(); pctSig = ''; pctTick(); dl._s = ''; };
      r.append(sw); dl.append(r);
    };
    PB.dev.slice().sort((a, b) => (b.p >= 0) - (a.p >= 0)).forEach(d => row(d.n, d.p >= 0 ? d.p + '%' : w2('bNoLvl'), d.p < 0));
    gone.forEach(n => row(n, w2('bOffl'), true));
  };
  PB.ui = dRender; dRender();
  root.append(c);
  // music widget
  c = w2Card(w2('mwT'), w2('mwSub')); w2Inst(c, 'musicw'); const M = state.mw, mb = w2El('div', 'w2-box'); c.append(mb);
  w2Sw(mb, w2('eq'), HOST || window.wallpaperRegisterAudioListener ? '' : w2('noHost'), () => M.eq, v => M.eq = v);
  w2Seg(mb, w2('eqSt'), [w2('eqBars'), w2('eqMir'), w2('eqDots')], () => M.st, v => M.st = v);
  w2Sw(mb, w2('ctl'), w2('ctlS'), () => M.ctl, v => M.ctl = v);
  w2Sw(mb, w2('artWeb'), w2('artWebS'), () => M.web, v => M.web = v); w2Sw(mb, w2('art'), '', () => M.art, v => M.art = v); w2Sw(mb, w2('lvl'), '', () => M.lvl, v => M.lvl = v);
  root.append(c);
  // weather widget (Release 1.3)
  {
    const T = k => (typeof wt === 'function') ? wt(k) : k, wst = () => state.weather || {};
    c = w2Card(T('wtTitle'), T('wtAddSub'));
    w2Inst(c, 'weather');
    const wb = w2El('div', 'w2-box'); c.append(wb);
    const fld = 'min-width:0;padding:6px 8px;font-size:12px;background:rgba(var(--t),.07);border:1px solid rgba(var(--t),.16);border-radius:4px;color:inherit';
    w2Seg(wb, state.uiLang === 'UA' ? 'Одиниці' : 'Units', ['°C', '°F'], () => wst().unit === 'F' ? 1 : 0,
      v => { state.weather.unit = v ? 'F' : 'C'; if (window.wtRender) wtRender(); });
    // where: search a city (the guess by IP is often wrong)
    const nowLine = w2El('p', '', ''); nowLine.style.cssText = 'font-size:12px;margin:10px 0 6px';
    const paintNow = () => {
      const w = wst(), place = w.city || (w.lat !== null && w.lat !== undefined ? w.lat.toFixed(3) + ', ' + w.lon.toFixed(3) : '…');
      nowLine.textContent = T('wtNow') + ' ' + place + ((w.auto && w.lat !== null) ? ' (' + T('wtNowAuto') + ')' : '');
    };
    W2S.push(paintNow);
    const latIn = w2El('input'), lonIn = w2El('input');
    const fillCoords = () => { const w = wst(); latIn.value = (w.lat !== null && w.lat !== undefined) ? w.lat : ''; lonIn.value = (w.lon !== null && w.lon !== undefined) ? w.lon : ''; };
    const input = w2El('input'); input.type = 'text'; input.maxLength = 60; input.placeholder = T('wtSearchPh'); input.style.cssText = 'flex:1;' + fld;
    const findBtn = w2El('button', 'w2-devref', T('wtSearchBtn')); findBtn.type = 'button'; findBtn.style.marginTop = '0';
    const srow = w2El('div', ''); srow.style.cssText = 'display:flex;gap:6px;align-items:center'; srow.append(input, findBtn);
    const res = w2El('div', ''); res.style.cssText = 'display:flex;flex-direction:column;gap:4px;margin-top:6px;font-size:12px';
    let sq = 0;
    const doSearch = () => {
      const q = input.value.trim(); if (q.length < 2) return;
      const my = ++sq; res.textContent = T('wtSearching');
      (window.wtSearch ? wtSearch(q) : Promise.resolve([])).then(list => {
        if (my !== sq) return;
        res.textContent = '';
        if (!list.length) { res.textContent = T('wtNoResults'); return; }
        list.forEach(r => {
          const rb = w2El('button', 'w2-devref', w2Esc(r.name) + (r.region ? ' <small style="opacity:.55">· ' + w2Esc(r.region) + '</small>' : '')); rb.type = 'button';
          rb.style.cssText = 'text-align:left;margin-top:0';
          rb.onclick = () => { wtPick(r); res.textContent = ''; input.value = ''; fillCoords(); paintNow(); };
          res.append(rb);
        });
      }).catch(() => { if (my === sq) res.textContent = T('wtSearchErr'); });
    };
    findBtn.onclick = doSearch;
    input.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); doSearch(); } };
    const hint = w2El('p', '', T('wtCityHint')); hint.style.cssText = 'font-size:11px;opacity:.5;margin:6px 0 0;line-height:1.5';
    wb.append(nowLine, srow, res, hint);
    // manual coordinates
    const coordBox = w2El('div', 'w2-box'); coordBox.style.marginTop = '10px';
    const coordLbl = w2El('p', '', T('wtLatLon')); coordLbl.style.cssText = 'font-size:11px;opacity:.5;margin:0 0 4px';
    coordBox.append(coordLbl);
    const coordRow = w2El('div', ''); coordRow.style.cssText = 'display:flex;gap:6px;align-items:center';
    latIn.type = 'number'; latIn.step = '0.0001'; latIn.placeholder = T('wtLat'); latIn.style.cssText = 'flex:1;' + fld;
    lonIn.type = 'number'; lonIn.step = '0.0001'; lonIn.placeholder = T('wtLon'); lonIn.style.cssText = 'flex:1;' + fld;
    fillCoords();
    const applyBtn = w2El('button', 'w2-devref', T('wtApply')); applyBtn.type = 'button';
    applyBtn.onclick = () => {
      const la = parseFloat(latIn.value), lo = parseFloat(lonIn.value);
      if (isFinite(la) && isFinite(lo)) { if (window.wtSetLatLon) wtSetLatLon(la, lo); }
      else { if (window.wtResetAuto) wtResetAuto(); fillCoords(); }
      paintNow();
    };
    const resetBtn = w2El('button', 'w2-devref', T('wtReset')); resetBtn.type = 'button';
    resetBtn.style.marginLeft = '4px';
    resetBtn.onclick = () => { if (window.wtResetAuto) wtResetAuto(); latIn.value = ''; lonIn.value = ''; paintNow(); };
    coordRow.append(latIn, lonIn, applyBtn, resetBtn);
    coordBox.append(coordRow);
    c.append(coordBox);
    // part 32: look of the tile (compact, forecast days, details) + order / visibility of the components + reset
    const lk = w2El('div', 'w2-box'); lk.style.marginTop = '10px'; lk.append(w2El('div', 'card-title sp', T('wtLookT')));
    const wrender = () => { if (window.wtRender) wtRender(); };
    w2Sw(lk, T('wtCompact'), T('wtCompactS'), () => wst().cmp ? 1 : 0, v => { state.weather.cmp = !!v; wrender(); });
    w2Seg(lk, T('wtDaysN'), ['1', '2', '3', '4', '5'], () => wst().nd - 1, v => { state.weather.nd = v + 1; wrender(); });
    w2Sw(lk, T('wtShowFeels'), '', () => wst().fl ? 1 : 0, v => { state.weather.fl = !!v; wrender(); });
    w2Sw(lk, T('wtShowHum'), '', () => wst().hu ? 1 : 0, v => { state.weather.hu = !!v; wrender(); });
    w2Sw(lk, T('wtShowWind'), '', () => wst().wi ? 1 : 0, v => { state.weather.wi = !!v; wrender(); });
    c.append(lk);
    root.append(c);
  }
  // mediaHub widget (Release 1.4 Part 15: Dedicated Desktop Music & Video Wallpaper Controller)
  c = w2Card(state.uiLang === 'UA' ? '// МЕДІА-ХАБ' : '// MEDIA HUB', state.uiLang === 'UA' ? 'Окремий віджет для перемикання між плейлистом музики та відео-шпалерами в один клік.' : 'Control music playlist & video wallpaper playlists right from the desktop.');
  w2Inst(c, 'mediaHub');
  const hb = w2El('div', 'w2-box'); c.append(hb);
  w2Sw(hb, state.uiLang === 'UA' ? 'Показувати кнопку перемикання' : 'Show quick toggle', state.uiLang === 'UA' ? 'Кнопка перемикання режиму 🎵/🎬 прямо на віджеті' : 'Mode toggle button directly on the widget', () => (state.mediaHub && state.mediaHub.btn !== false) ? 1 : 0, v => { if (!state.mediaHub) state.mediaHub = {}; state.mediaHub.btn = !!v; if (window.ydRenderMediaHub) ydRenderMediaHub(); });
  root.append(c);
  if (window.sqCards) try { sqCards(root); } catch (e) {}   // 2.0: the small square widgets (sq2.js)
  // old panels (same install / remove / size)
  c = w2Card(w2('oldT'), w2('oldSub')); c.classList.add('w2-oldhdr'); root.append(c);
  [['progressPanel', 'oP'], ['sysPanel', 'oS'], ['notesPanel', 'oN'], ['aiPanel', 'oA'], ['mediaPanel', 'oM']].filter(x => chipKeys.includes(x[0])).forEach(([k, d]) => {
    const oc = w2Card(t(chipNames[k]), w2(d)); w2Inst(oc, k);
    const ob = w2El('div', 'w2-box'); oc.append(ob);
    if (k !== 'aiPanel') w2Size(ob, w2('size'), () => state.panelSizes[k] ?? 2, v => { state.panelSizes[k] = v; if (typeof applySizes === 'function') applySizes(); });
    if (k === 'notesPanel') {
      w2Range(ob, t('noteFontLabel'), 10, 44, 1, () => state.wl.nfs || 16, v => { state.wl.nfs = v; }, v => v + 'px');
      const hint = w2El('p', '', t('noteFontHint')); hint.style.cssText = 'font-size:11px;opacity:.5;margin:6px 0 0;line-height:1.5'; ob.append(hint);
    }
    root.append(oc);
  });
  // free moving
  c = w2Card(w2('fmT'), w2('fmSub')); const F = state.fm;
  w2Sw(c, w2('fmOn'), w2('fmOnS'), () => F.on, v => F.on = v); w2Sw(c, w2('fmSh'), w2('fmShS'), () => F.shift, v => F.shift = v);
  w2Seg(c, w2('fmCell'), [w2i('fmCells', 0), w2i('fmCells', 1), w2i('fmCells', 2), w2i('fmCells', 3)], () => [24, 32, 48, 64].indexOf(F.cell), v => F.cell = [24, 32, 48, 64][v]);
  { const hb = $('hkFmBox'); if (hb) { hb.innerHTML = ''; c.classList.add('hk-fmcard'); hb.append(c); } else lay.append(c); }   // 1.3.49: free dragging + Shift = grid live in the separate HOTKEYS window (hkwin.js)
  // 4.1: cursor + click effects (cursorfx.js)
  c = w2Card(w2('cxT'), w2('cxSub'));
  w2Seg(c, w2('cxCur'), [0, 1, 2, 3, 4, 5, 6].map(i => w2i('cxCurs', i)), () => state.cx.cur, v => { state.cx.cur = v; if (window.cfxApply) cfxApply(); });
  w2Seg(c, w2('cxClk'), [0, 1, 2, 3, 4, 5].map(i => w2i('cxClks', i)), () => state.cx.clk, v => { state.cx.clk = v; });
  w2Seg(c, w2('cxCol'), [0, 1, 2, 3].map(i => w2i('cxCols', i)), () => state.cx.col, v => { state.cx.col = v; });
  const cxr = w2El('label', 'ex-field'); cxr.append(w2El('span', '', w2('cxHex'))); const cxi = w2El('input'); cxi.type = 'color'; cxi.oninput = () => { state.cx.hex = cxi.value; state.cx.col = 3; save(); W2S.forEach(f => f()); }; cxr.append(cxi); c.append(cxr); W2S.push(() => { cxi.value = state.cx.hex; });
  w2Range(c, w2('cxSz'), 50, 200, 10, () => state.cx.sz, v => state.cx.sz = v, v => v + '%');
  w2Range(c, w2('cxAm'), 30, 200, 10, () => state.cx.am, v => state.cx.am = v, v => v + '%');
  fx.append(c);
  // 4.1: own size of each widget (handles: wresize.js)
  c = w2Card(w2('wzT'), w2('wzSubW'));
  w2Sw(c, w2('wzOn'), w2('wzOnS'), () => state.wz.on, v => state.wz.on = v);
  const zb = w2El('button', 'wide-btn', w2('wzResetW')); zb.type = 'button'; zb.onclick = () => { state.wz.s = {}; w2Commit(); w2Build(); }; c.append(zb);
  if (window.wzEditor) window.wzEditor(c, w2Commit, 'w');   // 4.2: numbers + lock for every widget (the clocks have their own tab since Release 1.1)
  c.classList.add('w2-wide'); lay.append(c);
  // clocks
  const CK = $('w2Clk'); if (CK) { CK.innerHTML = ''; CK.append(w2El('div', 'page-heading', `<div><h2>${t('tabClock')}</h2><p>${t('clockSub')}</p></div>`)); }
  if (CK && window.ckBuildTab) ckBuildTab(CK);   // 1.4: two independent clock widgets (clocks.js)
  W2S.forEach(f => f());
  if (window.edEnhance) window.edEnhance();   // ui2.js: collapsible cards with ON / OFF in the widget list
}

/* ---------- free dragging (no edit mode); Shift = grid ---------- */
const FM = {d: null, shift: false, ev: null, swallow: false};
const FM_SKIP = 'button,input,textarea,select,a,label,.dw-row,.dw-mark,.sp-hub,.cl-keys,[contenteditable="true"],.sp-popup,#wgRz';
function fmGrid(on) { const g = $('gridOverlay'); if (!g) return; if (on) g.style.setProperty('--cell', gridStep() + 'px'); g.style.opacity = on ? 1 : ''; }
function fmMove(e) {
  const d = FM.d; if (!d) return; const grid = FM.shift && state.fm.shift;
  const c = computeShift(d.rect, e.clientX - d.sx, e.clientY - d.sy, grid ? 'grid' : 'free');
  setOffset(d.key, d.base[0] + c.dx / innerWidth * 100, d.base[1] + c.dy / innerHeight * 100);
  fmGrid(grid); $('guideV').style.opacity = c.gv ? 1 : 0; $('guideH').style.opacity = c.gh ? 1 : 0;
}
function fmEnd(cancel) {
  const d = FM.d; if (!d) return; FM.d = null;
  if (d.on) { try { d.el.releasePointerCapture(d.id); } catch (_) {} document.body.classList.remove('fm-drag'); fmGrid(false); $('guideV').style.opacity = $('guideH').style.opacity = 0; save(); FM.swallow = true; setTimeout(() => { FM.swallow = false; }, 60); }
}
document.addEventListener('pointerdown', e => {
  if (!state.fm.on || moveMode || SECONDARY || editorOpen || e.button !== 0 || document.body.classList.contains('sheet-open')) return;
  const el = e.target.closest && e.target.closest('.moveable'); if (!el) return;
  const key = el.dataset.key; if (!key || key === 'bottomGrid' || state.hidden[key] || !state.offsets[key]) return;
  if (window.wzLocked && wzLocked(key)) return;   // 4.2: locked widget
  if (e.target.closest(FM_SKIP)) return;
  const nd = e.target.closest('.note-display');   // Release 1.1: the note scrolls: its scrollbar (and a finger swipe on a long note) scrolls, it does not drag the widget
  if (nd && nd.scrollHeight > nd.clientHeight + 1) { const r = nd.getBoundingClientRect(); if (e.pointerType !== 'mouse' || e.clientX > r.left + nd.clientWidth) return; }
  FM.shift = e.shiftKey; FM.d = {key, id: e.pointerId, sx: e.clientX, sy: e.clientY, base: state.offsets[key].slice(), rect: el.getBoundingClientRect(), on: false, el};
}, true);
document.addEventListener('pointermove', e => {
  const d = FM.d; if (!d || e.pointerId !== d.id) return; FM.ev = e; FM.shift = e.shiftKey;
  if (!d.on) { if (Math.hypot(e.clientX - d.sx, e.clientY - d.sy) < 6) return; d.on = true; document.body.classList.add('fm-drag'); try { d.el.setPointerCapture(d.id); } catch (_) {} try { getSelection().removeAllRanges(); } catch (_) {} }
  fmMove(e); e.preventDefault();
}, true);
document.addEventListener('pointerup', e => { if (FM.d && e.pointerId === FM.d.id) fmEnd(false); }, true);
document.addEventListener('pointercancel', e => { if (FM.d && e.pointerId === FM.d.id) fmEnd(true); }, true);
document.addEventListener('click', e => { if (FM.swallow) { e.stopPropagation(); e.preventDefault(); } }, true);
['keydown', 'keyup'].forEach(ev => document.addEventListener(ev, e => { if (e.key !== 'Shift') return; FM.shift = ev === 'keydown'; if (FM.d && FM.d.on && FM.ev) fmMove(FM.ev); }, true));
window.addEventListener('blur', () => { if (FM.d) fmEnd(true); });

/* part 24c: Shift / Ctrl / Alt WITHOUT keyboard focus. When the wallpaper sits behind the icons it never gets key events, so the host says which modifier keys are held (/__mods, GetAsyncKeyState).
   It is asked only while something needs it: a widget is being dragged, or the mouse moved over the page a moment ago. window.ydMods = {shift, ctrl, alt}. */
window.ydMods = {shift: false, ctrl: false, alt: false};
(function ydModsInit() {
  if (!HOST || SECONDARY) return;
  let busy = false, awake = 0;
  const poll = () => {
    if (busy) return; busy = true;
    fetch('/__mods', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
      if (!j) return; const m = j.m | 0, nm = {shift: !!(m & 1), ctrl: !!(m & 2), alt: !!(m & 4)}, ch = nm.shift !== window.ydMods.shift || nm.ctrl !== window.ydMods.ctrl || nm.alt !== window.ydMods.alt;
      window.ydMods = nm;
      if (nm.shift !== FM.shift) { FM.shift = nm.shift; if (FM.d && FM.d.on && FM.ev) fmMove(FM.ev); }
      if (ch) { try { document.dispatchEvent(new CustomEvent('ydmods', {detail: nm})); } catch (_) {} }
    }).catch(() => {}).then(() => { busy = false; });
  };
  document.addEventListener('pointermove', () => { awake = performance.now() + 1500; }, true);
  document.addEventListener('pointerdown', () => { awake = performance.now() + 1500; poll(); }, true);
  setInterval(() => { if (document.hidden) return; if (FM.d || performance.now() < awake) poll(); }, 100);
})();

/* ---------- start ---------- */
(function w2Init() {
  const prev = window.aiOnTranslate; window.aiOnTranslate = () => { if (prev) prev(); pctSig = ''; w2Build(); pctTick(); };
  mwBuild(); pctBuild(); w2Build(); w2Apply(); mwLoop(); applyTranslations(); mdPoll(); pbPoll();
  setInterval(() => { if (document.hidden || document.documentElement.classList.contains('yd-paused')) return; pctTick(); mdPoll(); mwText(); const ap = $('clkAp'); if (ap && state.clk.h12) ap.textContent = new Date().getHours() < 12 ? 'AM' : 'PM'; }, 1000);
  window.w2Apply = w2Apply; addEventListener('resize', w2Apply);
})();

/* ---------- 4.0: drag the EDIT button with its hint ---------- */
(function euInit() {
  const box = $('edgeUi'); if (!box || SECONDARY) return;
  const place = () => {
    const E = state.eu, moved = E && E.x >= 0 && E.y >= 0, slide = box.classList.contains('eu-slide');
    box.classList.toggle('eu-moved', !!moved && !slide);
    if (slide) {   // 1.4 part 29: pinned to one edge (CSS), only the free axis follows the saved place (or the middle)
      const sd = E && E.s, w = box.offsetWidth, h = box.offsetHeight, cl = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
      box.style.left = box.style.top = '';
      if (sd === 'l' || sd === 'r' || !sd) box.style.top = Math.round(moved ? cl(E.y / 100 * innerHeight, 0, Math.max(0, innerHeight - h)) : Math.max(0, (innerHeight - h) / 2)) + 'px';
      else box.style.left = Math.round(moved ? cl(E.x / 100 * innerWidth, 0, Math.max(0, innerWidth - w)) : Math.max(0, (innerWidth - w) / 2)) + 'px';
      return;
    }
    if (!moved) { box.style.left = box.style.top = ''; return; }
    const r = box.getBoundingClientRect(), x = Math.min(Math.max(0, E.x / 100 * innerWidth), Math.max(0, innerWidth - r.width)), y = Math.min(Math.max(0, E.y / 100 * innerHeight), Math.max(0, innerHeight - r.height));
    box.style.left = x + 'px'; box.style.top = y + 'px';
  };
  let d = null, swallow = false;
  box.addEventListener('pointerdown', e => {
    if (e.button !== 0 || moveMode) return; const r = box.getBoundingClientRect();
    d = {id: e.pointerId, sx: e.clientX, sy: e.clientY, l: r.left, t: r.top, on: false};
  });
  document.addEventListener('pointermove', e => {
    if (!d || e.pointerId !== d.id) return;
    if (!d.on) { if (Math.hypot(e.clientX - d.sx, e.clientY - d.sy) < 6) return; d.on = true; box.classList.add('eu-drag'); }
    const r = box.getBoundingClientRect();
    state.eu = Object.assign({}, state.eu, {x: Math.min(98, Math.max(0, (d.l + e.clientX - d.sx) / innerWidth * 100)), y: Math.min(98, Math.max(0, (d.t + e.clientY - d.sy) / innerHeight * 100))});
    box.classList.add('eu-moved'); place(); e.preventDefault();
  });
  const end = e => {
    if (!d || e.pointerId !== d.id) return; const was = d.on; d = null; box.classList.remove('eu-drag');
    if (was) { save(); swallow = true; setTimeout(() => { swallow = false; }, 80); }
  };
  document.addEventListener('pointerup', end); document.addEventListener('pointercancel', end);
  box.addEventListener('click', e => { if (swallow) { e.stopPropagation(); e.preventDefault(); } }, true);
  box.addEventListener('dblclick', e => { if (e.target === box || e.target.closest('.host-hint')) { state.eu = Object.assign({}, state.eu, {x: -1, y: -1}); save(); place(); } });   // double-click on the hint = back to the default place
  addEventListener('resize', place); place();
  window.euPlace = place;
  /* 1.3.49: the panel can hide itself (state.eu.a, switch Edit -> System). Hidden = invisible and not clickable until the mouse moves onto its place
     (deskclick.js keeps that place as a hot zone, so the mouse reaches the page there even behind the icons). It hides again when the mouse leaves or rests 2.6 s. */
  let hideT = 0;
  const EU = () => state.eu || {};
  const isAuto = () => !!EU().a;
  const isSlide = () => isAuto() && EU().m !== 0;
  const sideOf = () => ['r', 'l', 't', 'b'].includes(EU().s) ? EU().s : 'r';
  const hide = () => { clearTimeout(hideT); box.classList.remove('eu-show'); };
  const L = (u, e) => (state.uiLang === 'EN' ? e : u);
  /* where the panel stands when it is OUT (final place, not the one in the middle of the slide) and the strip at the screen edge that wakes it */
  const outRect = () => {
    const w = box.offsetWidth, h = box.offsetHeight, s = sideOf(), tp = parseFloat(box.style.top) || 0, lf = parseFloat(box.style.left) || 0;
    return s === 'r' ? {l: innerWidth - w, t: tp, w, h} : s === 'l' ? {l: 0, t: tp, w, h} : s === 't' ? {l: lf, t: 0, w, h} : {l: lf, t: innerHeight - h, w, h};
  };
  const zoneRect = () => {
    const o = outRect(), z = Math.max(4, Math.min(60, +EU().z || 14)), s = sideOf(), m = 10;
    return s === 'r' ? {l: innerWidth - z, t: o.t - m, w: z, h: o.h + 2 * m} : s === 'l' ? {l: 0, t: o.t - m, w: z, h: o.h + 2 * m} : s === 't' ? {l: o.l - m, t: 0, w: o.w + 2 * m, h: z} : {l: o.l - m, t: innerHeight - z, w: o.w + 2 * m, h: z};
  };
  window.euZoneRect = () => (isSlide() && !box.classList.contains('eu-show')) ? zoneRect() : null;   // deskclick.js: the strip stays a hot zone while the panel is hidden
  const hit = (r, e, m) => e.clientX >= r.l - m && e.clientX <= r.l + r.w + m && e.clientY >= r.t - m && e.clientY <= r.t + r.h + m;
  let optsLang = '', lastSig = '';
  const setE = o => { state.eu = Object.assign({}, state.eu, o); save(); paint(); };
  function buildOpts() {   // the settings of the sliding panel, under the switch (System tab)
    const row = document.querySelector('.eu-row'); if (!row) return;
    let o = $('euOpts'); if (!o) { o = document.createElement('div'); o.id = 'euOpts'; o.className = 'eu-opts'; row.after(o); }
    if (optsLang === state.uiLang && o.firstChild) return; optsLang = state.uiLang; o.innerHTML = '';
    const mkEl = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
    const seg = (id, label, items, cur) => { const f = mkEl('div', 'ex-field'); f.append(mkEl('span', '', label)); const g = mkEl('div', 'seg eu-seg'); items.forEach(it => { const b = mkEl('button', 'mini-btn', it[1]); b.type = 'button'; b.dataset.k = it[0]; b.onclick = () => setE({[id]: it[2]}); g.append(b); }); f.append(g); f._g = g; return f; };
    const sl = (id, label, lo, hi, step, fmt) => { const f = mkEl('label', 'ex-field'), t = mkEl('span'), v = mkEl('span', 'eu-v'), r = mkEl('input', 'tw-range'); r.type = 'range'; r.min = lo; r.max = hi; r.step = step; t.append(label + ' · ', v); const show = x => { v.textContent = fmt(x); }; r.oninput = () => { state.eu = Object.assign({}, state.eu, {[id]: +r.value}); show(+r.value); }; r.onchange = () => { save(); paint(); }; f.append(t, r); f._r = r; f._show = show; return f; };
    const f1 = seg('m', L('Як з’являється', 'How it appears'), [['0', L('Тихо проявляється', 'Fades in'), 0], ['1', L('Висувається з краю', 'Slides out'), 1]]);
    const f2 = seg('s', L('З якого краю екрана', 'From which screen edge'), [['r', L('Праворуч', 'Right'), 'r'], ['l', L('Ліворуч', 'Left'), 'l'], ['t', L('Згори', 'Top'), 't'], ['b', L('Знизу', 'Bottom'), 'b']]);
    const f3 = sl('d', L('Ховається через', 'Hides after'), 5, 100, 1, x => (x / 10).toFixed(1) + ' ' + L('с', 's'));
    const f4 = sl('z', L('Ширина смужки біля краю', 'Width of the strip at the edge'), 4, 60, 1, x => x + ' px');
    const hint = mkEl('p', 'ex-hint', L('Підведи курсор до краю екрана (як до верху в повноекранному режимі браузера): панель висунеться. Вона ховається, коли курсор іде геть або стоїть на місці. Перетягни панель мишею, щоб змінити її місце вздовж краю.', 'Move the cursor to the screen edge (like to the top in a fullscreen browser): the panel slides out. It hides when the cursor leaves or rests. Drag the panel to change its place along the edge.'));
    o.append(f1, f2, f3, f4, hint); o._f = [f1, f2, f3, f4];
  }
  function syncOpts() {
    const o = $('euOpts'); if (!o || !o._f) return; const E = EU();
    o.classList.toggle('off', !isAuto());
    o._f[0]._g.querySelectorAll('button').forEach(b => b.classList.toggle('active', (E.m === 0 ? '0' : '1') === b.dataset.k));
    o._f[1]._g.querySelectorAll('button').forEach(b => b.classList.toggle('active', sideOf() === b.dataset.k));
    o._f[1].style.display = E.m === 0 ? 'none' : '';
    o._f[3].style.display = E.m === 0 ? 'none' : '';
    [[2, 'd', 26], [3, 'z', 14]].forEach(x => { const f = o._f[x[0]], v = E[x[1]] == null ? x[2] : E[x[1]]; if (document.activeElement !== f._r) f._r.value = v; f._show(+f._r.value); });
  }
  const paint = () => {
    const sl = isSlide(), sd = sideOf(), sig = [isAuto(), sl, sd].join();
    box.classList.toggle('eu-auto', isAuto()); box.classList.toggle('eu-slide', sl);
    ['r', 'l', 't', 'b'].forEach(k => box.classList.toggle('eu-s-' + k, sl && sd === k));
    if (!isAuto()) hide();
    const sw = $('euAuto'); if (sw) { sw.classList.toggle('on', isAuto()); sw.setAttribute('aria-checked', String(isAuto())); }
    buildOpts(); syncOpts();
    if (sig !== lastSig || sl) { lastSig = sig; place(); }
    if (window.ydDesk && ydDesk.refresh) ydDesk.refresh();
  };
  const awake = e => {
    if (!isAuto() || moveMode) return;
    let inside;
    if (isSlide()) inside = hit(zoneRect(), e, 0) || (box.classList.contains('eu-show') && hit(outRect(), e, 10));   // the strip at the edge, and (once it is out) the panel itself
    else { const r = box.getBoundingClientRect(), m = 6; inside = e.clientX >= r.left - m && e.clientX <= r.right + m && e.clientY >= r.top - m && e.clientY <= r.bottom + m; }
    if (inside) { box.classList.add('eu-show'); clearTimeout(hideT); hideT = setTimeout(hide, Math.max(500, Math.min(10000, (EU().d || 26) * 100))); if (window.ydDesk && ydDesk.refresh) ydDesk.refresh(); }
    else if (box.classList.contains('eu-show') && !box.classList.contains('eu-drag')) hide();
  };
  document.addEventListener('pointermove', awake, true); document.addEventListener('pointerdown', awake, true);
  { const sw = $('euAuto'); if (sw) sw.onclick = () => { state.eu = Object.assign({}, state.eu, {a: isAuto() ? 0 : 1}); save(); paint(); }; }
  addEventListener('resize', () => { if (isSlide()) place(); });
  window.euPaint = paint; setInterval(paint, 3000);   // the state can be replaced from outside (restore, undo)
  paint();
})();
