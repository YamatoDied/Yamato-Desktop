/* ui5.js - Release 1.3 part 23 (loaded after ui4.js)
   - "?" button in the head of the Edit window: show / hide ALL explanations (by default every hint is one line, see ui5.css)
   - rarely used cards of the MINING tab start folded (once, the choice is remembered by ui2.js afterwards) */
(function () {
  'use strict';
  const OV = document.getElementById('editorOverlay');
  if (!OV) return;
  const LSK = 'yd.ui5';
  const lang = () => (typeof state !== 'undefined' && state && state.uiLang === 'EN') ? 1 : 0;
  const S = {hints: 0, folded: {}};
  try {
    const j = JSON.parse(localStorage.getItem(LSK) || '{}');
    if (j && typeof j === 'object') { S.hints = j.hints ? 1 : 0; if (j.folded && typeof j.folded === 'object') S.folded = j.folded; }
  } catch (_) {}
  const sv = () => { try { localStorage.setItem(LSK, JSON.stringify(S)); } catch (_) {} };

  function paintHints() {
    OV.classList.toggle('ed-hints-on', !!S.hints);
    const b = document.getElementById('edHintBtn');
    if (b) b.title = lang() ? (S.hints ? 'Hide explanations' : 'Show all explanations') : (S.hints ? 'Сховати пояснення' : 'Показати всі пояснення');
  }
  function buildBtn() {
    const act = document.querySelector('.editor-head .header-actions');
    if (!act || document.getElementById('edHintBtn')) return;
    const b = document.createElement('button');
    b.id = 'edHintBtn'; b.type = 'button'; b.className = 'ed-sbtn ed-hbtn'; b.textContent = '?';
    b.onclick = () => { S.hints = S.hints ? 0 : 1; sv(); paintHints(); };
    const sb = document.getElementById('edSearchBtn');
    act.insertBefore(b, sb ? sb.nextSibling : act.firstChild);
    paintHints();
  }

  const FOLD = ['mnInstallCard', 'mnGpuCard', 'mnAfkCard', 'mnApCard', 'mnAdvCard'];
  function foldDefaults() {
    FOLD.forEach(id => {
      if (S.folded[id]) return;
      const c = document.getElementById(id);
      if (!c || !c.classList.contains('acc')) return;   // ui2.js has not made it foldable yet: try again later
      S.folded[id] = 1; sv();
      if (c.classList.contains('open')) { const t = c.firstElementChild; if (t) t.click(); }
    });
  }

  /* 1.3.36: tooltip with the full text + click to open one hint (no hover layout jumps, see ui5.css) */
  const HSEL = '.ex-hint:not(.mn-err):not(.keep),.switch-text>small,.mx-hint,.page-heading p,.layout-card>p:not(.ex-hint):not(.mn-err):not(.keep)';
  function tipHints() {
    const pg = OV.querySelector('.editor-page.active') || OV;
    pg.querySelectorAll(HSEL).forEach(h => {
      const t = (h.textContent || '').trim();
      if (h._yt === t) return;
      h._yt = t;
      if (t.length > 40) { h.title = t; h.classList.add('ed-clamped'); } else { h.removeAttribute('title'); h.classList.remove('ed-clamped'); }
    });
  }
  OV.addEventListener('click', e => {
    const h = e.target.closest ? e.target.closest(HSEL) : null;
    if (h && OV.contains(h) && h.classList.contains('ed-clamped')) h.classList.toggle('ed-open');
  });
  setInterval(() => {
    try { if (!OV.classList.contains('open')) return; buildBtn(); paintHints(); foldDefaults(); tipHints(); } catch (_) {}
  }, 1000);
  buildBtn(); paintHints();
})();
