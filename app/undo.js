'use strict';
/* YD Release 1.1 - undo.js: Ctrl+Z / Ctrl+Y for the desktop (editor, move mode and plain desktop with free dragging).
   Remembers the last 60 steps of everything that is "look and layout": moving and resizing widgets, colours, template, scene, switches, sizes, clock and widget settings, texts, presets.
   It does NOT touch the note (the note editor has its own Ctrl+Z), timers, tasks, AI keys or the program settings.
   Loaded after the other scripts; it listens to save() so no other file had to change. */
(function () {
  if (typeof state === 'undefined' || typeof SECONDARY === 'undefined' || SECONDARY) return;
  const KEYS = ['tpl', 'palette', 'custom', 'show', 'dtheme', 'scene', 'scrot', 'wfx', 'offsets', 'panelSizes', 'hidden', 'wz', 'wl', 'fm', 'mw', 'pct', 'cx', 'clk', 'music', 'snap', 'texts', 'uiScale', 'presets', 'scfav', 'auto',
    'ys', 'wg', 'gt', 'pn', 'lite', 'dn', 'wzLayout', 'wzPack'];   // 2.0: widget style and colours, wallpaper tuning, control panel, glass, day / night, ready desktops
  const RELOAD_KEYS = ['music', 'wfx'];   // these two are redrawn by their own scripts: for them the page reloads once (the undo list survives the reload)
  const MAX = 60, SS = 'ydUndoStack1', SSF = 'ydUndoReload';
  const U = {undo: [], redo: [], base: null, ready: false, tm: 0, busy: false};
  const cl = v => JSON.parse(JSON.stringify(v));
  const TX = {
    nothing: ['Нічого скасовувати', 'Nothing to undo'], nothingR: ['Нічого повертати', 'Nothing to redo'],
    undone: ['Скасовано', 'Undone'], redone: ['Повернуто', 'Redone'],
    undo: ['Скасувати (Ctrl+Z)', 'Undo (Ctrl+Z)'], redo: ['Повернути (Ctrl+Y)', 'Redo (Ctrl+Y)']
  };
  const tx = k => TX[k][state.uiLang === 'EN' ? 1 : 0];
  const say = m => { if (typeof toast === 'function') toast(m); };

  function snapObj() {
    const o = {};
    KEYS.forEach(k => { if (state[k] !== undefined) o[k] = cl(state[k]); });
    if (o.auto) { if (o.auto.theme) delete o.auto.theme.last; if (o.auto.sched) delete o.auto.sched.last; delete o.auto.skip; }   // what the program changes by itself is not a step
    return o;
  }
  const snap = () => JSON.stringify(snapObj());

  function buttons() {
    document.querySelectorAll('.g-undo').forEach(b => { b.disabled = !U.undo.length; b.title = tx('undo'); });
    document.querySelectorAll('.g-redo').forEach(b => { b.disabled = !U.redo.length; b.title = tx('redo'); });
  }
  function capture() {
    U.tm = 0;
    if (!U.ready || U.busy) return;
    const s = snap();
    if (U.base === null) { U.base = s; return; }
    if (s === U.base) return;
    U.undo.push(U.base); if (U.undo.length > MAX) U.undo.shift();
    U.base = s; U.redo = []; buttons();
  }
  function flushNow() { if (U.tm) { clearTimeout(U.tm); capture(); } }

  /* every save() of the program schedules a check; changes that come close together (a drag) become one step */
  const origSave = window.save;
  window.save = function () {
    const r = origSave.apply(this, arguments);
    if (U.ready && !U.busy) { clearTimeout(U.tm); U.tm = setTimeout(capture, 450); }
    return r;
  };

  function call(name) { try { if (typeof window[name] === 'function') window[name](); } catch (_) {} }
  function refresh(changed) {
    try { sanitize(state); } catch (_) {}
    call('applyVisual'); call('renderPalettes'); call('renderTemplates'); call('renderPickers'); call('renderAll'); call('renderDeskThemes');
    call('w2Apply'); call('wzApply'); call('cfxApply'); call('ydMyBgSync'); call('ydScSync'); call('ydScUi');
    call('ydYsApply'); call('ydWgApply'); call('ydEcoApply'); call('ydLiteApply'); if (window.ydPanel) ydPanel.apply(); call('ckApply'); call('sqTick');
    if (changed.some(k => ['wl', 'clk', 'pct', 'mw', 'fm', 'wz', 'cx', 'hidden', 'panelSizes'].includes(k))) call('w2Build');
    if (typeof moveMode !== 'undefined' && moveMode) call('buildChips');
    if (typeof lockLayout === 'function') try { lockLayout(); } catch (_) {}
    const sw = document.body; sw.classList.toggle('grid-mode', state.snap === 'grid');
    const mf = document.getElementById('modeFree'), mg = document.getElementById('modeGrid');
    if (mf) mf.classList.toggle('active', state.snap !== 'grid'); if (mg) mg.classList.toggle('active', state.snap === 'grid');
  }
  function apply(str) {
    const s = JSON.parse(str), changed = [], keep = state.auto ? {tl: state.auto.theme && state.auto.theme.last, sl: state.auto.sched && state.auto.sched.last, sk: state.auto.skip} : null;
    U.busy = true;
    try {
      for (const k in s) { if (JSON.stringify(state[k]) !== JSON.stringify(s[k])) changed.push(k); }
      for (const k in s) state[k] = cl(s[k]);
      if (state.auto && keep) { if (state.auto.theme && keep.tl !== undefined) state.auto.theme.last = keep.tl; if (state.auto.sched && keep.sl !== undefined) state.auto.sched.last = keep.sl; if (keep.sk !== undefined) state.auto.skip = keep.sk; }
      try { sanitize(state); } catch (_) {}
      U.base = snap();
    } finally { U.busy = false; }
    window.save();
    if (changed.some(k => RELOAD_KEYS.includes(k))) {
      persist(true); say(tx('undone'));
      Promise.resolve(typeof hostFlush === 'function' ? hostFlush() : 0).catch(() => {}).then(() => setTimeout(() => location.reload(), 300));
      return;
    }
    refresh(changed);
  }
  function undo() {
    flushNow();
    if (!U.undo.length) { say(tx('nothing')); return false; }
    U.redo.push(snap()); U.base = null;
    const prev = U.undo.pop(); apply(prev); buttons(); say(tx('undone')); return true;
  }
  function redo() {
    flushNow();
    if (!U.redo.length) { say(tx('nothingR')); return false; }
    U.undo.push(snap()); const nxt = U.redo.pop(); apply(nxt); buttons(); say(tx('redone')); return true;
  }
  window.ydUndo = undo; window.ydRedo = redo;

  /* Ctrl+Z / Ctrl+Y (also Ctrl+Shift+Z) everywhere on the desktop: in the editor, in the move mode AND on the plain desktop (free dragging of widgets).
     Text fields and the note editor keep their own undo; nothing happens while a widget is being dragged or the note editor is open. */
  document.addEventListener('keydown', e => {
    if (!(e.ctrlKey || e.metaKey) || e.altKey) return;
    const isZ = e.code === 'KeyZ', isY = e.code === 'KeyY'; if (!isZ && !isY) return;
    if (typeof sheetOpen !== 'undefined' && sheetOpen) return;
    if (typeof FM !== 'undefined' && FM.d && FM.d.on) { e.preventDefault(); return; }   // in the middle of a drag: wait until the mouse is released
    let a = document.activeElement;
    if (a && a.id === 'sheetEditor') { try { a.blur(); } catch (_) {} a = document.activeElement; }   // the closed note editor may still hold the focus
    if (a && (/^(INPUT|TEXTAREA|SELECT)$/.test(a.tagName) || a.isContentEditable) && !['range', 'checkbox', 'color', 'button', 'radio'].includes(a.type)) return;
    e.preventDefault(); e.stopPropagation();
    if (isY || e.shiftKey) redo(); else undo();
  }, true);

  document.querySelectorAll('.g-undo').forEach(b => b.addEventListener('click', e => { e.stopPropagation(); undo(); }));
  document.querySelectorAll('.g-redo').forEach(b => b.addEventListener('click', e => { e.stopPropagation(); redo(); }));

  /* the undo list survives the one reload that undo itself may cause */
  function persist(flag) {
    try { sessionStorage.setItem(SS, JSON.stringify({u: U.undo.slice(-25), r: U.redo.slice(-25)})); if (flag) sessionStorage.setItem(SSF, '1'); } catch (_) {}
  }
  try {
    if (sessionStorage.getItem(SSF) === '1') {
      sessionStorage.removeItem(SSF);
      const o = JSON.parse(sessionStorage.getItem(SS) || 'null');
      if (o && Array.isArray(o.u) && Array.isArray(o.r)) { U.undo = o.u.filter(x => typeof x === 'string'); U.redo = o.r.filter(x => typeof x === 'string'); }
    }
  } catch (_) {}
  /* the start-up of the other scripts may still change things (one-time migrations): the first picture is taken after 2 s */
  setTimeout(() => { U.ready = true; U.base = snap(); buttons(); }, 2000);
  buttons();
})();
