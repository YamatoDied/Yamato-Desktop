/* editor2.js - Yamato 2.0 settings (layout 9, editor2.css): titles, tabs, buttons and labels written in CAPS ("// КОЛЬОРИ Й ОФОРМЛЕННЯ")
   are shown in sentence case ("Кольори й оформлення") without the "// ". Short words that must stay as they are (ШІ, AI, GPU, YouTube ...) are kept.
   The original text is remembered, so another layout shows everything exactly as before. Only plain text elements are touched. */
(function () {
  'use strict';
  const OV = document.getElementById('editorOverlay'); if (!OV) return;
  const SH = OV.querySelector('.editor-shell'); if (!SH) return;
  const SEL = '.editor-tab,.ed-tg,.card-title,.subtab,.wide-btn,.switch-text b,.page-heading h2,.editor-title,.tpl-card strong,.mini-btn';
  const ACR = new Set(['ШІ', 'AI', 'GPU', 'CPU', 'RAM', 'RGB', 'FPS', 'HDR', 'USB', 'URL', 'API', 'EQ', 'OK', 'PC', 'ПК', 'UI', 'IP', 'YD', 'WE', 'LED', 'DPI', 'HEX', 'MP3', 'MP4', 'GIF', 'ID', 'APO', 'SSD', 'HDD']);   // stay in capitals
  const PROPER = {youtube: 'YouTube', spotify: 'Spotify', windows: 'Windows', linux: 'Linux', yamato: 'Yamato', nothing: 'Nothing', pixel: 'Pixel', ios: 'iOS', material: 'Material', telegram: 'Telegram', discord: 'Discord', steam: 'Steam', bluetooth: 'Bluetooth', ollama: 'Ollama', equalizer: 'Equalizer'};
  const on = () => SH.getAttribute('data-edlay') === '9';
  function sentence(t) {
    const s = t.replace(/^\s*\/\/\s*/, '');
    const letters = s.replace(/[^A-Za-zА-Яа-яІіЇїЄєҐґ]/g, '');
    if (letters.length < 2 || letters !== letters.toUpperCase()) return s;   // not CAPS: only the "// " goes
    let first = true;
    return s.replace(/[A-Za-zА-Яа-яІіЇїЄєҐґ'’0-9]+/g, w => {
      let out;
      if (ACR.has(w.toUpperCase())) out = w.toUpperCase();
      else if (PROPER[w.toLowerCase()]) out = PROPER[w.toLowerCase()];
      else out = first ? w.charAt(0).toUpperCase() + w.slice(1).toLowerCase() : w.toLowerCase();
      if (/[A-Za-zА-Яа-яІіЇїЄєҐґ]/.test(w)) first = false;
      return out;
    });
  }
  function fix(el) {
    if (el.children.length) {   // a label with an icon / a counter inside: only its own first text node
      const tn = [...el.childNodes].find(n => n.nodeType === 3 && n.nodeValue.trim()); if (!tn) return;
      if (on()) { if (tn._e2 === undefined || (tn.nodeValue !== tn._e2s)) { tn._e2 = tn.nodeValue; tn._e2s = sentence(tn.nodeValue); tn.nodeValue = tn._e2s; } }
      else if (tn._e2 !== undefined && tn.nodeValue === tn._e2s) { tn.nodeValue = tn._e2; tn._e2 = undefined; }
      return;
    }
    const t = el.textContent;
    if (on()) { if (el.dataset.e2s !== t) { const s = sentence(t); if (s !== t) { el.dataset.e2o = t; el.dataset.e2s = s; el.textContent = s; } } }
    else if (el.dataset.e2o !== undefined && t === el.dataset.e2s) { el.textContent = el.dataset.e2o; delete el.dataset.e2o; delete el.dataset.e2s; }
  }
  let busy = false;
  function run() { busy = true; try { SH.querySelectorAll(SEL).forEach(fix); } catch (_) {} busy = false; }
  let q = false;
  const mo = new MutationObserver(() => { if (busy || q) return; q = true; requestAnimationFrame(() => { q = false; run(); }); });
  mo.observe(SH, {childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: ['data-edlay']});
  run();
})();
