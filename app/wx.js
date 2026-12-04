/* ===========================================================================================================================================
   wx.js - Release 1.4 part 21: ONE split button by EDIT: [ HIGHLIGHT | HIDE ]. HIDE = the clock, the texts and all widgets go away, only the control panel (panel.js) stays; HIGHLIGHT also changes the side buttons.
   state.wx = {e: widgets stand out from the background (class yd-wemph on <html>), h: all widgets hidden (class yd-whide)}, wx.css does the looks.
   The extra monitors get the change LIVE (script.js calls window.wxLive), the same way as the monitor settings: no page reload, the video does not restart.
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), root = document.documentElement;
  const UA = () => !(state.uiLang === 'EN'), L = (u, e) => UA() ? u : e;
  const wx = () => (state.wx && typeof state.wx === 'object') ? state.wx : (state.wx = {e: 0, h: 0});

  function apply() {
    const w = wx();
    root.classList.toggle('yd-wemph', !!w.e); root.classList.toggle('yd-whide', !!w.h); fitHl();
    const a = $('wxEmph'), b = $('wxHide');
    if (a) { a.textContent = '\u25D0 ' + L('ВИДІЛИТИ', 'HIGHLIGHT'); a.classList.toggle('on', !!w.e); a.setAttribute('aria-pressed', String(!!w.e)); a.title = L('Віджети й кнопки панелі яскравіше виділяються від фону: темніша підкладка і світла рамка', 'Widgets and the panel buttons stand out from the background: a darker underlay and a light frame'); }
    if (b) { b.textContent = (w.h ? '\u25CF ' + L('ПОКАЗАТИ', 'SHOW') : '\u25CC ' + L('СХОВАТИ', 'HIDE')); b.classList.toggle('on', !!w.h); b.setAttribute('aria-pressed', String(!!w.h)); b.title = w.h ? L('Показати все назад', 'Show everything again') : L('Сховати все: годинник, написи й віджети. Лишається тільки ця бокова панель', 'Hide everything: the clock, texts and widgets. Only this side panel stays'); }
  }
  /* part 34: the highlight frame must sit exactly on the digital clock's own box. Designs without a box (or with a square one) get a small rounded margin instead. */
  function fitHl() {
    const h = $('heroCopy'); if (!h || !root.classList.contains('yd-wemph')) return;
    const c = getComputedStyle(h), r = parseFloat(c.borderTopLeftRadius) || 0, boxed = c.backgroundColor !== 'rgba(0, 0, 0, 0)' || parseFloat(c.borderTopWidth) > 0;
    if (r > 0 && boxed) { root.style.removeProperty('--hli'); root.style.removeProperty('--hlr'); }
    else { root.style.setProperty('--hli', '-10px'); root.style.setProperty('--hlr', '16px'); }
  }
  function flip(k) { const w = wx(); w[k] = w[k] ? 0 : 1; if (typeof save === 'function') save(); apply(); }
  const a = $('wxEmph'), b = $('wxHide');
  if (a) a.onclick = e => { e.stopPropagation(); flip('e'); };
  if (b) b.onclick = e => { e.stopPropagation(); flip('h'); };

  /* an extra monitor: only wx / video pause / video sound changed in the settings file -> apply it, no reload (script.js: noTimer + handle) */
  window.wxLive = function (txt) {
    try {
      const o = JSON.parse(txt);
      state.wx = {e: o.wx && o.wx.e ? 1 : 0, h: o.wx && o.wx.h ? 1 : 0};
      if (o.mybg && state.mybg) { state.mybg.hp = o.mybg.hp ? 1 : 0; state.mybg.snd = o.mybg.snd ? 1 : 0; if (typeof o.mybg.vol === 'number') state.mybg.vol = o.mybg.vol; if (window.ydMyBgApply) window.ydMyBgApply(); }
      apply(); return true;
    } catch (_) { return false; }
  };
  apply();
  document.addEventListener('yd-state', apply);
  try { new MutationObserver(fitHl).observe(document.body, {attributes: true, attributeFilter: ['data-dstyle', 'class']}); } catch (_) {}
  if (typeof applyTranslations === 'function') { const o = applyTranslations; window.applyTranslations = function () { const r = o.apply(this, arguments); apply(); return r; }; }   // the language changed: the labels follow
})();
