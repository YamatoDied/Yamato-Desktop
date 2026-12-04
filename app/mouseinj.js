'use strict';
/* Release 1.3 part 55 - THE MOUSE THROUGH THE HOST.
   The wallpaper sits behind the desktop icons, so the host (YamatoHost.cs) catches the mouse and posts it to the browser window. On some Edge / Chrome builds those posted
   messages never reach the page ("the wallpaper ignores everything unless it is fullscreen"). The wheel had the same problem and got a second way; this is the same idea for
   the mouse: the host keeps the events (move / press / release) and this page asks for them (/__mouse, a long request), then plays them to the element under the cursor.
   The host switches to this way by itself (AUTO) when it sent a batch and the page saw nothing; the tab DESK & MOUSE can force it.
   What is played: pointer + mouse events, hover in / out, focus on press, pointer capture (dragging widgets), click / double click / context menu, sliders (<input type=range>).
   The look of :hover / :active cannot be played (the browser sets it only for a real mouse), so in every CSS rule ":hover" becomes ":is(:hover,[data-ydh])" (same weight, :not(:hover)
   works too; the same for :active / [data-yda]) and the elements under the mouse wear the attribute.
   What cannot be played from a script: a drop-down list of <select> and the text caret position - the rest of the editor works. */
(function () {
  if (typeof HOST === 'undefined' || !HOST) return;
  const H = {'X-YD': '1'};
  let want = false, run = false, seq = -1, played = 0;
  let hover = null, pressEl = null, pressBtn = 0, capEl = null, rangeEl = null, rangeMoved = false, synth = false;
  let lastClickT = 0, lastClickX = -99, lastClickY = -99, btnMask = 0, path = [], pressPath = [];
  const FOCUSABLE = 'input,textarea,select,button,[contenteditable="true"],[contenteditable=""],[tabindex]';

  /* pointer capture made by the page's own handlers (setPointerCapture(e.pointerId)) while a played event is dispatched: a played pointer is not a real one,
     the browser would refuse it, so the capture is kept here and the next moves go to that element until the button is released */
  const spc = Element.prototype.setPointerCapture, rpc = Element.prototype.releasePointerCapture, hpc = Element.prototype.hasPointerCapture;
  Element.prototype.setPointerCapture = function (id) { if (synth) { capEl = this; return; } return spc.apply(this, arguments); };
  Element.prototype.releasePointerCapture = function (id) { if (synth) { if (capEl === this) capEl = null; return; } return rpc.apply(this, arguments); };
  Element.prototype.hasPointerCapture = function (id) { if (synth) return capEl === this; return hpc.apply(this, arguments); };

  function base(x, y, btn, keys, buttons) {
    return {bubbles: true, cancelable: true, composed: true, view: window, clientX: x, clientY: y, screenX: x, screenY: y,
      button: btn === 2 ? 2 : btn === 3 ? 1 : 0, buttons: buttons, ctrlKey: !!(keys & 8), shiftKey: !!(keys & 4), detail: 1};
  }
  function fire(el, kind, type, x, y, btn, keys, extra) {
    if (!el || !el.dispatchEvent) return true;
    const init = Object.assign(base(x, y, btn, keys, btnMask), extra || {});
    let ev;
    try {
      if (kind === 'p') { init.pointerId = 1; init.pointerType = 'mouse'; init.isPrimary = true; init.width = 1; init.height = 1; init.pressure = btnMask ? 0.5 : 0; ev = new PointerEvent(type, init); }
      else ev = new MouseEvent(type, init);
    } catch (_) { return true; }
    ev.ydSynth = true;   // deskclick.js treats a played press like a real one
    const was = synth; synth = true;
    let ok = true;
    try { ok = el.dispatchEvent(ev); } catch (_) {}
    synth = was;
    return ok;
  }
  const chain = el => { const a = []; for (; el && el.nodeType === 1; el = el.parentElement) a.push(el); return a; };   // the element first, then its parents
  /* like the browser: out / over bubble from the element itself; leave goes to every parent that was left (from the inside out), enter to every new one (from the outside in) */
  function setHover(el, x, y, keys) {
    if (el === hover) return;
    const old = hover; hover = el; if (!old) twins();
    const np = chain(el), left = path.filter(e => np.indexOf(e) < 0), came = np.filter(e => path.indexOf(e) < 0).reverse(); path = np;
    mark(left, 'data-ydh', false); mark(came, 'data-ydh', true);
    if (old && old.isConnected) {
      const o = {relatedTarget: el}; fire(old, 'p', 'pointerout', x, y, 1, keys, o); fire(old, 'm', 'mouseout', x, y, 1, keys, o);
    }
    const lo = {bubbles: false, cancelable: false, relatedTarget: el}, en = {bubbles: false, cancelable: false, relatedTarget: old};
    left.forEach(e => { if (e.isConnected) { fire(e, 'p', 'pointerleave', x, y, 1, keys, lo); fire(e, 'm', 'mouseleave', x, y, 1, keys, lo); } });
    if (el) {
      const o = {relatedTarget: old}; fire(el, 'p', 'pointerover', x, y, 1, keys, o); fire(el, 'm', 'mouseover', x, y, 1, keys, o);
      came.forEach(e => { fire(e, 'p', 'pointerenter', x, y, 1, keys, en); fire(e, 'm', 'mouseenter', x, y, 1, keys, en); });
    }
  }
  function setPress(el) { mark(pressPath, 'data-yda', false); pressPath = chain(el); mark(pressPath, 'data-yda', true); }
  function mark(list, at, on) { list.forEach(e => { if (e !== document.body && e !== document.documentElement && e.id !== 'wallpaper') e.toggleAttribute(at, on); }); }   // not the page itself: that restyles all 7000 elements (15 ms)
  /* the rules above; a style sheet (or rule) that comes later gets it when the mouse comes to the page the next time */
  const done = new WeakMap(), RE = /(?<!:is\():(hover|active)\b/g;
  function twin(rules) {
    for (let i = 0; i < rules.length; i++) {
      const r = rules[i];
      if (r.selectorText && r.selectorText.search(RE) >= 0) r.selectorText = r.selectorText.replace(RE, (m, k) => ':is(' + m + ',[data-yd' + k[0] + '])');   // (a selector the browser does not accept is left as it was)
      if (r.cssRules && r.cssRules.length) twin(r.cssRules);
    }
  }
  function twins() {
    for (const sh of document.styleSheets) { let n; try { n = sh.cssRules; } catch (_) { continue; } if (done.get(sh) === n.length) continue; twin(n); done.set(sh, n.length); }
  }
  /* the cursor of the element under the mouse: the host shows it (the desktop in front of the page would always show the arrow) */
  let curSent = '';
  function cursorOf(el) {
    if (!el || el.nodeType !== 1) return '';
    let c = getComputedStyle(el).cursor.split(',').pop().trim();
    if (c === 'auto') c = el.matches('textarea,input:not([type=range]):not([type=checkbox]):not([type=radio]):not([type=button]):not([type=submit]):not([type=color]):not([type=file])') || el.isContentEditable ? 'text' : '';
    return c === 'default' || c === 'none' ? '' : c;
  }
  function sendCursor(el) { const c = cursorOf(el); if (c === curSent) return; curSent = c; fetch('/__cursor', {method: 'POST', headers: H, body: c}).catch(() => {}); }
  document.addEventListener('pointerover', e => sendCursor(e.target), {capture: true, passive: true});
  document.addEventListener('pointerout', e => { if (!e.relatedTarget) sendCursor(null); }, {capture: true, passive: true});
  ['pointerdown', 'pointerup'].forEach(n => document.addEventListener(n, e => requestAnimationFrame(() => sendCursor(capEl || document.elementFromPoint(e.clientX, e.clientY))), {capture: true, passive: true}));
  function rangeSet(el, x, final) {
    const r = el.getBoundingClientRect(), min = parseFloat(el.min || '0'), max = parseFloat(el.max || '100'), step = parseFloat(el.step || '1') || 1;
    const pad = Math.min(8, r.width / 4), f = Math.max(0, Math.min(1, (x - r.left - pad) / Math.max(1, r.width - pad * 2)));
    let v = min + f * (max - min); v = min + Math.round((v - min) / step) * step; v = Math.max(min, Math.min(max, v));
    const nv = String(+v.toFixed(6));
    if (el.value !== nv) { el.value = nv; rangeMoved = true; el.dispatchEvent(new Event('input', {bubbles: true})); }
    if (final && rangeMoved) { rangeMoved = false; el.dispatchEvent(new Event('change', {bubbles: true})); }
  }
  function target(x, y) { return capEl && capEl.isConnected ? capEl : (document.elementFromPoint(x, y) || document.body); }
  function onMove(x, y, keys) {
    if (x < 0 || y < 0) { setHover(null, 0, 0, keys); return; }   // the mouse left the page
    if (rangeEl) { rangeSet(rangeEl, x, false); return; }
    const t = target(x, y);
    if (!capEl) setHover(t, x, y, keys);
    fire(t, 'p', 'pointermove', x, y, 1, keys);
    fire(t, 'm', 'mousemove', x, y, 1, keys);
  }
  function onDown(btn, x, y, keys) {
    const bit = btn === 1 ? 1 : btn === 2 ? 2 : 4; btnMask |= bit;
    const t = target(x, y); setHover(capEl ? hover : t, x, y, keys);
    pressEl = t; pressBtn = btn; setPress(t);
    const okP = fire(t, 'p', 'pointerdown', x, y, btn, keys);
    const okM = fire(t, 'm', 'mousedown', x, y, btn, keys);
    if (btn === 1 && okP !== false && okM !== false) {
      if (t.matches && t.matches('input[type=range]') && !t.disabled) { rangeEl = t; rangeMoved = false; try { t.focus({preventScroll: true}); } catch (_) {} rangeSet(t, x, false); return; }
      const f = t.closest ? t.closest(FOCUSABLE) : null;   // a real press moves the focus (or takes it away from a text field)
      try { if (f && !f.disabled) f.focus({preventScroll: true}); else if (document.activeElement && document.activeElement !== document.body && document.activeElement.blur) document.activeElement.blur(); } catch (_) {}
    }
    if (btn === 2) fire(t, 'm', 'contextmenu', x, y, 2, keys, {buttons: 0});
  }
  function onUp(btn, x, y, keys) {
    const bit = btn === 1 ? 1 : btn === 2 ? 2 : 4; btnMask &= ~bit; setPress(null);
    if (rangeEl && btn === 1) { const r = rangeEl; rangeEl = null; rangeSet(r, x, true); pressEl = null; return; }
    const t = target(x, y);
    fire(t, 'p', 'pointerup', x, y, btn, keys);
    fire(t, 'm', 'mouseup', x, y, btn, keys);
    if (capEl && btn === pressBtn) { const c = capEl; capEl = null; try { c.dispatchEvent(new Event('lostpointercapture')); } catch (_) {} }
    if (btn === 1 && pressEl) {
      let a = pressEl; while (a && !a.contains(t)) a = a.parentElement;   // like the browser: the click goes to the common ancestor of the press and the release
      if (a) {
        fire(a, 'm', 'click', x, y, 1, keys, {buttons: 0});
        const now = performance.now();
        if (now - lastClickT < 450 && Math.abs(x - lastClickX) < 6 && Math.abs(y - lastClickY) < 6) { fire(a, 'm', 'dblclick', x, y, 1, keys, {detail: 2, buttons: 0}); lastClickT = 0; }
        else { lastClickT = now; lastClickX = x; lastClickY = y; }
      }
    }
    pressEl = null;
    if (!btnMask) { capEl = null; setHover(document.elementFromPoint(x, y), x, y, keys); }
  }
  /* the batch from the host: "type,button,x,y,keys;..." (x, y in device pixels of the page) */
  function play(q) {
    const dpr = window.devicePixelRatio || 1;
    q.split(';').forEach(it => {
      const f = it.split(','); if (f.length < 5) return;
      const x = (+f[2]) / dpr, y = (+f[3]) / dpr, keys = +f[4] | 0, btn = +f[1] | 0;
      played++;
      try { if (f[0] === 'm') onMove(x, y, keys); else if (f[0] === 'd') onDown(btn, x, y, keys); else if (f[0] === 'u') onUp(btn, x, y, keys); } catch (_) {}
    });
  }
  function loop() {
    if (run) return; run = true;
    (function go() {
      if (!want) { run = false; return; }
      fetch('/__mouse?mon=' + MON + '&since=' + seq, {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject(new Error('no'))).then(j => {
        const first = seq < 0; seq = j.s | 0;
        if (!first && j.q) play(j.q);
        go();
      }).catch(() => setTimeout(go, 800));
    })();
  }
  /* deskclick.js says whether the host keeps the mouse (host AUTO decided so, or the tab DESK & MOUSE forces it) */
  window.ydMouseInj = on => { on = !!on; if (on === want) return; want = on; if (!on) { setHover(null, -1, -1, 0); setPress(null); capEl = null; rangeEl = null; btnMask = 0; } else { twins(); loop(); } };
  window.ydMouseInjStat = () => ({on: want, played});
  window.ydMouseInjPlay = play;   // for tests
})();
