/* ui3.js - Release 1.1 part 12 (loaded after ui2.js)
   - editor tabs: grouped side bar (order + group captions); the icons are drawn by ui3.css
   - search: behind the magnifier button in the head (Ctrl+F opens it too)
   - WIDGETS tab: clean names + icons of the tiles
   - every slider gets the filled part of its track (--p) */
(function () {
  'use strict';
  const OV = document.getElementById('editorOverlay');
  if (!OV) return;
  const $ = id => document.getElementById(id);
  const lang = () => (typeof state !== 'undefined' && state && state.uiLang === 'EN') ? 1 : 0;

  /* ---------- 1) side bar ---------- */
  const GROUPS = [
    {n: ['РОБОЧИЙ СТІЛ', 'DESKTOP'], t: ['layout', 'desk', 'hotkeys', 'widgets', 'workshop', 'music', 'clock']},
    {n: ['ВИГЛЯД', 'LOOK'], t: ['style', 'effects', 'snow', 'sound', 'edges', 'presets']},
    {n: ['РОЗУМНЕ', 'SMART'], t: ['ai', 'chat', 'auto']},
    {n: ['ПРОГРАМА', 'APP'], t: ['perf', 'system', 'edwin', 'about']}
  ];
  const tabsEl = document.querySelector('.editor-tabs');
  const tabBtn = k => tabsEl.querySelector('.editor-tab[data-tab="' + k + '"]');
  function buildTabs() {
    if (!tabsEl) return;
    const seen = new Set();
    GROUPS.forEach((g, i) => {
      let lab = tabsEl.querySelector('.ed-tg[data-g="' + i + '"]');
      if (!lab) { lab = document.createElement('div'); lab.className = 'ed-tg'; lab.dataset.g = i; }
      const tx = g.n[lang()]; if (lab.textContent !== tx) lab.textContent = tx;
      tabsEl.appendChild(lab);
      g.t.forEach(k => { const b = tabBtn(k); if (b) { tabsEl.appendChild(b); seen.add(b); } });
    });
    tabsEl.querySelectorAll('.editor-tab').forEach(b => { if (!seen.has(b)) tabsEl.appendChild(b); });
    fixGroups();
  }
  function fixGroups() {
    if (!tabsEl) return;
    GROUPS.forEach((g, i) => {
      const lab = tabsEl.querySelector('.ed-tg[data-g="' + i + '"]'); if (!lab) return;
      const any = g.t.some(k => { const b = tabBtn(k); return b && getComputedStyle(b).display !== 'none'; });
      if (lab.hidden === any) lab.hidden = !any;
    });
  }

  /* ---------- 2) search behind the magnifier ---------- */
  function searchOpen(on) {
    OV.classList.toggle('ed-search-on', !!on);
    const inp = $('edSearch'); if (!inp) return;
    if (on) { inp.focus(); inp.select(); }
    else if (inp.value) { inp.value = ''; inp.dispatchEvent(new Event('input')); inp.blur(); }
  }
  function buildSearch() {
    const act = document.querySelector('.editor-head .header-actions'); if (!act || $('edSearchBtn')) return;
    const b = document.createElement('button'); b.id = 'edSearchBtn'; b.type = 'button'; b.className = 'ed-sbtn';
    b.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5"/><path d="M15.5 15.5L21 21"/></svg>';
    b.onclick = () => searchOpen(!OV.classList.contains('ed-search-on'));
    act.insertBefore(b, act.firstChild);
    const inp = $('edSearch');
    if (inp) inp.addEventListener('keydown', e => { if (e.key === 'Escape') searchOpen(false); });
  }
  function searchLabels() { const b = $('edSearchBtn'); if (b) b.title = lang() ? 'Search settings (Ctrl+F)' : 'Пошук налаштувань (Ctrl+F)'; }
  document.addEventListener('keydown', e => {
    if (e.ctrlKey && !e.altKey && !e.shiftKey && (e.key === 'f' || e.key === 'F') && OV.classList.contains('open')) { e.preventDefault(); searchOpen(true); }
  });

  /* ---------- 3) widget tiles: names + icons ---------- */
  const WN = {
    notesPanel: ['Нотатки', 'Notes', '✎'], aiPanel: ['ШІ-помічник', 'AI assistant', '✦'], progressPanel: ['Прогрес', 'Progress', '%'],
    sysPanel: ['Система', 'System', '▤'], mediaPanel: ['Плеєр WE', 'WE Player', '▶'], musicw: ['Музика', 'Music', '♪'], pct: ['Заряд', 'Battery', '⚡'],
    mediaHub: ['Медіа-хаб', 'Media Hub', '⏯'], cal: ['Календар', 'Calendar', '▦'], rem: ['Нагадування', 'Reminders', '◉'], face: ['Циферблат', 'Clock face', '◷'], rings: ['Комп’ютер', 'Computer', '◎'], nowp: ['Зараз грає', 'Now playing', '♫'], wxsq: ['Погода (квадрат)', 'Weather (square)', '☁'], batr: ['Батареї', 'Batteries', '⚡'], act: ['Активність', 'Activity', '▤'],
    wk1: ['Мій віджет 1', 'My widget 1', '✚'], wk2: ['Мій віджет 2', 'My widget 2', '✚'], wk3: ['Мій віджет 3', 'My widget 3', '✚'], wk4: ['Мій віджет 4', 'My widget 4', '✚'],
    timer: ['Таймер', 'Timer', '⏱'], daily: ['Щоденні задачі', 'Daily tasks', '✓'], calc: ['Калькулятор', 'Calculator', '='], weather: ['Погода', 'Weather', '☀'], chaos: ['Хаос', 'Chaos', '☠']
  };
  const sentence = s => {
    s = s.replace(/^\s*\/\/\s*/, '').trim();
    if (s && s === s.toUpperCase() && s !== s.toLowerCase()) { s = s.toLowerCase(); s = s.charAt(0).toUpperCase() + s.slice(1); }
    return s;
  };
  function nameTiles() {
    const pg = document.querySelector('.editor-page[data-page="widgets"]'); if (!pg) return;
    pg.querySelectorAll('.layout-card.acc').forEach(card => {
      const title = card.firstElementChild; if (!title || !title.classList.contains('card-title')) return;
      const wk = card.dataset.wkey, nm = wk && WN[wk];
      const first = title.firstChild; if (!first || first.nodeType !== 3) return;
      const want = nm ? nm[lang()] : sentence(first.nodeValue);
      if (first.nodeValue !== want) first.nodeValue = want;
      const ic = nm ? nm[2] : '⚙'; if (title.dataset.ic !== ic) title.dataset.ic = ic;
    });
  }
  let ot = 0;
  const pagesEl = document.querySelector('.editor-pages');
  if (pagesEl && window.MutationObserver) {
    const obs = new MutationObserver(() => { clearTimeout(ot); ot = setTimeout(() => { nameTiles(); obs.takeRecords(); }, 90); });
    obs.observe(pagesEl, {subtree: true, childList: true, characterData: true});
  }

  /* ---------- 4) sliders: filled part of the track ---------- */
  function fillRange(i) {
    const mn = +i.min || 0, mx = i.max === '' ? 100 : +i.max, v = +i.value, p = mx > mn ? Math.max(0, Math.min(100, (v - mn) / (mx - mn) * 100)) : 0, t = p.toFixed(1) + '%';
    if (i._p3 !== t) { i._p3 = t; i.style.setProperty('--p', t); i.style.setProperty('--pn', String(p / 100)); }
  }
  const fillAll = () => document.querySelectorAll('input[type=range]:not(.mw-range)').forEach(fillRange);
  document.addEventListener('input', e => { const t = e.target; if (t && t.type === 'range' && !t.classList.contains('mw-range')) fillRange(t); }, true);

  function build() { buildTabs(); buildSearch(); searchLabels(); nameTiles(); fillAll(); }
  const prev = window.aiOnTranslate;
  window.aiOnTranslate = function () { if (prev) prev.apply(this, arguments); setTimeout(build, 120); };
  build();
  setInterval(() => { if (OV.classList.contains('open')) { fixGroups(); fillAll(); nameTiles(); } }, 700);
  const cl = $('closeEditor'); if (cl) cl.addEventListener('click', () => OV.classList.remove('ed-search-on'));
})();
