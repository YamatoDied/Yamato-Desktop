'use strict';
/* Release 1.1 part 13b: the AI chat window works like the note window - drag it by the head, resize by any edge or corner, double-click the head = reset.
   Position and size are remembered. Not used while the chat is embedded in the editor (CHAT tab). */
(function () {
  const $ = id => document.getElementById(id), KEY = 'yd_aichat_v1';
  let sh = null, sc = 1;
  const num = (v, d) => { const n = parseFloat(v); return Number.isFinite(n) ? n : d; };
  const getV = n => num(sh.style.getPropertyValue(n), 0);
  const setV = (n, v) => sh.style.setProperty(n, v + 'px');
  const uiScale = () => { sc = num(getComputedStyle(document.documentElement).getPropertyValue('--ui'), 1) || 1; return sc; };
  const free = () => !sh.classList.contains('embedded');
  function store() { try { localStorage.setItem(KEY, JSON.stringify({x: getV('--adx'), y: getV('--ady'), w: getV('--aw'), h: getV('--ah')})); } catch (_) {} }
  function clampIn() {   // the window never leaves the screen
    if (!sh || !free()) return; const r = sh.getBoundingClientRect(); if (!r.width) return; let dx = 0, dy = 0;
    if (r.left < 4) dx = 4 - r.left; else if (r.right > innerWidth - 4) dx = innerWidth - 4 - r.right;
    if (r.top < 4) dy = 4 - r.top; else if (r.bottom > innerHeight - 4) dy = innerHeight - 4 - r.bottom;
    if (dx) setV('--adx', getV('--adx') + dx / sc); if (dy) setV('--ady', getV('--ady') + dy / sc);
  }
  function drag(el, onMove, cls) {
    el.addEventListener('pointerdown', e => {
      if (e.button !== 0 || !free() || e.target.closest('button,input,select,textarea')) return;
      uiScale(); const r = sh.getBoundingClientRect();
      const st = {x: e.clientX, y: e.clientY, kx: getV('--adx'), ky: getV('--ady'), w: r.width / sc, h: r.height / sc, dir: el.dataset.dir || ''};
      sh.classList.add(cls); try { el.setPointerCapture(e.pointerId); } catch (_) {} e.preventDefault(); e.stopPropagation();
      const mv = ev => onMove(ev, st);
      const up = () => { el.removeEventListener('pointermove', mv); el.removeEventListener('pointerup', up); el.removeEventListener('pointercancel', up); sh.classList.remove(cls); clampIn(); store(); };
      el.addEventListener('pointermove', mv); el.addEventListener('pointerup', up); el.addEventListener('pointercancel', up);
    });
  }
  function init() {
    sh = $('aiShell'); if (!sh) return;
    try { const o = JSON.parse(localStorage.getItem(KEY) || 'null'); if (o) { if (o.x || o.y) { setV('--adx', num(o.x, 0)); setV('--ady', num(o.y, 0)); } if (o.w > 320) setV('--aw', o.w); if (o.h > 260) setV('--ah', o.h); } } catch (_) {}
    const head = sh.querySelector('.ai-head');
    drag(head, (ev, st) => { setV('--adx', st.kx + (ev.clientX - st.x) / sc); setV('--ady', st.ky + (ev.clientY - st.y) / sc); clampIn(); }, 'dragging');
    head.addEventListener('dblclick', e => { if (e.target.closest('button') || !free()) return; ['--adx', '--ady', '--aw', '--ah'].forEach(n => sh.style.removeProperty(n)); try { localStorage.removeItem(KEY); } catch (_) {} });
    sh.querySelectorAll('.ai-grip').forEach(g => drag(g, (ev, st) => {
      const dx = (ev.clientX - st.x) / sc, dy = (ev.clientY - st.y) / sc, d = st.dir;
      if (d.includes('e') || d.includes('w')) {   // the window is centred: the opposite edge stays when the centre shifts by half the change
        const sign = d.includes('e') ? 1 : -1, w = Math.max(380, Math.min((innerWidth - 8) / sc, st.w + sign * dx));
        setV('--aw', w); setV('--adx', st.kx + sign * (w - st.w) / 2);
      }
      if (d.includes('s')) { const h = Math.max(300, Math.min((innerHeight - 8) / sc, st.h + dy)); setV('--ah', h); setV('--ady', st.ky + (h - st.h)); }   // bottom-anchored: shift down so the top edge stays
      if (d.includes('n')) { const h = Math.max(300, Math.min((innerHeight - 8) / sc, st.h - dy)); setV('--ah', h); }
    }, 'resizing'));
    /* the window that was touched last comes to the front (the note window is above the chat by default) */
    const chat = $('aiChat'), note = $('kbSheet');
    sh.addEventListener('pointerdown', () => { chat.style.zIndex = '320'; }, true);
    if (note) note.addEventListener('pointerdown', () => { chat.style.zIndex = ''; }, true);
    /* both windows open together: if the chat has no place of its own, it moves up above the note window (temporary, not saved) */
    let auto = false;
    function arrange() {
      if (!free()) return;
      const open = chat.classList.contains('open'), noteOn = note && note.classList.contains('open');
      let saved = null; try { saved = localStorage.getItem(KEY); } catch (_) {}
      if (!open || !noteOn || saved) {
        if (auto && (!open || !noteOn)) { ['--adx', '--ady', '--ah'].forEach(n => sh.style.removeProperty(n)); auto = false; }
        return;
      }
      uiScale();
      const nTop = innerHeight - 76 - note.offsetHeight * sc, h = Math.max(300, Math.min(600, (nTop - 20) / sc));
      if (nTop < 330) return;   // no room above: leave it, the windows can be moved by hand
      setV('--ah', h); setV('--adx', 0);
      const r = sh.getBoundingClientRect(); setV('--ady', getV('--ady') + (10 - r.top) / sc); auto = true;
    }
    if (window.MutationObserver) { const mo = new MutationObserver(() => setTimeout(arrange, 30)); mo.observe(chat, {attributes: true, attributeFilter: ['class']}); if (note) mo.observe(note, {attributes: true, attributeFilter: ['class']}); }
    sh.addEventListener('pointerdown', () => { auto = false; }, true);
    window.addEventListener('resize', clampIn);
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
})();
