'use strict';
/* lost.js - Release 1.3 part 51: the "LOST?" button in the editor head.
   Opens a panel inside the editor window with:
   1. "You are here": group > tab + one line about what lives on the tab,
   2. a search in plain words ("change clock colour", "it lags", "hide the control panel"): curated tasks with synonyms (UA / EN / RU slang)
      + an automatic index of EVERY card title and setting label of the editor (built when the panel opens, so new settings are found without any edit here),
   3. without a query: the most common questions and the MAP of all tabs (what is where).
   A click jumps to the tab, unfolds the card, scrolls to the row and flashes it. Nothing is saved except "the button was used once" (it stops pulsing). */
(function () {
  const OV = document.getElementById('editorOverlay'); if (!OV) return;
  const SHELL = OV.querySelector('.editor-shell'), HEAD = OV.querySelector('.editor-head .header-actions'), TABS = OV.querySelector('.editor-tabs');
  if (!SHELL || !HEAD || !TABS) return;
  const $ = id => document.getElementById(id);
  const li = () => (typeof state !== 'undefined' && state && state.uiLang === 'EN') ? 1 : 0;
  const el = (tag, cls, txt) => { const e = document.createElement(tag); if (cls) e.className = cls; if (txt != null) e.textContent = txt; return e; };

  /* ---------- texts [UA, EN] ---------- */
  const T = {
    btn: ['Загубився?', 'Lost?'], btnTip: ['Не знаєш, де що лежить? Натисни: підкажу й проведу до потрібного налаштування.', 'Cannot find a setting? Click: I will show where it is and take you there.'],
    title: ['Загубився?', 'Lost?'], sub: ['Напиши своїми словами, що хочеш зробити. Натисни на відповідь, і я відкрию потрібне місце.', 'Write in your own words what you want to do. Click an answer and I will open the right place.'],
    here: ['Ти зараз тут', 'You are here'], ph: ['Що хочеш зробити? Наприклад: змінити колір годинника, лагає, сховати бокову панель…', 'What do you want to do? For example: change clock colour, it lags, hide the control panel…'],
    common: ['Часті питання', 'Common questions'], map: ['Карта: що де лежить', 'Map: what is where'], res: ['Знайдено', 'Found'],
    none: ['Нічого не знайшов. Спробуй інше слово: колір, розмір, звук, шрифт, клавіша, лагає… Або глянь карту нижче.', 'Nothing found. Try another word: colour, size, sound, font, key, lag… Or look at the map below.'],
    go: ['Відкрити', 'Open'], close: ['Закрити', 'Close'], hint: ['↑ ↓ вибір · Enter відкрити · Esc закрити', '↑ ↓ choose · Enter open · Esc close'],
    here2: ['Ти на вкладці', 'You are on the tab'], ctx: ['Підказка: кнопка «Загубився?» завжди зверху. Пошук по налаштуваннях (лупа) шукає лише на відкритій вкладці.', 'Tip: the "Lost?" button is always at the top. The search (magnifier) only filters the open tab.']
  };
  const t = k => T[k][li()];

  /* what each tab is for [UA, EN] */
  const DESC = {
    home: ['Найголовніше: готові столи, свої шпалери, стиль віджетів, панель керування, швидкі перемикачі.', 'The essentials: ready desktops, own wallpapers, widget style, control panel, quick switches.'],
    music: ['Плеєр, медіа-хаб і плейлисти.', 'The player, the media hub and playlists.'],
    workshop: ['Створити свій віджет або взяти готовий шаблон.', 'Make your own widget or take a ready template.'],
    snow: ['Сніг, дощ та інша погода поверх шпалер.', 'Snow, rain and other weather over the wallpaper.'],
    layout: ['Куди поставити віджети й як їх пересувати та змінювати розмір.', 'Where the widgets sit and how to move and resize them.'],
    desk: ['Як шпалери поводяться з мишею, іконками й кліками, колесо миші, вікно редагування.', 'How the wallpaper behaves with the mouse, icons and clicks, the mouse wheel, the Edit window.'],
    hotkeys: ['Глобальні гарячі клавіші, миша й Shift під час перетягування, список усіх клавіш.', 'Global hotkeys, mouse and Shift while dragging, the list of every key.'],
    widgets: ['Увімкнути, налаштувати й оформити віджети: таймер, погода, плеєр, нотатки, система…', 'Turn on, set up and style the widgets: timer, weather, player, notes, system…'],
    clock: ['Годинники й дата: формат, шрифт, секунди, розмір.', 'Clocks and date: format, font, seconds, size.'],
    sound: ['Як шпалери реагують на музику: чутливість, спектр унизу.', 'How the wallpaper reacts to music: sensitivity, the spectrum at the bottom.'],
    edges: ['Світіння країв екрана під музику.', 'The glow of the screen edges to the music.'],
    effects: ['Ефекти за курсором і при кліку.', 'Effects that follow the cursor and appear on click.'],
    style: ['Шпалери, кольори, палітри, шаблони: головний вигляд робочого столу.', 'Wallpapers, colours, palettes, templates: the main look of the desktop.'],
    presets: ['Окремі столи для роботи, ігор і музики. Файл для друзів.', 'Separate desktops for work, games and music. A file for friends.'],
    auto: ['Автоматична зміна вигляду за часом доби або за таймером.', 'Automatic look change by time of day or by a timer.'],
    ai: ['ШІ: провайдер, ключ, модель, голос, поведінка.', 'AI: provider, key, model, voice, behaviour.'],
    chat: ['Чат із ШІ-помічником.', 'Chat with the AI assistant.'],
    perf: ['Лагає? Тут усе про швидкість: графіка, процесор, пам’ять, другий монітор.', 'Lags? Everything about speed: graphics, CPU, memory, the second monitor.'],
    system: ['Панель керування, автозапуск з Windows, GPU, майстер, оновлення, вихід.', 'Control panel, start with Windows, GPU, setup wizard, updates, quit.'],
    edwin: ['Вигляд самого вікна редагування: розмір, прозорість, тема.', 'Look of the Edit window itself: size, opacity, theme.'],
    about: ['Версія, автор, інформація про шпалери.', 'Version, author, info about the wallpaper.']
  };

  /* curated tasks: [question UA, question EN, extra keywords (UA / EN / RU), tab, find [UA, EN] (a card title or label to jump to) or null, sel (optional css selector for things outside the tabs)] */
  const TASKS = [
    ['Змінити колір / палітру шпалер', 'Change the colour / palette', 'колір кольору цвет палітра палитра тема акцент фон color colour palette theme accent', 'style', null],
    ['Змінити шпалери, фон, картинку або відео', 'Change the wallpaper, background, picture or video', 'шпалери обои фон картинка відео видео сцена анімація wallpaper background image video scene animation', 'style', null],
    ['Колір годинника й віджетів (береться з палітри)', 'Colour of the clock and widgets (comes from the palette)', 'колір годинника кольору цвет часов віджетів палітра акцент clock colour color widgets palette accent', 'style', null],
    ['Змінити вигляд годинника (секунди, 12 годин, шрифт)', 'Change the clock look (seconds, 12 hours, font)', 'годинник часы час секунди секунды цифри шрифт формат 12 clock time seconds font', 'clock', ['Цифровий: що показувати', 'Digital: what to show']],
    ['Змінити розмір годинника', 'Change the clock size', 'годинник часы розмір размер більше менше clock size bigger smaller', 'clock', ['Цифровий: розмір', 'Digital: size']],
    ['Увімкнути або вимкнути віджет', 'Turn a widget on or off', 'віджет виджет показати сховати увімкнути вимкнути widget show hide enable disable', 'widgets', null],
    ['Оформлення віджетів: скло, заокруглення, рамка', 'Widget look: glass, corners, border', 'скло розмиття заокруглення рамка прозорість размытие blur glass corners border opacity', 'widgets', ['Кути, скло й фон', 'Corners, glass']],
    ['Стиль віджетів як в iOS, Pixel або Nothing', 'Widget style like iOS, Pixel or Nothing', 'стиль айфон iphone ios піксель pixel material андроїд android nothing ніфінг крапки dot style', 'widgets', ['Стиль віджетів', 'Widget style']],
    ['Еквалайзер: більше басу, голосу або високих', 'Equalizer: more bass, vocal or treble', 'еквалайзер эквалайзер eq бас басс низькі високі голос звук гучність equalizer bass treble vocal loudness sound', 'sound', ['Еквалайзер', 'Equalizer']],
    ['Кольори й оформлення віджетів', 'Widget colours and finish', 'дизайн колір кольори оформлення віджет design colour color finish', 'widgets', ['Кольори й оформлення', 'Colours & finish']],
    ['Таймер: поставити час, звук сигналу', 'Timer: set the time, alarm sound', 'таймер хвилини секунди сигнал будильник timer minutes alarm', 'widgets', ['Таймер', 'Timer']],
    ['Погода: місто, одиниці, прогноз', 'Weather: city, units, forecast', 'погода прогноз місто температура градуси weather forecast city temperature', 'widgets', ['Погода', 'Weather']],
    ['Нотатки: розмір шрифту', 'Notes: font size', 'нотатки заметки шрифт розмір notes font size', 'widgets', ['Розмір шрифту нотаток', 'Note font size']],
    ['Плеєр і музика на віджеті', 'The player and music widget', 'плеєр плеер музика музыка трек обкладинка player music track cover', 'widgets', ['Музика', 'Music']],
    ['Перемістити віджет або змінити його розмір', 'Move a widget or change its size', 'перемістити перетягнути пересунути розмір вирівняти сітка move drag resize grid size', 'layout', null],
    ['Гарячі клавіші (змінити комбінацію)', 'Hotkeys (change a combination)', 'гарячі клавіші хоткей комбінація ctrl alt shift hotkey shortcut key combo', 'hotkeys', ['ГАРЯЧІ КЛАВІШІ', 'HOTKEYS']],
    ['Клавіша боса: швидко сховати все', 'Boss key: hide everything fast', 'бос сховати згорнути швидко boss hide minimize panic', 'hotkeys', ['Клавіша боса', 'Boss key']],
    ['Повноекранний режим', 'Fullscreen mode', 'повний екран fullscreen full screen режим', 'hotkeys', ['Повноекранний режим', 'Fullscreen mode']],
    ['Фоторежим (сховати віджети для скріншота)', 'Photo mode (hide widgets for a screenshot)', 'скріншот скриншот фото режим f8 сховати все screenshot photo hide', 'hotkeys', null, '#hkRef'],
    ['Усі інші клавіші (Ctrl+Z, Shift, стрілки)', 'All other keys (Ctrl+Z, Shift, arrows)', 'ctrl z скасувати відмінити стрілки shift undo redo arrows keys', 'hotkeys', ['ІНШІ КЛАВІШІ', 'ALL OTHER KEYS']],
    ['Скасувати останню зміну (Ctrl+Z)', 'Undo the last change (Ctrl+Z)', 'скасувати відмінити назад отменить undo redo ctrl z', 'hotkeys', null, '.undo-box'],
    ['Музика й шпалери: чутливість, спектр', 'Music and wallpaper: sensitivity, spectrum', 'музика звук спектр чутливість смужки візуалізація music sound spectrum sensitivity bars visualizer', 'sound', null],
    ['Світіння країв екрана', 'Glow of the screen edges', 'краї світіння край екрана підсвітка edges glow border light', 'edges', null],
    ['Ефекти за курсором і при кліку', 'Cursor and click effects', 'курсор миша клік ефект слід cursor mouse click effect trail', 'effects', null],
    ['Іконки на столі не клікаються / віджети заважають', 'Desktop icons do not click / widgets are in the way', 'іконки значки ярлики клік не натискається заважає icons shortcuts click blocked folders', 'desk', ['ЗАХИСТ ВІДЖЕТІВ', 'CLICK SHIELD']],
    ['Колесо миші не працює', 'The mouse wheel does not work', 'колесо миші скрол прокрутка wheel scroll mouse', 'desk', ['КОЛЕСО МИШІ', 'MOUSE WHEEL']],
    ['Запустити майстер початкового налаштування знову', 'Run the first-start wizard again', 'майстер швидкий старт початок знову wizard quick start setup again', 'system', ['ЗАПУСТИТИ ЗНОВУ', 'RUN AGAIN']],
    ['Лагає, гальмує, мало FPS', 'It lags, stutters, low FPS', 'лагає гальмує тормозить повільно фпс fps продуктивність швидкість ноутбук слабкий пк lag slow stutter performance', 'perf', null],
    ['Економія батареї на ноутбуці', 'Save battery on a laptop', 'батарея акумулятор ноутбук економія заряд battery laptop save power', 'perf', null],
    ['Другий монітор', 'The second monitor', 'другий монітор екран два монітори second monitor screen dual', 'perf', ['Полегшений режим другого монітора', 'second monitor']],
    ['Показати FPS на шпалерах', 'Show FPS on the wallpaper', 'фпс fps профайлер лічильник counter profiler', 'perf', ['Панель FPS', 'FPS panel']],
    ['Запускати разом із Windows (автозапуск)', 'Start with Windows (autostart)', 'автозапуск windows старт запуск разом autostart startup boot', 'system', ['Запускати разом із Windows', 'Start with Windows']],
    ['Оновити програму', 'Update the program', 'оновлення оновити апдейт версія update upgrade version', 'system', ['ОНОВЛЕННЯ', 'UPDATE']],
    ['Панель керування: док, рядок меню або край екрана', 'Control panel: dock, menu bar or screen edge', 'панель док рядок меню край кнопка edit сховати прибрати автоприховування бокова panel dock menu bar edge hide remove', 'system', null, '#pnSet'],
    ['Колір віджетів', 'Widget colours', 'колір віджетів градієнт два кольори скло widget colour gradient two glass', 'widgets', null, '.ydg-card'],
    ['Свої шпалери: фото, GIF, відео, YouTube', 'Own wallpapers: photo, GIF, video, YouTube', 'свої власні фото відео gif youtube файл завантажити own photo video file upload', 'style', ['Мої шпалери', 'My wallpapers']],
    ['Вийти з програми / перезапустити', 'Quit / restart the program', 'вийти вихід закрити перезапуск exit quit close restart', 'system', null],
    ['Зберегти поточний стіл як профіль', 'Save the current desktop as a profile', 'зберегти пресет слот шаблон збереження профіль save preset slot profile', 'presets', ['Профілі', 'Profiles']],
    ['Поділитися налаштуваннями з другом', 'Share settings with a friend', 'поділитися експорт імпорт файл share export import file yamato', 'presets', ['Стіл в одному файлі', 'The desktop in one file']],
    ['Автоматична зміна вигляду (вдень / вночі)', 'Automatic look change (day / night)', 'авто тема день ніч час доби розклад вночі auto theme day night schedule', 'auto', null],
    ['Випадковий стиль', 'Random style', 'випадковий рандом random стиль вигляд кубик', 'auto', ['ВИПАДКОВО ЗА РОЗКЛАДОМ', 'RANDOM']],
    ['ШІ: ключ, провайдер, модель', 'AI: key, provider, model', 'ші ии ai ключ api провайдер модель сервер gpt key provider model server', 'ai', ['ПРОВАЙДЕР', 'PROVIDER']],
    ['Голос і мікрофон для ШІ', 'Voice and microphone for the AI', 'голос мікрофон мікрофон мова voice microphone speech', 'ai', null],
    ['Поспілкуватись із ШІ', 'Chat with the AI', 'чат шi ші помічник написати chat assistant talk', 'chat', null],
    ['Змінити вигляд самого вікна налаштувань', 'Change the look of this settings window', 'вікно редактора налаштувань прозорість розмір тема window editor opacity size theme', 'edwin', null],
    ['Зробити меню більшим / меншим (A− A+)', 'Make the menu bigger / smaller (A− A+)', 'масштаб розмір меню шрифт а+ scale menu zoom size', 'about', null, '#uiScaleVal'],
    ['Змінити мову інтерфейсу (UA / EN)', 'Change the interface language (UA / EN)', 'мова язык language українська english англійська', 'about', null, '.language-switch'],
    ['Версія й інформація про програму', 'Version and info about the program', 'версія автор інфо про програму version author about info', 'about', null]
  ];

  /* ---------- text helpers ---------- */
  const norm = s => (s || '').toLowerCase().replace(/ё/g, 'е').replace(/ґ/g, 'г').replace(/[ʼ’'`´]/g, '').replace(/[^\p{L}\p{N}+]+/gu, ' ').trim();
  const stem = w => w.length >= 7 ? w.slice(0, -2) : w.length >= 4 ? w.slice(0, -1) : w;
  const clean = s => (s || '').replace(/\s+/g, ' ').replace(/\s*·\s*[^·]{0,12}$/, '').trim();
  const topCard = c => !(c.parentElement && c.parentElement.closest('.layout-card'));
  const isHost = () => document.body.classList.contains('host');

  /* tabs: group, name, button */
  function tabInfo() {
    const out = []; let g = '';
    [...TABS.children].forEach(ch => {
      if (ch.classList.contains('ed-tg')) { g = ch.textContent.trim(); return; }
      if (!ch.classList.contains('editor-tab')) return;
      if (getComputedStyle(ch).display === 'none') return;
      out.push({k: ch.dataset.tab, name: ch.textContent.replace(/\s+/g, ' ').trim(), g, btn: ch});
    });
    return out;
  }
  const curTab = () => { const b = TABS.querySelector('.editor-tab.active'); return b ? b.dataset.tab : ''; };

  /* ---------- the automatic index of every setting ---------- */
  let IDX = [];
  function buildIndex() {
    const tabs = tabInfo(), items = [];
    tabs.forEach(tb => {
      const pg = document.querySelector('.editor-page[data-page="' + tb.k + '"]'); if (!pg) return;
      const seen = new Set();
      [...pg.querySelectorAll('.layout-card')].filter(topCard).forEach(card => {
        if (card.classList.contains('host-only') && !isHost()) return;
        const tEl = card.firstElementChild, hasT = tEl && tEl.classList.contains('card-title');
        let title = '';
        if (hasT) { const c = tEl.cloneNode(true); c.querySelectorAll('.acc-pill,.acc-sp').forEach(x => x.remove()); title = clean(c.textContent); }
        const add = (txt, extra, target, kind) => {
          txt = clean(txt); if (!txt || txt.length < 2) return;
          const key = kind + '|' + txt; if (seen.has(key)) return; seen.add(key);
          items.push({tab: tb.k, tabName: tb.name, g: tb.g, card, cardTitle: title, text: txt, kind, target: target || card, hay: norm(txt + ' ' + (extra || '') + ' ' + title + ' ' + tb.name)});
        };
        if (title) add(title, (card.querySelector(':scope > p, :scope > .ex-hint') || {}).textContent, card, 'card');
        card.querySelectorAll('.switch-text').forEach(st => { const b = st.querySelector('b'); if (b) add(b.textContent, (st.querySelector('small') || {}).textContent, st.closest('.switch-row') || st, 'row'); });
        card.querySelectorAll('.ex-field').forEach(f => { const sp = f.querySelector(':scope > span') || f.querySelector('span'); if (sp) add(sp.textContent, '', f, 'row'); });
        card.querySelectorAll('.wide-btn, .mini-btn.primary').forEach(b => add((b.querySelector('b,strong') || b).childNodes[0] && !b.querySelector('b,strong') ? b.childNodes[0].textContent : (b.querySelector('b,strong') || b).textContent, '', b, 'btn'));
      });
    });
    IDX = items;
    return items;
  }

  /* ---------- search ---------- */
  function tokens(q) { return norm(q).split(' ').filter(Boolean).map(stem); }
  function search(q) {
    const tk = tokens(q); if (!tk.length) return [];
    const cnt = h => tk.reduce((n, w) => n + (h.includes(w) ? 1 : 0), 0);   // a few words of the question may be missing in a setting: the places that fit MOST of the words win
    const res = [], tabsNow = new Map(tabInfo().map(x => [x.k, x]));
    TASKS.forEach((k, i) => {
      const tb = tabsNow.get(k[3]); if (!tb) return;
      const hay = norm(k[0] + ' ' + k[1] + ' ' + k[2] + ' ' + tb.name);
      const c = cnt(hay); if (!c) return;
      const qn = norm(k[li()]), score = c * 1000 + 100 + tk.reduce((s, w) => s + (qn.includes(w) ? 6 : 0), 0);
      res.push({score, c, task: k, tab: k[3], tabName: tb.name, g: tb.g, title: k[li()], kind: 'task'});
    });
    IDX.forEach(it => {
      const c = cnt(it.hay); if (!c) return;
      const tn = norm(it.text);
      let score = c * 1000 + 20 + tk.reduce((s, w) => s + (tn.includes(w) ? 8 : 0), 0) - Math.min(8, it.text.length / 12);
      if (it.kind === 'card') score += 4;
      res.push({score, c, item: it, tab: it.tab, tabName: it.tabName, g: it.g, title: it.text, kind: it.kind, sub: it.cardTitle && it.cardTitle !== it.text ? it.cardTitle : ''});
    });
    tabsNow.forEach(x => {   // tabs themselves
      const d = DESC[x.k]; const hay = norm(x.name + ' ' + (d ? d[0] + ' ' + d[1] : ''));
      const c = cnt(hay); if (c) res.push({score: c * 1000 + 12, c, tab: x.k, tabName: x.name, g: x.g, title: x.name, kind: 'tab', sub: d ? d[li()] : ''});
    });
    res.sort((a, b) => b.score - a.score);
    const top = res.length ? res[0].c : 0; for (let i = res.length - 1; i >= 0; i--) if (res[i].c < top) res.splice(i, 1);   // only the best word count stays
    const out = [], seen = new Set();   // the same place only once (a curated task wins over the same row of the index)
    for (const r of res) {
      const key = r.tab + '|' + norm(r.title);
      if (seen.has(key)) continue; seen.add(key); out.push(r);
      if (out.length >= 24) break;
    }
    return out;
  }

  /* ---------- the jump ---------- */
  function clearEditorSearch() {
    OV.classList.remove('ed-search-on');
    const i = $('edSearch'); if (i && i.value) { i.value = ''; i.dispatchEvent(new Event('input')); }
  }
  function ensureOpen(card) {
    if (!card || !card.classList.contains('acc')) return;
    if (!card.classList.contains('open') && !card.classList.contains('ed-force')) { const tt = card.firstElementChild; if (tt) tt.click(); }
  }
  let flashT = 0, flashEl = null;
  function flash(target) {
    if (!target) return;
    if (flashEl) flashEl.classList.remove('lost-flash');
    flashEl = target; target.classList.remove('lost-flash'); void target.offsetWidth; target.classList.add('lost-flash');
    clearTimeout(flashT); flashT = setTimeout(() => { target.classList.remove('lost-flash'); }, 3200);
  }
  function findOnTab(tab, find) {
    if (!find) return null;
    const f = norm(find[li()]); if (!f) return null;
    return IDX.find(it => it.tab === tab && it.kind === 'card' && norm(it.text).includes(f)) || IDX.find(it => it.tab === tab && norm(it.text).includes(f)) || null;
  }
  function jump(r) {
    let target = null, card = null;
    if (r.kind === 'task') {
      const k = r.task, f = findOnTab(k[3], k[4]);
      if (f) { target = f.target; card = f.card; }
      else if (k[5]) target = document.querySelector(k[5]);
    } else if (r.item) { target = r.item.target; card = r.item.card; }
    show(false);
    clearEditorSearch();
    const b = TABS.querySelector('.editor-tab[data-tab="' + r.tab + '"]'); if (b) b.click();
    const go = () => {
      ensureOpen(card);
      const tg = target && document.contains(target) ? target : (card || null);
      if (tg) { try { tg.scrollIntoView({block: 'center', behavior: 'smooth'}); } catch (_) { tg.scrollIntoView(); } flash(tg); }
    };
    setTimeout(go, 90); setTimeout(() => { if (target && document.contains(target)) { try { target.scrollIntoView({block: 'center', behavior: 'smooth'}); } catch (_) {} } }, 420);
  }

  /* ---------- the panel ---------- */
  let P = null, INP, BODY, sel = -1, rows = [];
  function build() {
    if (P) return;
    P = el('div', 'lost-ov'); P.setAttribute('role', 'dialog'); P.setAttribute('aria-modal', 'true'); P.hidden = true;
    const card = el('div', 'lost-card'); P.append(card);
    const head = el('div', 'lost-head');
    const tt = el('div', 'lost-title'); tt.id = 'lostTitle';
    const x = el('button', 'lost-x', '✕'); x.type = 'button'; x.onclick = () => show(false);
    head.append(tt, x);
    const sub = el('p', 'lost-sub'); sub.id = 'lostSub';
    const here = el('div', 'lost-here'); here.id = 'lostHere';
    INP = el('input', 'lost-inp'); INP.type = 'search'; INP.autocomplete = 'off'; INP.spellcheck = false; INP.id = 'lostInp';
    BODY = el('div', 'lost-body'); BODY.id = 'lostBody';
    const foot = el('div', 'lost-foot'); foot.id = 'lostFoot';
    card.append(head, sub, here, INP, BODY, foot);
    P.addEventListener('mousedown', e => { if (e.target === P) show(false); });
    INP.addEventListener('input', () => render());
    INP.addEventListener('keydown', e => {
      e.stopPropagation();   // typing here must never reach the hotkeys of the wallpaper
      if (e.key === 'ArrowDown') { e.preventDefault(); pick(sel + 1); }
      else if (e.key === 'ArrowUp') { e.preventDefault(); pick(sel - 1); }
      else if (e.key === 'Enter') { e.preventDefault(); const r = rows[sel >= 0 ? sel : 0]; if (r) r.click(); }
    });
    SHELL.appendChild(P);
    texts();
  }
  function pick(n) {
    if (!rows.length) return; sel = (n + rows.length) % rows.length;
    rows.forEach((r, i) => r.classList.toggle('sel', i === sel));
    try { rows[sel].scrollIntoView({block: 'nearest'}); } catch (_) {}
  }
  function crumb(r) { return (r.g ? r.g + ' › ' : '') + r.tabName + (r.sub && r.kind !== 'tab' ? ' › ' + r.sub : ''); }
  function resRow(r) {
    const row = el('button', 'lost-row'); row.type = 'button';
    const m = el('span', 'lost-main'), tb = el('b'), sm = el('small'); tb.textContent = r.title; sm.textContent = crumb(r); m.append(tb, sm);   // part 27: the texts come from the page (a playlist name is one of them): text, never HTML
    row.append(m, el('span', 'lost-go', t('go') + ' →'));
    row.onclick = () => jump(r);
    return row;
  }
  function texts() {
    const b = $('edLostBtn'); if (b) { b.textContent = t('btn'); b.title = t('btnTip'); }
    if (!P) return;
    $('lostTitle').textContent = t('title'); $('lostSub').textContent = t('sub'); INP.placeholder = t('ph'); $('lostFoot').textContent = t('hint');
    P.setAttribute('aria-label', t('title'));
  }
  function hereBox() {
    const box = $('lostHere'); box.textContent = '';
    const cur = tabInfo().find(x => x.k === curTab()); if (!cur) { box.hidden = true; return; }
    box.hidden = false;
    const d = DESC[cur.k];
    box.append(el('small', '', t('here')), el('b', '', (cur.g ? cur.g + ' › ' : '') + cur.name), el('span', '', d ? d[li()] : ''));
  }
  function render() {
    texts(); hereBox(); BODY.textContent = ''; rows = []; sel = -1;
    const q = INP.value.trim();
    if (q) {
      const rs = search(q);
      if (!rs.length) { BODY.append(el('p', 'lost-none', t('none'))); mapView(); return; }
      BODY.append(el('div', 'lost-h', t('res') + ' · ' + rs.length));
      const list = el('div', 'lost-list'); rs.forEach(r => { const row = resRow(r); list.append(row); rows.push(row); }); BODY.append(list);
      pick(0);
    } else {
      BODY.append(el('div', 'lost-h', t('common')));
      const list = el('div', 'lost-list'), tabsNow = new Map(tabInfo().map(x => [x.k, x]));
      ['Змінити колір / палітру шпалер', 'Змінити вигляд годинника (секунди, 12 годин, шрифт)', 'Гарячі клавіші (змінити комбінацію)', 'Лагає, гальмує, мало FPS', 'Увімкнути або вимкнути віджет', 'Запускати разом із Windows (автозапуск)', 'Панель керування: док, рядок меню або край екрана', 'Іконки на столі не клікаються / віджети заважають', 'Зберегти поточний вигляд (пресет)', 'ШІ: ключ, провайдер, модель']
        .forEach(u => { const k = TASKS.find(x => x[0] === u), tb = k && tabsNow.get(k[3]); if (!k || !tb) return; const row = resRow({kind: 'task', task: k, tab: k[3], tabName: tb.name, g: tb.g, title: k[li()]}); list.append(row); rows.push(row); });
      BODY.append(list); mapView(); pick(0);
    }
  }
  function mapView() {
    BODY.append(el('div', 'lost-h lost-h2', t('map')));
    const map = el('div', 'lost-map'); let lastG = null;
    tabInfo().forEach(x => {
      if (x.g !== lastG) { lastG = x.g; map.append(el('div', 'lost-g', x.g)); }
      const row = el('button', 'lost-trow' + (x.k === curTab() ? ' cur' : '')); row.type = 'button';
      const d = DESC[x.k]; row.append(el('b', '', x.name), el('span', '', d ? d[li()] : ''));
      row.onclick = () => jump({kind: 'tab', tab: x.k}); map.append(row);
    });
    BODY.append(map);
  }
  function show(on) {
    build();
    if (on === !P.hidden) return;
    if (on) {
      try { localStorage.setItem('yd.lost.seen', '1'); } catch (_) {}
      const b = $('edLostBtn'); if (b) b.classList.remove('pulse');
      buildIndex(); INP.value = ''; P.hidden = false; render();
      setTimeout(() => { try { INP.focus({preventScroll: true}); } catch (_) {} }, 30);
    } else P.hidden = true;
  }
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && P && !P.hidden) { e.preventDefault(); e.stopImmediatePropagation(); show(false); }
  }, true);
  const closeEd = $('closeEditor'); if (closeEd) closeEd.addEventListener('click', () => { if (P) P.hidden = true; });
  new MutationObserver(() => { if (!OV.classList.contains('open') && P && !P.hidden) P.hidden = true; }).observe(OV, {attributes: true, attributeFilter: ['class']});

  /* ---------- the button ---------- */
  function addBtn() {
    if ($('edLostBtn')) return;
    const b = el('button', 'ed-lost'); b.id = 'edLostBtn'; b.type = 'button';
    let seen = false; try { seen = localStorage.getItem('yd.lost.seen') === '1'; } catch (_) {}
    if (!seen) b.classList.add('pulse');
    b.onclick = () => show(!(P && !P.hidden));
    HEAD.insertBefore(b, HEAD.firstChild);
    texts();
  }
  const prev = window.aiOnTranslate;
  window.aiOnTranslate = function () { if (prev) prev.apply(this, arguments); setTimeout(() => { addBtn(); texts(); if (P && !P.hidden) render(); }, 160); };
  addBtn();
  window.ydLost = show;   // ydLost(true) opens the panel (for tests and for other scripts)
  window.ydLostSearch = q => { buildIndex(); return search(q).map(r => ({tab: r.tab, title: r.title, kind: r.kind})); };
  window.ydLostCheck = () => {   // dev check: every curated task must lead somewhere (tab exists, the "find" text and the selector resolve)
    buildIndex(); const tabs = new Set(tabInfo().map(x => x.k)), bad = [];
    TASKS.forEach(k => { if (!tabs.has(k[3])) { bad.push(['tab', k[0]]); return; } if (k[4] && !findOnTab(k[3], k[4])) bad.push(['find', k[0]]); if (k[5] && !document.querySelector(k[5])) bad.push(['sel', k[0]]); });
    return bad;
  };
})();
