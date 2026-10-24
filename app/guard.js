/* YD Release 1.1 part 7: the wallpaper page must never turn into a browser.
   Nothing the user types, pastes, drops, selects or clicks (chat, AI answers, notes, links) may open another page or window.
   Loaded first, before every other script. Only the update buttons may open a page, and they go through the host (/__update/open). */
(function () {
  'use strict';
  const stop = e => { try { e.preventDefault(); } catch (_) {} };
  /* 1. no links, no forms, no new windows */
  try { window.open = function () { return null; }; } catch (_) {}
  document.addEventListener('click', e => {
    const a = e.target && e.target.closest ? e.target.closest('a[href], area[href]') : null;
    if (a) { stop(e); e.stopPropagation(); }
  }, true);
  document.addEventListener('auxclick', stop, true);          // middle click on a link = new tab
  document.addEventListener('submit', e => { stop(e); e.stopPropagation(); }, true);
  /* 2. no right-click menu (it has "Search the web", "Open link", "Copy link"...) */
  document.addEventListener('contextmenu', stop, true);
  /* 3. no dragging of text / links / files onto the page (a dropped link or file opens in the window) */
  ['dragstart', 'dragenter', 'dragover', 'drop'].forEach(n => window.addEventListener(n, stop, true));
  /* 4. keys that open or navigate: address bar, new tab / window, open file, history, search, view source, print, save */
  document.addEventListener('keydown', e => {
    const k = String(e.key || '').toLowerCase(), c = e.ctrlKey || e.metaKey;
    if (c && !e.altKey && ['l', 'k', 'e', 't', 'n', 'o', 'u', 'p', 's', 'j', 'h', 'd', 'g'].includes(k) && !(e.shiftKey && k === 'z')) { stop(e); return; }
    if (c && e.shiftKey && ['n', 't', 'o', 'b', 'delete', 'j', 'i', 'c'].includes(k)) { stop(e); return; }
    if (e.altKey && (k === 'arrowleft' || k === 'arrowright' || k === 'home' || k === 'd')) { stop(e); return; }
    if (['f6', 'f10', 'f11', 'f12', 'browserback', 'browserforward', 'browserhome', 'browsersearch', 'browserfavorites'].includes(k)) { stop(e); return; }
    if (k === 'backspace' && !/^(input|textarea)$/i.test((e.target && e.target.tagName) || '') && !(e.target && e.target.isContentEditable)) { stop(e); }
  }, true);
  /* 5. mouse "back" / "forward" buttons */
  ['mouseup', 'mousedown', 'pointerup', 'pointerdown'].forEach(n => window.addEventListener(n, e => { if (e.button === 3 || e.button === 4) { stop(e); e.stopPropagation(); } }, true));
  /* 6. the history holds only this page: Back has nowhere to go */
  try {
    window.history.replaceState({yd: 1}, '', location.href);
    window.history.pushState({yd: 2}, '', location.href);
    window.addEventListener('popstate', () => { try { window.history.pushState({yd: 2}, '', location.href); } catch (_) {} });
  } catch (_) {}
  /* 7. the page itself must not be navigated by script (location.assign / href = ...) - if something still leaves, come back */
  window.addEventListener('pageshow', () => {
    try {
      const ok = location.protocol === 'file:' || (location.hostname === '127.0.0.1' && /\/(index|spinner-window)\.html$|\/$/.test(location.pathname));
      if (!ok) location.replace('index.html' + (window.YD_MON ? '?mon=' + window.YD_MON : ''));
    } catch (_) {}
  });
})();
