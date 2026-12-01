'use strict';
/* hkwin.js - Release 1.3 part 50: the HOTKEYS tab (editor -> DESKTOP group, next to "Desk and mouse").
   Part 49 had a separate floating window; now it is a normal editor tab with the same three cards:
   1. the global hotkeys (same elements and ids as before: script.js still drives them: hkEditBtn ... hkReset, hkStatus),
   2. MOUSE AND SHIFT = the free-moving card (widgets2.js puts it into #hkFmBox),
   3. a read-only list of every other key of the wallpaper (the actions are fixed, only the list is here).
   The old button in Edit -> System ("hkOpen") now just jumps to the tab. window.ydHotkeysWin(on) is kept for old callers (opens / leaves the tab). */
(function () {
  const TAB = document.getElementById('hkTab'), PAGE = document.querySelector('.editor-page[data-page="hotkeys"]'); if (!TAB || !PAGE) return;
  const $ = id => document.getElementById(id);
  const ua = () => !(typeof state !== 'undefined' && state && state.uiLang === 'EN');

  Object.assign(i18n.EN, {
    tabHotkeys: 'HOTKEYS', hotkeysSub: 'Global keys that work from any program, mouse and Shift while dragging, and the list of every other key.',
    hkOpenBtn: '⌨ OPEN THE HOTKEYS TAB →',
    hkFmTitle: 'MOUSE AND SHIFT', hkFmText: 'Dragging widgets without Edit mode, and what Shift does while you drag.',
    hkRefTitle: 'ALL OTHER KEYS', hkRefText: 'These keys are fixed. They work while the wallpaper has the keyboard (in Edit, in the note, in the chat).',
    euAutoL: 'Hide the side panel', euAutoS: 'The panel with Settings, Edit, Restart, Lock and Exit is invisible and appears when you point at its place. Off = always visible.'
  });
  Object.assign(i18n.UA, {
    tabHotkeys: 'ГАРЯЧІ КЛАВІШІ', hotkeysSub: 'Глобальні клавіші, що працюють з будь-якої програми, миша й Shift під час перетягування та список усіх інших клавіш.',
    hkOpenBtn: '⌨ ВІДКРИТИ ВКЛАДКУ ГАРЯЧИХ КЛАВІШ →',
    hkFmTitle: 'МИША Й SHIFT', hkFmText: 'Перетягування віджетів без режиму редагування і що робить Shift, поки тягнеш.',
    hkRefTitle: 'ІНШІ КЛАВІШІ', hkRefText: 'Ці клавіші фіксовані. Працюють, коли клавіатура у шпалерів (у редакторі, у нотатці, у чаті).',
    euAutoL: 'Ховати бокову панель', euAutoS: 'Панель з кнопками Налаштування, Редагування, Перезапуск, Блокувати й Вийти невидима й з’являється, коли наведеш мишу на її місце. Вимк = завжди видно.'
  });

  /* [keys, Ukrainian, English] - what each fixed key does (checked against script.js, undo.js, wresize.js, notefmt.js, wallfx.js, ui2.js) */
  const REF = [
    [['Esc'], 'Закриває верхнє: запис клавіші, чат ШІ, нотатку, режим переміщення, редактор, фоторежим, повний екран.', 'Closes the top-most thing: key capture, AI chat, note, move mode, editor, photo mode, fullscreen.'],
    [['Shift', '+ миша'], 'Поки тягнеш віджет: показує сітку й прилипає до неї (перемикач «Сітка по Shift» у блоці «Миша й Shift» вище). Працює, навіть коли шпалери під іконками.', 'While dragging a widget: shows the grid and snaps to it (switch "Grid on Shift" in the block above). Works even when the wallpaper is behind the icons.'],
    [['← ↑ → ↓'], 'Режим переміщення: вибраний елемент на 1 px (у режимі СІТКА — на одну клітинку).', 'Move mode: the selected element by 1 px (in GRID mode by one cell).'],
    [['Shift', '+ ← ↑ → ↓'], 'Режим переміщення: крок у 10 px.', 'Move mode: a step of 10 px.'],
    [['Ctrl', '+ Z'], 'Скасувати останню зміну: у редакторі, у режимі переміщення і на столі. У текстових полях і нотатці — власне скасування.', 'Undo the last change: in the editor, in move mode and on the desktop. Text fields and the note have their own undo.'],
    [['Ctrl', '+ Y'], 'Вернути скасоване (так само Ctrl+Shift+Z).', 'Redo (also Ctrl+Shift+Z).'],
    [['Alt', '+ миша'], 'Під час зміни розміру віджета або годинника: без магніта до стандартних розмірів.', 'While resizing a widget or a clock: no magnet to the standard sizes.'],
    [['Ctrl', '+ колесо'], 'Над нотаткою: розмір шрифту.', 'Over the note: font size.'],
    [['Ctrl', '+ B / I / U'], 'У нотатці: жирний / курсив / підкреслений.', 'In the note: bold / italic / underline.'],
    [['Ctrl', '+ Enter'], 'У нотатці: готово, закрити редактор. У короткому тексті (напис) достатньо Enter.', 'In the note: done, close the editor. In a short text (caption) plain Enter is enough.'],
    [['Ctrl', '+ F'], 'В редакторі: пошук по налаштуваннях.', 'In the editor: search the settings.'],
    [['F8'], '\u0424\u043E\u0442\u043E\u0440\u0435\u0436\u0438\u043C: \u0445\u043E\u0432\u0430\u0454 \u0432\u0456\u0434\u0436\u0435\u0442\u0438 \u0439 \u0440\u0435\u0434\u0430\u043A\u0442\u043E\u0440, \u043B\u0438\u0448\u0430\u0454 \u0442\u0456\u043B\u044C\u043A\u0438 \u043A\u0430\u0440\u0442\u0438\u043D\u043A\u0443. \u041A\u043B\u0456\u043A \u0430\u0431\u043E Esc \u043F\u043E\u0432\u0435\u0440\u0442\u0430\u0454.', 'Photo mode: hides the widgets and the editor, only the picture stays. A click or Esc brings them back.'],
    [['Enter'], 'У чаті ШІ: надіслати повідомлення.', 'In the AI chat: send the message.']
  ];

  function paintRef() {
    const box = $('hkRef'); if (!box) return;
    box.innerHTML = '';
    REF.forEach(r => {
      const row = document.createElement('div'); row.className = 'hk-rr';
      const k = document.createElement('span'); k.className = 'hk-rk';
      r[0].forEach((x, i) => { const b = document.createElement('kbd'); b.textContent = (!ua() && x === '+ миша') ? '+ mouse' : (!ua() && x === '+ колесо') ? '+ wheel' : x; k.append(b); });
      const d = document.createElement('span'); d.className = 'hk-rd'; d.textContent = ua() ? r[1] : r[2];
      row.append(k, d); box.append(row);
    });
  }

  /* the combos come from the host every time the tab is shown; leaving the tab cancels a recording that is still waiting for a key */
  function onShow() { if (typeof HOST !== 'undefined' && HOST && typeof hostHk === 'function') hostHk(); }
  function onLeave() { if (typeof hkStop === 'function') hkStop(); }
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => { if (b === TAB) onShow(); else onLeave(); }));
  window.ydHotkeysWin = on => { if (on === false) { onLeave(); return; } const ov = $('editorOverlay'); if (ov && !ov.classList.contains('open') && typeof setEditor === 'function') setEditor(true); TAB.click(); };
  const op = $('hkOpen'); if (op) op.onclick = () => window.ydHotkeysWin(true);

  /* texts follow the language (chained to the same hook the widgets use) */
  const prev = window.aiOnTranslate; window.aiOnTranslate = () => { if (prev) prev(); paintRef(); };
  paintRef();
  if (typeof applyTranslations === 'function') applyTranslations();
})();
