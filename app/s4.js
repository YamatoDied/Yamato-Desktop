/* s4.js - Yamato 2.0 stage 4: Lite glass, the first-run screens in the new look, small settings fixes. */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const L = (u, e) => state.uiLang !== 'EN' ? u : e;
  /* ---------- Lite glass ---------- */
  function lite() { document.documentElement.classList.toggle('yd-lite', !!state.lite || !!(window.ydPf && ydPf.eco > 1)); }
  window.ydLiteApply = () => { lite(); paintLite(); }; lite();
  /* its switch also sits at the top of OPTIMISATION (the HOME one is in simple2.js) */
  const pf = document.querySelector('.editor-page[data-page="perf"]');
  let row = null;
  function paintLite() { if (!row) return; const b = row.querySelector('.switch'); b.classList.toggle('on', !!state.lite); b.setAttribute('aria-pressed', String(!!state.lite)); row.querySelector('b').textContent = L('Легке скло', 'Lite glass'); row.querySelector('small').textContent = L('Вимикає розмиття під склом віджетів і вікон. Скло стає трохи щільнішим, а відеокарта відпочиває — корисно для ноутбуків і слабких ПК.', 'Turns off the blur behind the glass of widgets and windows. The glass gets a bit more solid and the graphics card rests — good for laptops and weak PCs.'); }
  if (pf) {
    row = document.createElement('div'); row.className = 'layout-card s4-lite';
    row.innerHTML = '<div class="switch-row"><div class="switch-text"><b></b><small></small></div><button class="switch" type="button" role="switch"><i></i></button></div>';
    row.querySelector('.switch').onclick = () => { state.lite = state.lite ? 0 : 1; try { save(); } catch (_) {} lite(); paintLite(); };
    const h = pf.querySelector('.page-heading'); if (h) h.after(row); else pf.prepend(row);
    paintLite();
    const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); paintLite(); return r; };
  }
})();
