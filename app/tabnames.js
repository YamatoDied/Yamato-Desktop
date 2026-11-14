/* tabnames.js - Release 1.3 part 3b: clearer names of the editor tabs (UA / EN). Loaded last. The tab buttons and the page headings are written by
   several files (data-i18n, ui3.js, ui4.js, perf.js ...), so this file only RE-WRITES the text when it differs (a MutationObserver on the tab bar and
   on the headings): no loop, and a language switch is covered too. A new tab = a row in N (key = data-tab). Keep the names up to ~15 letters: the side bar is narrow (tabnames.css cuts longer ones with an ellipsis). */
(function () {
  'use strict';
  const N = {   // data-tab: [UA, EN]
    layout:  ['РОЗТАШУВАННЯ', 'POSITIONS'],
    desk:    ['МИША НА СТОЛІ', 'DESKTOP MOUSE'],
    widgets: ['ВІДЖЕТИ', 'WIDGETS'],
    music:   ['МУЗИКА', 'MUSIC'],
    snow:    ['СНІГ', 'SNOW'],
    workshop: ['МАЙСТЕРНЯ', 'WORKSHOP'],
    clock:   ['ГОДИННИК І ДАТА', 'CLOCK & DATE'],
    style:   ['ШПАЛЕРИ', 'WALLPAPERS'],
    effects: ['ЕФЕКТИ ШПАЛЕР', 'EFFECTS'],
    sound:   ['ЗВУК І СПЕКТР', 'SOUND & SPECTRUM'],
    edges:   ['СВІТІННЯ КРАЇВ', 'EDGE GLOW'],
    presets: ['МОЇ ПРЕСЕТИ', 'MY PRESETS'],
    auto:    ['АВТОЗМІНА ТЕМИ', 'AUTO THEME'],
    chat:    ['ЧАТ З ШІ', 'AI CHAT'],
    ai:      ['НАЛАШТУВАННЯ ШІ', 'AI SETTINGS'],
    edwin:   ['ВІКНО РЕДАКТОРА', 'EDITOR WINDOW']
  };
  const lang = () => (window.state && state.uiLang === 'EN') ? 1 : 0;
  let busy = false;
  function apply() {
    if (busy) return; busy = true;
    try {
      const i = lang();
      document.querySelectorAll('.editor-tab[data-tab]').forEach(b => { const n = N[b.dataset.tab]; if (n && b.textContent !== n[i]) b.textContent = n[i]; });
      document.querySelectorAll('.editor-page[data-page]').forEach(pg => {
        const n = N[pg.dataset.page]; if (!n) return;
        const h = pg.querySelector('.page-heading h2'); if (h && h.textContent !== n[i]) h.textContent = n[i];
      });
    } catch (_) {}
    busy = false;
  }
  const tabs = document.querySelector('.editor-tabs');
  let q = 0;   // debounced: the editor redraws a lot, the names only change with the language
  const later = () => { if (q) return; q = requestAnimationFrame(() => { q = 0; apply(); setTimeout(apply, 400); }); };
  if (tabs) new MutationObserver(later).observe(tabs, {childList: true, characterData: true, subtree: true});
  apply(); setTimeout(apply, 800);
})();
