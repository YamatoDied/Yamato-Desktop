'use strict';
/* Release 1.1 part 13 + 18: the wallpaper takes the mouse while every desktop icon stays visible.
   The host (YamatoDesktop.exe) keeps the page behind the icons and hands the mouse to it where the page says "this is mine" (/__rects).
   Part 18: Edit / the editor no longer take the whole screen (state.dsk.embed), the mouse can go to the page over the WHOLE screen while editing (state.dsk.all),
   widgets can be clicked without Edit or not (state.dsk.click), and typing can bring the picture out for a moment or not (state.dsk.type).
   The four switches are in Edit -> System. Needs the rebuilt exe (Build.bat).
   Part 20: all of it (plus the wheel test, the click shield and presets) is on its own tab Edit -> DESK & MOUSE (ui4.js); the shield also covers clocks, brand text and labels. */
(function () {
  if (typeof HOST === 'undefined' || !HOST || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const $ = id => document.getElementById(id);
  const SEL = ['#notesPanel', '#progressPanel', '#sysPanel', '#mediaPanel', '#aiPanel', '#mwWidget', '#timerWidget', '#dailyWidget', '#calcWidget', '#pctWidget', '#chaosWidget', '#weatherWidget', '#mediaHubWidget', '#wkWidget1', '#wkWidget2', '#wkWidget3', '#wkWidget4', '#calWidget', '#remWidget', '#faceWidget', '#ringsWidget', '#nowpWidget', '#wxsqWidget', '#batrWidget',
    '#openEditor', '#dkMove', '#dkBtn', '#wxEmph', '#wxHide', '#restartBtn', '#quitBtn', '#lockBtn', '#hostHint'];
  const EDIT_SEL = ['.editor-shell', '#moveBar', '#kbSheet.open', '#moveLayer > *', '#aiShell'];
  /* 1.3.49: the EDIT / RESTART / LOCK / EXIT panel must work even when the widgets are NOT clickable (switch "Widgets can be clicked without Edit" off): before, it had no mouse then */
  const EDGE_SEL = ['#openEditor', '#dkMove', '#dkBtn', '#wxEmph', '#wxHide', '#restartBtn', '#quitBtn', '#lockBtn', '#hostHint'];
  /* ... and when it hides itself (state.eu.a) its whole place stays a hot zone, so the mouse reaches the page there and the panel can appear */
  function edgeZone(out) {
    const eu = $('edgeUi'); if (!eu || !eu.classList.contains('eu-auto')) return;
    if (eu.classList.contains('eu-slide')) {   // 1.4 part 29: a SLIDING panel is out of the screen while hidden: the strip at the edge is the hot zone (widgets2.js euZoneRect); once it is out, its buttons are in EDGE_SEL
      const z = window.euZoneRect && window.euZoneRect(); if (z && z.w >= 2 && z.h >= 2) out.push(box({left: z.l, top: z.t, right: z.l + z.w, bottom: z.t + z.h}));
      return;
    }
    const c = getComputedStyle(eu); if (c.display === 'none' || c.visibility === 'hidden') return;
    const r = eu.getBoundingClientRect(); if (r.width >= 4 && r.height >= 4) out.push(box(r));
  }
  /* part 20: the things that were NOT in SEL (clocks, brand text, free labels): a click on them went to the file under them */
  const SEL_EXTRA = ['#heroCopy', '#analogWrap', '#brandText', '#customText1', '#customText2', '#customText3'];
  let mouseRecv = 0;   // part 55: real (trusted) mouse events that reached the page; the host compares it with what it posted
  let wheelRecv = 0;   // wheel steps that really reached the page (reported to the host, which switches its wheel channel when none arrive)
  const H = {'X-YD': '1'};
  const KEYS = ['click', 'embed', 'all', 'fx'];   // on/off switches; 'tmode' (fwd | loose | off) is the typing choice
  window.ydFullNow = () => hostFull;   // Release 1.2 part 8.5: perf.js asks whether the wallpaper is in fullscreen Edit (otherwise it is the normal desktop behind the icons)
  let hostFull = false, lastRects = '', lastLoose = null, hostOld = false, lastEmbed = null, lastFx = null, lastTyping = null, hostEdit = false, hostEditOpened = false, fsWas = false;
  let keyRecv = 0, kfBase = 0, recvBase = 0, kfNow = 0, tkSeen = 0, fwdBroken = false;   // fwdBroken: the posted keys did not arrive -> typing falls back to the short fullscreen way
  const rawEmbed = () => { const d = (typeof state !== 'undefined' && state && state.dsk) || {}; return d.embed !== false; };   // the saved setting (hostFull must not overwrite it)
  function opts() {
    const d = (typeof state !== 'undefined' && state && state.dsk) || {};
    const o = {}; KEYS.forEach(k => { o[k] = d[k] !== false; });
    o.shield = d.shield !== false;
    o.lock = d.lock === true;   // part 22: the mouse is locked: widgets do not react, only the LOCK button stays clickable
    o.ip = d.ip !== false;   // part 21: an icon / folder lying on a widget keeps its click
    o.hf = d.hf !== false;   // part 21: Ctrl+Alt+E opens the FULLSCREEN Edit
    o.pad = (d.pad === undefined || d.pad === null || !Number.isFinite(+d.pad)) ? 4 : Math.max(0, Math.min(40, Math.round(+d.pad)));
    o.wmode = (d.wmode === 'page' || d.wmode === 'top' || d.wmode === 'inject') ? d.wmode : 'auto';
    o.mmode = (d.mmode === 'page' || d.mmode === 'inject') ? d.mmode : 'auto';   // part 55: how the mouse gets to the page (auto | posted messages | through the host)
    const t = d.tmode || (d.type === false ? 'off' : 'fwd');   // part 18 saved a true/false 'type'
    o.tmode = (t === 'loose' || t === 'off') ? t : 'fwd';
    if (hostFull) o.embed = false;   // part 3d: the hotkey opened the FULLSCREEN Edit: no embedded layout meanwhile
    return o;
  }
  const isEditing = () => !!(($('editorOverlay') && $('editorOverlay').classList.contains('open')) || document.body.classList.contains('move-mode') || ($('kbSheet') && $('kbSheet').classList.contains('open')));
  function visible(e) {
    if (!e || e.classList.contains('hidden-element')) return false;
    const c = getComputedStyle(e);
    return c.display !== 'none' && c.visibility !== 'hidden' && parseFloat(c.opacity) > 0.05;
  }
  let PAD = 0;   // the shield around a widget (px): a click this close to its edge belongs to the widget, not to the file under it
  const box = (r, solid) => {
    const p = PAD, l = Math.max(0, r.left - p), t = Math.max(0, r.top - p);
    const a = [Math.round(l), Math.round(t), Math.round(r.right + p - l), Math.round(r.bottom + p - t)];
    if (solid) a.push(1);   // part 22: the Edit window: a desktop icon under it must not take the click / wheel
    return a.join(',');
  };
  function rects() {
    const o = opts(), ed = isEditing(), out = [];
    const embedEdit = ed && o.embed;
    PAD = o.pad;
    if (o.lock && !ed) {   // locked (and not editing): only the lock button takes the mouse
      const b = $('lockBtn'); if (visible(b)) { const r = b.getBoundingClientRect(); if (r.width >= 4 && r.height >= 4) out.push(box(r)); }
      edgeZone(out);
      return (window.devicePixelRatio || 1).toFixed(3) + '|' + out.join(';');
    }
    if ((embedEdit && o.all) || (window.ydChaosOn && window.ydChaosOn())) out.push([0, 0, Math.round(innerWidth), Math.round(innerHeight), 1].join(','));   // editing (or a CHAOS tool in hand, part 3e): the whole screen belongs to the page
    else {
      edgeZone(out);
      for (const q of ((o.click || embedEdit) ? (o.shield ? SEL.concat(SEL_EXTRA) : SEL) : EDGE_SEL)) {
        const e = document.querySelector(q); if (!visible(e)) continue;
        const r = e.getBoundingClientRect(); if (r.width < 4 || r.height < 4) continue;
        out.push(box(r));
      }
      if (embedEdit) for (const q of EDIT_SEL) document.querySelectorAll(q).forEach(e => {
        if (out.length >= 60 || !visible(e)) return;
        const r = e.getBoundingClientRect(); if (r.width >= 4 && r.height >= 4) out.push(box(r, true));
      });
      const hov = (o.click || embedEdit) && document.querySelector('#wgRz.on');   // the resize handles of a widget under the mouse
      if (hov) hov.querySelectorAll('.wgrz-h').forEach(h => { const r = h.getBoundingClientRect(); if (r.width && r.height) out.push(box(r)); });
    }
    return (window.devicePixelRatio || 1).toFixed(3) + '|' + out.join(';');
  }
  function sendRects() {
    if (hostOld) return;
    const s = rects(); if (s === lastRects) return; lastRects = s;
    fetch('/__rects', {method: 'POST', headers: H, body: s}).then(r => { if (r.status === 404) hostOld = true; }).catch(() => {});
  }
  function typing() {
    const a = document.activeElement; if (!a || a === document.body) return false;
    if (a.isContentEditable) return true;
    const t = a.tagName;
    if (t === 'TEXTAREA') return !a.readOnly && !a.disabled;
    if (t === 'INPUT') return !a.readOnly && !a.disabled && !/^(button|checkbox|radio|range|color|file|submit|reset|image)$/i.test(a.type || 'text');
    return false;
  }
  /* who needs the picture to come OUT of the icon layer: only the old fullscreen Edit, and typing in the "loose" way (or when the posted keys turned out not to arrive) */
  function needKeys() {
    const o = opts();
    const chat = !!($('aiChat') && $('aiChat').classList.contains('open'));
    const loose = o.tmode === 'loose' || (o.tmode === 'fwd' && fwdBroken);
    if (!o.embed) return !!(chat || ($('kbSheet') && $('kbSheet').classList.contains('open')) || ($('editorOverlay') && $('editorOverlay').classList.contains('open')) ||
      document.body.classList.contains('move-mode') || (o.tmode !== 'off' && typing()));   // old behaviour: the editor covers the screen
    return !!(loose && (typing() || chat));
  }
  /* typing in the 'fwd' way: the host catches the keys and posts them to the page, the picture stays behind the icons */
  function wantFwd() { const o = opts(); return o.tmode === 'fwd' && o.embed && !fwdBroken && typing(); }
  function sendTyping() {
    if (hostOld) return;
    const on = wantFwd(); if (on === lastTyping) return; lastTyping = on;
    if (on) { kfBase = kfNow; recvBase = keyRecv; }
    fetch('/__typing', {method: 'POST', headers: H, body: JSON.stringify({on})}).then(r => { if (r.status === 404) hostOld = true; }).catch(() => { lastTyping = null; });
  }
  function sendLoose() {
    if (hostOld) return;
    const on = needKeys(); if (on === lastLoose) return; lastLoose = on;
    fetch('/__loose', {method: 'POST', headers: H, body: JSON.stringify({on})}).then(r => { if (r.status === 404) hostOld = true; }).catch(() => { lastLoose = null; });
  }
  function sendOpts() {
    if (hostOld) return;
    const o = opts(), lk = o.lock && !isEditing(), sig = rawEmbed() + '|' + o.fx + '|' + o.wmode + '|' + o.ip + '|' + o.hf + '|' + lk + '|' + wheelRecv + '|' + o.mmode + '|' + (mouseRecv >> 4); if (sig === lastEmbed) return; lastEmbed = sig; lastFx = o.fx;
    fetch('/__deskopts', {method: 'POST', headers: H, body: JSON.stringify({embed: rawEmbed(), fx: o.fx, wm: o.wmode, wr: wheelRecv, mm: o.mmode, mr: mouseRecv, ip: o.ip, hf: o.hf, lk: lk})}).then(r => { if (r.status === 404) hostOld = true; }).catch(() => { lastEmbed = null; });
  }
  /* Ctrl+Alt+E with the embedded Edit: the window does not move, so the page opens / closes its editor by itself */
  function pollEdit() {
    if (hostOld) { hostEdit = false; return; }
    fetch('/__hostinfo', {headers: H, cache: 'no-store'}).then(r => r.json()).then(j => {
      if (j) {
        if (typeof j.rnd === 'number') {
          if (window._ydLastRnd === undefined) window._ydLastRnd = j.rnd;
          else if (j.rnd !== window._ydLastRnd) {
            window._ydLastRnd = j.rnd;
            try { if (typeof ydRandomLook === 'function') ydRandomLook(); } catch (_) {}
          }
        }
        whInj = opts().wmode === 'inject' || j.wi === true; if (whInj) wheelLoop();   // part 23: the wheel comes through the host
        try { if (window.ydMouseInj) window.ydMouseInj(opts().mmode === 'inject' || j.mi === true); } catch (_) {}   // part 55: the mouse comes through the host (mouseinj.js)
        kfNow = j.kf | 0; hostFull = !!j.full && !!j.edit;
        if ((j.tk | 0) !== tkSeen) { tkSeen = j.tk | 0; const a = document.activeElement; if (a && a !== document.body && typing() && a.blur) a.blur(); }   // the host stopped catching keys (click elsewhere / other window): leave the field
        if (lastTyping && !fwdBroken && kfNow - kfBase >= 3 && keyRecv - recvBase === 0) { fwdBroken = true; lastTyping = null; lastLoose = null; tick(); }   // 3 keys posted, none arrived: use the short fullscreen way
      }
      fsUi(); if (hostFull) fsWas = true;
      const on = !!(j && j.edit); if (on === hostEdit) return; hostEdit = on;
      try {
        /* part 3e: the hotkey opens ONLY the fullscreen (no Edit window); the Edit window is still one click away (EDIT button) */
        if (on) { if (hostFull) hostEditOpened = false; else if (!isEditing() && typeof setEditor === 'function') { setEditor(true); hostEditOpened = true; } }
        else if (hostEditOpened || fsWas) { hostEditOpened = false; fsWas = false; if (typeof setEditor === 'function' && $('editorOverlay').classList.contains('open')) setEditor(false); }
      } catch (_) {}
    }).catch(() => {});
  }
  /* the editor was closed by the page itself while the host still thinks "Edit is on" -> tell the host, so the next Ctrl+Alt+E opens it again */
  function syncHostEdit() {
    if (hostFull) return;   // part 3e: fullscreen without the Edit window is a state of its own: the host stays in it until Ctrl+Alt+E / Esc / the exit button
    if (hostEdit && !hostEditOpened && !isEditing()) { hostEdit = false; fetch('/__desktop', {method: 'POST', headers: H, body: '1'}).catch(() => {}); }
    if (hostEditOpened && !isEditing()) { hostEditOpened = false; if (hostEdit) { hostEdit = false; fetch('/__desktop', {method: 'POST', headers: H, body: '1'}).catch(() => {}); } }
  }
  /* part 3e: fullscreen without the Edit window: a small pill says how to leave (click, Esc or the hotkey again) */
  const fsPill = document.createElement('button'); fsPill.id = 'fsExit'; fsPill.type = 'button'; fsPill.className = 'fs-exit'; document.body.append(fsPill);
  const fsLeave = () => { fetch('/__desktop', {method: 'POST', headers: H, body: '1'}).catch(() => {}); };
  fsPill.onclick = e => { e.stopPropagation(); fsLeave(); };
  let fsHoverTop = false;
  document.addEventListener('pointermove', e => {
    if (!document.body.classList.contains('yd-fs')) return;
    const nearTop = e.clientY <= 36;
    if (nearTop && !fsHoverTop) { fsHoverTop = true; fsPill.classList.add('fs-visible'); }
    else if (!nearTop && e.clientY > 55 && fsHoverTop) { fsHoverTop = false; fsPill.classList.remove('fs-visible'); }
  });
  function fsUi() {
    const on = hostFull && !isEditing();
    document.body.classList.toggle('yd-fs', on);
    if (!on) { fsHoverTop = false; fsPill.classList.remove('fs-visible'); }
    else { const tx = t('fsExit'); if (fsPill.textContent !== tx) fsPill.textContent = tx; }
  }
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && hostFull && !isEditing() && !(window.ydChaosOn && window.ydChaosOn())) { e.preventDefault(); fsLeave(); } }, true);
  const asleep = () => document.hidden || document.documentElement.classList.contains('yd-paused');   // a covered / sleeping picture costs nothing here
  function tick() { fsUi(); sendOpts(); sendTyping(); sendLoose(); sendRects(); syncHostEdit(); }   // part 55: the hot zones are sent even while the picture sleeps: a wrong "covered" state must not kill the mouse
  setInterval(tick, 500);
  (function slow() { if (!asleep() || lastTyping) pollEdit(); setTimeout(slow, lastTyping ? 300 : 1200); })();   // fast only while typing into the wallpaper
  document.addEventListener('keydown', e => { if (e.isTrusted) keyRecv++; }, true);
  /* part 22: letters now arrive as text only (no keydown), so text events count as "the posted keys arrived" too - otherwise the page would wrongly fall back to the fullscreen way */
  ['keypress', 'beforeinput', 'input'].forEach(n => document.addEventListener(n, e => { if (e.isTrusted) keyRecv++; }, true));
  document.addEventListener('wheel', e => { if (e.isTrusted) wheelRecv++; }, {capture: true, passive: true});
  ['pointermove', 'pointerdown', 'mousemove', 'mousedown'].forEach(n => document.addEventListener(n, e => { if (e.isTrusted) mouseRecv++; }, {capture: true, passive: true}));   // part 55
  if (window.MutationObserver) {
    const mo = new MutationObserver(() => { clearTimeout(mo._t); mo._t = setTimeout(tick, 60); });
    ['aiChat', 'kbSheet', 'editorOverlay'].forEach(id => { const e = $(id); if (e) mo.observe(e, {attributes: true, attributeFilter: ['class']}); });
    mo.observe(document.body, {attributes: true, attributeFilter: ['class']});
  }
  window.addEventListener('resize', tick);
  document.addEventListener('focusin', () => setTimeout(tick, 30), true);
  document.addEventListener('focusout', () => setTimeout(tick, 120), true);
  /* a click on the bare wallpaper while the chat / note window is open puts them away (so the icons are reachable again) */
  document.addEventListener('pointerdown', e => {
    if (!lastLoose || !(e.isTrusted || e.ydSynth) || $('editorOverlay').classList.contains('open') || document.body.classList.contains('move-mode')) return;
    if (e.target.closest && e.target.closest('#aiShell,#kbSheet,#wgRz,.moveable,.edge-ui,.kb-sheet,.ai-chat .ai-shell')) return;
    try { if (typeof closeChat === 'function') closeChat(); if (typeof closeSheet === 'function') closeSheet(); } catch (_) {}
  }, true);
  /* part 22: LOCK button: the mouse is blocked for the widgets (and for the cursor effect) outside the Edit mode; a second press frees it */
  function paintLock() {
    const b = $('lockBtn'); if (!b) return; const on = opts().lock, ua = !(typeof state !== 'undefined' && state && state.uiLang === 'EN');
    b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on));
    /* Stage 1 (E): written in sentence case right here. It was CAPS, polish2.js turned it into "Блокувати", and this (called every 3 s)
       saw a different text and put CAPS back: the button blinked for ever */
    const tx = on ? (ua ? '🔒 Заблоковано' : '🔒 Locked') : (ua ? '🔓 Блокувати' : '🔓 Lock');
    if (b.textContent !== tx) b.textContent = tx;
    const ti = ua ?'Блокує мишу для віджетів і ефектів курсора (поза режимом Edit). Натисни ще раз, щоб розблокувати.' : 'Blocks the mouse for widgets and the cursor effect (outside Edit mode). Press again to unlock.';
    if (b.title !== ti) b.title = ti;
  }
  { const b = $('lockBtn'); if (b) b.onclick = () => setOpt('lock', !opts().lock); }
  /* ---- the switches (Edit -> System) ---- */
  const IDS = {click: 'dskClick', embed: 'dskEmbed', all: 'dskAll', fx: 'dskFx'}, TM = ['fwd', 'loose', 'off'];
  function render() {
    const o = opts(); paintLock();
    KEYS.forEach(k => { const b = $(IDS[k]); if (!b) return; b.classList.toggle('on', o[k]); b.setAttribute('aria-checked', String(o[k])); });
    TM.forEach((m, i) => { const b = $('dskT' + i); if (b) b.classList.toggle('active', o.tmode === m); });
    const all = $(IDS.all); if (all) { const row = all.closest('.switch-row'); if (row) row.style.opacity = o.embed ? '' : '.45'; }
  }
  function setOpt(k, v) {
    if (typeof state === 'undefined') return;
    state.dsk = Object.assign({click: true, embed: true, all: true, fx: true, tmode: 'fwd', shield: true, pad: 4, wmode: 'auto', mmode: 'auto', ip: true, hf: true, lock: false}, state.dsk || {});
    state.dsk[k] = v; delete state.dsk.type;
    if (k === 'tmode') fwdBroken = false;
    try { save(); } catch (_) {}
    render(); lastRects = ''; lastLoose = null; lastTyping = null; tick();
  }
  KEYS.forEach(k => { const b = $(IDS[k]); if (b) b.onclick = () => setOpt(k, !opts()[k]); });
  TM.forEach((m, i) => { const b = $('dskT' + i); if (b) b.onclick = () => setOpt('tmode', m); });
  try { if (typeof applyTranslations === 'function') applyTranslations(); } catch (_) {}
  render();
  setInterval(render, 3000);   // the state can be replaced from outside (restore, undo)
  setTimeout(tick, 1200);
  /* part 20: the tab Edit -> DESK & MOUSE (ui4.js) uses these */
  /* part 23: the wheel through the host. Posting WM_MOUSEWHEEL to Chromium does not work on every build ("host sent 168, page got 0"), so the host keeps the turns
     and this loop asks for them (/__wheel is a long request): the page sends a wheel event to the element under the cursor and, when nobody stops it, scrolls the nearest scrollable parent. */
  let whSeq = -1, whRun = false, whInj = false;
  function scrollableUp(el, dy) {
    for (; el && el.nodeType === 1 && el !== document.documentElement; el = el.parentElement) {
      const oy = getComputedStyle(el).overflowY;
      if ((oy === 'auto' || oy === 'scroll' || oy === 'overlay') && el.scrollHeight > el.clientHeight + 1) {
        if (dy < 0 && el.scrollTop > 0) return el;
        if (dy > 0 && el.scrollTop + el.clientHeight < el.scrollHeight - 1) return el;
      }
    }
    return null;
  }
  function applyWheel(j) {
    const dpr = window.devicePixelRatio || 1, x = j.x / dpr, y = j.y / dpr, el = document.elementFromPoint(x, y); if (!el) return;
    const dy = -j.d / 120 * 100;   // one notch = 100 px, up = negative
    const ev = new WheelEvent('wheel', {bubbles: true, cancelable: true, composed: true, clientX: x, clientY: y, deltaX: 0, deltaY: dy, deltaMode: 0, ctrlKey: !!(j.k & 8), shiftKey: !!(j.k & 4)});
    wheelRecv++;
    if (!el.dispatchEvent(ev) || ev.ctrlKey) return;   // a handler took it (e.g. Ctrl + wheel changes the note size)
    const sc = scrollableUp(el, dy); if (sc) sc.scrollTop += dy;
  }
  function wheelLoop() {
    if (whRun) return; whRun = true;
    (function go() {
      if (!whInj || hostOld) { whRun = false; return; }
      fetch('/__wheel?since=' + whSeq, {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject(new Error('no'))).then(j => {
        const first = whSeq < 0; whSeq = j.s | 0;
        if (!first && j.d) { try { applyWheel(j); } catch (_) {} }
        go();
      }).catch(() => setTimeout(go, 800));
    })();
  }
  window.ydDesk = {opts, set: setOpt, wheelSeen: () => wheelRecv, mouseSeen: () => mouseRecv, refresh: () => { render(); lastRects = ''; tick(); }};
})();
