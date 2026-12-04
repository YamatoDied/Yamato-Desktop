/* eco.js - Yamato 2.0 (stage 2.5): ECO MODE for laptops. Two steps (perf.js ydPf.eco does the work):
   1 = on battery: animations at 30 FPS at most;  2 = the charge is below state.eco.t % (or switched on by hand): the wallpaper stands still, no blur behind the glass, 15 FPS.
   state.eco = {a: step 1 by itself, t: threshold (0 = never), m: 0 auto / 1 on / 2 off until the charger is plugged in}. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || !window.ydPf) return;
  const L = (u, e) => state.uiLang !== 'EN' ? u : e, E = () => state.eco, html = document.documentElement;
  let lap = null;   // {p, c}; a desktop computer has none
  function level() { const e = E(); if (e.m === 1) return 2; if (!lap || lap.c || e.m === 2) return 0; return e.t && lap.p <= e.t ? 2 : e.a ? 1 : 0; }
  function apply() {
    const n = level(), was = ydPf.eco;
    if (n !== was) {
      ydPf.setEco(n); html.classList.toggle('yd-eco', n > 1); if (window.ydLiteApply) ydLiteApply();
      if ((n > 1 || was > 1) && MON === 0 && typeof toast === 'function' && performance.now() > 8000) toast(n > 1 ? L('Економний режим увімкнено', 'Eco mode is on') : L('Економний режим вимкнено', 'Eco mode is off'));
    }
    paint();
  }
  const keep = () => { try { save(); } catch (_) {} apply(); };
  function flip() {   // by hand: against what the battery says, or back to it
    const e = E(), on = level() > 1; e.m = 0; if (level() > 1 === on) e.m = on ? 2 : 1; keep();
  }
  function power(b) {
    const c = !!b.charging, p = Math.round(b.level * 100); lap = c && p === 100 && b.dischargingTime === Infinity && b.chargingTime === 0 && !(lap && lap.real) ? null : {p, c, real: 1};   // a computer without a battery also says "charging, 100 %"
    if (c && E().m === 2 && !MIRROR) { E().m = 0; try { save(); } catch (_) {} } apply();
  }
  if (navigator.getBattery) navigator.getBattery().then(b => { const f = () => power(b); b.addEventListener('levelchange', f); b.addEventListener('chargingchange', f); f(); }).catch(() => {});

  /* ================= the card on the OPTIMIZATION page ================= */
  const page = document.querySelector('.editor-page[data-page="perf"]'); let card = null, lang = '';
  function paint() {
    if (!page) return; const e = E();
    if (!card || lang !== state.uiLang) {
      lang = state.uiLang; const c = document.createElement('div'), sw = (k, t, s) => '<div class="switch-row" data-e="' + k + '"><div class="switch-text"><b>' + t + '</b><small>' + s + '</small></div><button class="switch" type="button" role="switch"><i></i></button></div>';
      c.className = 'layout-card s4-lite eco-card';
      c.innerHTML = '<div class="card-title">' + L('Економний режим', 'Eco mode') + '</div>' + sw('m', L('Увімкнути зараз', 'Switch on now'), L('Шпалери завмирають, скло без розмиття, віджети працюють', 'The wallpaper stands still, no blur behind the glass, the widgets keep working')) +
        sw('a', L('Легше від батареї', 'Lighter on battery'), L('Без зарядки анімації йдуть не швидше 30 кадрів', 'Without the charger animations run at 30 frames at most')) +
        '<div class="switch-row pf-segrow"><div class="switch-text"><b>' + L('Вмикати сам, коли заряд нижче', 'Switch on by itself when the charge is below') + '</b></div><div class="seg">' + [[0, L('Ніколи', 'Never')], [20, '20%'], [30, '30%'], [50, '50%']].map(o => '<button class="mini-btn" type="button" data-t="' + o[0] + '">' + o[1] + '</button>').join('') + '</div></div>';
      c.onclick = ev => { const s = ev.target.closest('.switch'), t = ev.target.closest('[data-t]'); if (t) { E().t = +t.dataset.t; keep(); } else if (s) { if (s.closest('[data-e="m"]')) flip(); else { E().a = E().a ? 0 : 1; keep(); } } };
      if (card) card.replaceWith(c); else { const a = page.querySelector('.s4-lite'); if (a) a.after(c); else page.prepend(c); } card = c;
    }
    const set = (k, on) => { const b = card.querySelector('[data-e="' + k + '"] .switch'); b.classList.toggle('on', on); b.setAttribute('aria-checked', String(on)); };
    set('m', level() > 1); set('a', !!e.a); card.querySelectorAll('[data-t]').forEach(b => b.classList.toggle('active', +b.dataset.t === e.t));
  }
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); try { paint(); } catch (_) {} return r; };
  window.ydEcoApply = apply; window.ydEco = {on: () => level() > 1, flip, power};
  apply();
})();
