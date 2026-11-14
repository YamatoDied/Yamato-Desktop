/* ui4.js - Release 1.1 part 20 (loaded after ui3.js): the tab Edit -> DESK & MOUSE (СТІЛ І МИША)
   Everything about "Edit does not take the whole screen" and about the mouse over the desktop in one visible place:
   - what the Edit mode does now (status line) + 3 one-tap presets
   - the old switches of Edit -> System (moved here, same ids, same behaviour)
   - click shield: clocks / brand text / labels also catch the mouse + a safety margin around every widget (0-40 px)
   - wheel: channel AUTO / PAGE / WINDOW and a test field that shows whether the wheel arrives
   - Edit hotkey (Ctrl+Alt+E) opens the FULLSCREEN Edit (switch, on by default)
   - icons / folders lying on a widget keep their click (switch, on by default) + how many desktop icons the host found
   - shortcut to the size / look of the Edit window (tab РЕДАКТОР) and a reset button
   Saved in state.dsk (shield, pad, wmode next to click, embed, all, fx, tmode). The wheel channel needs the rebuilt exe (Build.bat). */
(function () {
  'use strict';
  const root = document.getElementById('dkRoot');
  const OV = document.getElementById('editorOverlay');
  if (!root || !OV) return;
  const $ = id => document.getElementById(id);
  const lang = () => (typeof state !== 'undefined' && state && state.uiLang === 'EN') ? 1 : 0;
  const S = {
    tab: ['СТІЛ І МИША', 'DESK & MOUSE'],
    head: ['СТІЛ І МИША', 'DESK & MOUSE'],
    sub: ['Редагування не на весь екран, миша над столом, колесо й захист віджетів від кліків по файлах.', 'Editing that does not take the whole screen, the mouse over the desktop, the wheel and the click shield for widgets.'],
    nowT: ['ЯК ЗАРАЗ ПРАЦЮЄ РЕДАГУВАННЯ', 'HOW EDITING WORKS NOW'],
    nowP: ['Швидкий вибір: одна кнопка ставить усі потрібні перемикачі одразу. Нижче кожен перемикач можна змінити окремо.', 'Quick choice: one button sets every needed switch at once. Below you can change each switch on its own.'],
    prA: ['НЕ НА ВЕСЬ ЕКРАН · ІКОНКИ СТОЛУ ДОСТУПНІ', 'NOT FULLSCREEN · DESKTOP ICONS REACHABLE'],
    prB: ['НЕ НА ВЕСЬ ЕКРАН · МИША НА ВЕСЬ ЕКРАН', 'NOT FULLSCREEN · MOUSE ON THE WHOLE SCREEN'],
    prC: ['НА ВЕСЬ ЕКРАН (як у старій версії)', 'FULLSCREEN (like the old version)'],
    nEmbed: ['Редагування: НЕ на весь екран. Шпалери лишаються під іконками, вікно редагування просто з’являється поверх столу.', 'Editing: NOT fullscreen. The wallpaper stays under the icons, the Edit window just appears over the desktop.'],
    nFull: ['Редагування: НА ВЕСЬ ЕКРАН, як у старій версії. На час редагування шпалери виходять з-під іконок.', 'Editing: FULLSCREEN, like the old version. While you edit, the wallpaper comes out from under the icons.'],
    nAll: ['Миша під час редагування: на весь екран (файли столу недоступні, поки відкрито Edit).', 'Mouse while editing: on the whole screen (desktop files are not reachable while Edit is open).'],
    nSome: ['Миша під час редагування: лише на віджетах і вікні редагування, решта столу працює як завжди.', 'Mouse while editing: only on widgets and the Edit window, the rest of the desktop works as usual.'],
    nClick: ['Віджети клікаються без Edit: так.', 'Widgets can be clicked without Edit: yes.'],
    nNoClick: ['Віджети клікаються без Edit: ні.', 'Widgets can be clicked without Edit: no.'],
    nShield: ['Захист від кліків по файлах під віджетами: увімкнено, запас ', 'Click shield against files under widgets: on, margin '],
    nNoShield: ['Захист від кліків по файлах під віджетами: вимкнено, запас ', 'Click shield against files under widgets: off, margin '],
    hfT: ['ГАРЯЧА КЛАВІША РЕДАГУВАННЯ (Ctrl+Alt+E)', 'EDIT HOTKEY (Ctrl+Alt+E)'],
    hfL: ['Гаряча клавіша відкриває повноекранне редагування', 'The hotkey opens the fullscreen Edit'],
    hfS: ['УВІМК: Ctrl+Alt+E виводить шпалери на весь екран, як у старій версії. ВИМК: вона відкриває вбудований режим (під іконками). Піктограма в треї та кнопка Edit завжди відкривають вбудований режим, якщо він увімкнений вище.', 'ON: Ctrl+Alt+E brings the wallpaper to the full screen like the old version. OFF: it opens the embedded mode (under the icons). The tray icon and the Edit button always open the embedded mode when it is on above.'],
    nHfOn: ['Ctrl+Alt+E відкриває: повноекранне редагування.', 'Ctrl+Alt+E opens: fullscreen editing.'],
    nHfOff: ['Ctrl+Alt+E відкриває: вбудований режим (як налаштовано вище).', 'Ctrl+Alt+E opens: the embedded mode (as set above).'],
    ipL: ['Іконки й папки мають пріоритет над віджетами', 'Icons and folders win over widgets'],
    ipS: ['Якщо файл чи папка лежить на віджеті, клік по ній відкриває / вибирає саме її, а не йде у віджет. Там, де під курсором немає іконки, віджет працює як завжди.', 'If a file or folder lies on a widget, a click on it opens / selects that item instead of going to the widget. Where no icon is under the cursor, the widget works as usual.'],
    icN: ['Іконок столу знайдено: ', 'Desktop icons found: '],
    icNo: [' (0: Explorer не віддав список, значки зі столу вимкнені або потрібен Build.bat)', ' (0: Explorer gave no list, the desktop icons are off, or Build.bat is needed)'],
    shT: ['ЗАХИСТ ВІДЖЕТІВ ВІД КЛІКІВ ПО ФАЙЛАХ', 'CLICK SHIELD FOR WIDGETS'],
    shP: ['Коли під віджетом лежить файл чи ярлик, клік по віджету не повинен його вибирати. Для цього сторінка каже системі, де саме її елементи.', 'When a file or shortcut lies under a widget, a click on the widget must not select it. For that the page tells the system where its elements are.'],
    shAll: ['Захищати й годинники та написи', 'Shield clocks and labels too'],
    shAllS: ['Цифровий і стрілковий годинник, напис бренду й вільні написи теж ловлять мишу. Раніше їх не було в списку, тому клік по них доходив до файла під ними.', 'The digital and analog clock, the brand text and free labels catch the mouse too. They were missing from the list before, so a click on them reached the file under them.'],
    padL: ['Запас навколо віджета', 'Margin around a widget'],
    padS: ['0 = точно по краю віджета, 4-8 px = комфортно, більше = надійно захищає краї, але файли біля віджета важче вибрати.', '0 = exactly the widget edge, 4-8 px = comfortable, more = protects the edges well, but files next to a widget are harder to pick.'],
    whT: ['КОЛЕСО МИШІ', 'MOUSE WHEEL'],
    whP: ['Колесо над віджетом і над вікном редагування передає хост програми. Іноді браузер приймає його лише одним із двох шляхів, тому тут можна вибрати шлях або залишити АВТО: тоді програма сама перемкнеться, якщо колесо не доходить.', 'The host passes the wheel over a widget and over the Edit window. The browser sometimes takes it only one of two ways, so here you can choose the way or leave AUTO: then the app switches by itself when the wheel does not arrive.'],
    whC: ['Шлях колеса', 'Wheel path'],
    whCS: ['АВТО: сторінка, потім вікно, потім ПРЯМО (хост сам тримає колесо, а сторінка прокручує). Якщо колесо не крутить, обери ПРЯМО.', 'AUTO: page, then window, then DIRECT (the host keeps the wheel and the page scrolls by itself). If the wheel does nothing, choose DIRECT.'],
    w0: ['АВТО', 'AUTO'], w1: ['СТОРІНКА', 'PAGE'], w2: ['ВІКНО', 'WINDOW'], w3: ['ПРЯМО', 'DIRECT'],
    moT: ['МИША НАД ШПАЛЕРАМИ', 'MOUSE OVER THE WALLPAPER'],
    moP: ['Коли шпалери лежать під іконками, мишу їм передає хост програми. На деяких збірках браузера передане повідомлення не доходить, і тоді шпалери не реагують ні на що, поки не на весь екран. АВТО це бачить і сам перемикається на шлях ЧЕРЕЗ ХОСТ; тут його можна задати вручну.', 'While the wallpaper sits under the icons, the host passes the mouse to it. On some browser builds the passed message never arrives, and the wallpaper then ignores everything unless it is fullscreen. AUTO notices that and switches to the THROUGH HOST way by itself; you can force it here.'],
    moC: ['Шлях миші', 'Mouse path'],
    moCS: ['АВТО: спершу повідомлення, потім ЧЕРЕЗ ХОСТ, якщо сторінка нічого не отримала. Якщо шпалери не реагують на курсор, обери ЧЕРЕЗ ХОСТ.', 'AUTO: messages first, then THROUGH HOST if the page got nothing. If the wallpaper does not react to the cursor, choose THROUGH HOST.'],
    m0: ['АВТО', 'AUTO'], m1: ['ПОВІДОМЛЕННЯ', 'MESSAGES'], m2: ['ЧЕРЕЗ ХОСТ', 'THROUGH HOST'],
    moSt: ['Шлях зараз: ', 'Path now: '], moMsg: ['повідомлення', 'messages'], moInj: ['через хост', 'through the host'],
    moSent: [' · хост передав: ', ' · the host passed: '], moGot: [' · сторінка отримала напряму: ', ' · the page got directly: '],
    testT: ['Тест колеса: крути колесо над цим полем', 'Wheel test: turn the wheel over this field'],
    testIn: ['↕ Крути колесо тут. Поле має прокручуватись, а лічильники нижче рости.', '↕ Turn the wheel here. The field should scroll and the counters below should grow.'],
    stBox: ['У полі: ', 'In the field: '],
    stPage: [' кроків · сторінка отримала всього: ', ' steps · the page got in total: '],
    stHost: [' · хост надіслав: ', ' · the host sent: '],
    stCh: [' · шлях: ', ' · path: '],
    stOld: [' · (хост без цієї функції: запусти Build.bat)', ' · (the host does not have this yet: run Build.bat)'],
    edT: ['ВІКНО РЕДАГУВАННЯ', 'EDIT WINDOW'],
    edP: ['Розмір, прозорість, розмиття й вигляд самого вікна редагування (щоб воно не закривало стіл) лежать на вкладці РЕДАКТОР.', 'The size, opacity, blur and look of the Edit window itself (so it does not cover the desktop) are on the tab EDITOR.'],
    edB: ['ВІДКРИТИ: РОЗМІР І ВИГЛЯД ВІКНА →', 'OPEN: WINDOW SIZE AND LOOK →'],
    rst: ['СКИНУТИ ВСЕ НА ЦІЙ ВКЛАДЦІ', 'RESET EVERYTHING ON THIS TAB'],
    host: ['Зміни шляху колеса потребують один раз запустити Build.bat.', 'Changing the wheel path needs Build.bat to be run once.']
  };
  const t = k => S[k][lang()];

  root.innerHTML =
    '<div class="layout-card move-card dk-card">' +
      '<div class="card-title sp" data-k="nowT"></div><p class="ex-hint" data-k="nowP"></p>' +
      '<div class="dk-stat" id="dkNow"></div>' +
      '<div class="dk-btns"><button id="dkPrA" class="wide-btn" type="button" data-k="prA"></button><button id="dkPrB" class="wide-btn" type="button" data-k="prB"></button><button id="dkPrC" class="wide-btn" type="button" data-k="prC"></button></div>' +
    '</div>' +
    '<div class="layout-card move-card dk-card">' +
      '<div class="card-title sp" data-k="hfT"></div>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="hfL"></b><small data-k="hfS"></small></div><button id="dkHf" class="switch" type="button" role="switch" aria-checked="true"><i></i></button></div>' +
    '</div>' +
    '<div class="layout-card move-card dk-card" id="dkMoved"></div>' +
    '<div class="layout-card move-card dk-card">' +
      '<div class="card-title sp" data-k="shT"></div><p class="ex-hint" data-k="shP"></p>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="ipL"></b><small data-k="ipS"></small></div><button id="dkIp" class="switch" type="button" role="switch" aria-checked="true"><i></i></button></div>' +
      '<div class="dk-stat" id="dkIc"></div>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="shAll"></b><small data-k="shAllS"></small></div><button id="dkShield" class="switch" type="button" role="switch" aria-checked="true"><i></i></button></div>' +
      '<label class="ex-field"><span><span data-k="padL"></span> &middot; <span id="dkPadV">4 px</span></span><input id="dkPad" class="tw-range" type="range" min="0" max="40" step="1" value="4"></label>' +
      '<p class="ex-hint" data-k="padS"></p>' +
    '</div>' +
    '<div class="layout-card move-card dk-card">' +
      '<div class="card-title sp" data-k="moT"></div><p class="ex-hint" data-k="moP"></p>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="moC"></b><small data-k="moCS"></small></div><div class="seg"><button id="dkM0" class="mini-btn" type="button" data-k="m0"></button><button id="dkM1" class="mini-btn" type="button" data-k="m1"></button><button id="dkM2" class="mini-btn" type="button" data-k="m2"></button></div></div>' +
      '<div class="dk-stat" id="dkMst"></div>' +
    '</div>' +
    '<div class="layout-card move-card dk-card">' +
      '<div class="card-title sp" data-k="whT"></div><p class="ex-hint" data-k="whP"></p>' +
      '<div class="switch-row"><div class="switch-text"><b data-k="whC"></b><small data-k="whCS"></small></div><div class="seg"><button id="dkW0" class="mini-btn" type="button" data-k="w0"></button><button id="dkW1" class="mini-btn" type="button" data-k="w1"></button><button id="dkW2" class="mini-btn" type="button" data-k="w2"></button><button id="dkW3" class="mini-btn" type="button" data-k="w3"></button></div></div>' +
      '<div class="dk-tl" data-k="testT"></div>' +
      '<div class="dk-wheel" id="dkBox"><div class="dk-wheel-in"><span data-k="testIn"></span></div></div>' +
      '<div class="dk-stat" id="dkWst"></div>' +
      '<p class="ex-hint" data-k="host"></p>' +
    '</div>' +
    '<div class="layout-card move-card dk-card">' +
      '<div class="card-title sp" data-k="edT"></div><p class="ex-hint" data-k="edP"></p>' +
      '<button id="dkEdw" class="wide-btn" type="button" data-k="edB"></button>' +
      '<button id="dkReset" class="wide-btn" type="button" data-k="rst"></button>' +
    '</div>';

  /* the four old switches + the typing choice of Edit -> System live here now (same ids, deskclick.js keeps driving them) */
  const blk = (document.getElementById('dskClick') || document).closest('.dsk-block') || document.querySelector('.dsk-block'), mv = $('dkMoved');   // 1.3.36: by the switch inside it, not "the first .dsk-block" (the Quick start block used to be moved here by mistake)
  if (blk && mv) mv.appendChild(blk);

  const D = () => window.ydDesk;
  const page = root.closest('.editor-page');
  const active = () => OV.classList.contains('open') && page && page.classList.contains('active');
  const DEF = {click: true, embed: true, all: true, fx: true, tmode: 'fwd', shield: true, pad: 4, wmode: 'auto', mmode: 'auto', ip: true, hf: true};
  const setMany = obj => { const d = D(); if (!d) return; Object.keys(obj).forEach(k => d.set(k, obj[k])); render(); };

  let lastLang = -1;
  function texts() {
    root.querySelectorAll('[data-k]').forEach(e => { const v = t(e.dataset.k); if (e.textContent !== v) e.textContent = v; });
    const tb = $('deskTab'); if (tb && tb.textContent !== t('tab')) tb.textContent = t('tab');
    const h = $('dkH'); if (h && h.textContent !== t('head')) h.textContent = t('head');
    const p = $('dkP'); if (p && p.textContent !== t('sub')) p.textContent = t('sub');
    lastLang = lang();
  }
  function render() {
    const d = D(); if (!d) return;
    const o = d.opts();
    $('dkNow').innerHTML = [o.embed ? t('nEmbed') : t('nFull'), o.embed ? (o.all ? t('nAll') : t('nSome')) : '', o.hf ? t('nHfOn') : t('nHfOff'), o.click ? t('nClick') : t('nNoClick'), (o.shield ? t('nShield') : t('nNoShield')) + o.pad + ' px']
      .filter(Boolean).map(s => '<div>' + s + '</div>').join('');
    const sh = $('dkShield'); sh.classList.toggle('on', o.shield); sh.setAttribute('aria-checked', String(o.shield));
    [['dkIp', o.ip], ['dkHf', o.hf]].forEach(a => { const b = $(a[0]); b.classList.toggle('on', a[1]); b.setAttribute('aria-checked', String(a[1])); });
    const pad = $('dkPad'); if (document.activeElement !== pad) pad.value = o.pad;
    $('dkPadV').textContent = o.pad + ' px';
    ['auto', 'page', 'top', 'inject'].forEach((m, i) => $('dkW' + i).classList.toggle('active', o.wmode === m));
    ['auto', 'page', 'inject'].forEach((m, i) => $('dkM' + i).classList.toggle('active', o.mmode === m));
  }

  $('dkPrA').onclick = () => setMany({embed: true, all: false});
  $('dkPrB').onclick = () => setMany({embed: true, all: true});
  $('dkPrC').onclick = () => setMany({embed: false});
  $('dkIp').onclick = () => { const d = D(); if (d) { d.set('ip', !d.opts().ip); render(); } };
  $('dkHf').onclick = () => { const d = D(); if (d) { d.set('hf', !d.opts().hf); render(); } };
  $('dkShield').onclick = () => { const d = D(); if (d) { d.set('shield', !d.opts().shield); render(); } };
  $('dkPad').addEventListener('input', e => { const d = D(); if (d) { d.set('pad', +e.target.value); render(); } });
  ['auto', 'page', 'top', 'inject'].forEach((m, i) => { $('dkW' + i).onclick = () => setMany({wmode: m}); });
  ['auto', 'page', 'inject'].forEach((m, i) => { $('dkM' + i).onclick = () => setMany({mmode: m}); });
  $('dkEdw').onclick = () => { const b = document.querySelector('.editor-tab[data-tab="edwin"]'); if (b) b.click(); };
  $('dkReset').onclick = () => setMany(DEF);

  /* wheel test: what the field itself got + what the host says it sent */
  let boxN = 0, hostInfo = null, hostOld = false, polling = false;
  $('dkBox').addEventListener('wheel', () => { boxN++; paintWheel(); }, {passive: true});
  function paintWheel() {
    const d = D(), seen = d ? d.wheelSeen() : 0;
    let s = t('stBox') + boxN + t('stPage') + seen;
    if (hostOld) s += t('stOld');
    else if (hostInfo) s += t('stHost') + hostInfo.wf + t('stCh') + (hostInfo.wt === 'inj' ? t('w3') : hostInfo.wt === 'top' ? t('w2') : t('w1'));
    $('dkWst').textContent = s;
    const ms = $('dkMst');
    if (ms) ms.textContent = hostOld ? t('stOld').replace(/^ · /, '') : hostInfo && hostInfo.mt ? t('moSt') + (hostInfo.mt === 'inj' ? t('moInj') : t('moMsg')) + t('moSent') + hostInfo.mf + t('moGot') + (d ? d.mouseSeen() : 0) : '';
    const ic = $('dkIc');
    if (ic) ic.textContent = hostOld ? t('stOld').replace(/^ · /, '') : (hostInfo && typeof hostInfo.ic === 'number') ? t('icN') + hostInfo.ic + (hostInfo.ic === 0 ? t('icNo') : '') : '';
  }
  function poll() {
    if (polling || hostOld) return; polling = true;
    fetch('/__deskopts', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => { if (r.status === 404) { hostOld = true; return null; } return r.json(); })
      .then(j => { if (j && typeof j.wf === 'number') hostInfo = j; else if (j) hostOld = true; paintWheel(); })
      .catch(() => {}).then(() => { polling = false; });
  }

  const prev = window.aiOnTranslate;
  window.aiOnTranslate = function () { if (prev) prev.apply(this, arguments); setTimeout(() => { texts(); render(); paintWheel(); }, 140); };
  const tb = $('deskTab'); if (tb) tb.addEventListener('click', () => setTimeout(() => { texts(); render(); poll(); }, 30));
  setInterval(() => { if (!active()) return; if (lastLang !== lang()) texts(); render(); poll(); paintWheel(); }, 1000);
  texts(); setTimeout(() => { render(); paintWheel(); }, 600);
})();
