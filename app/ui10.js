/* ui10.js - Release 1.4 part 34: the SETTINGS WINDOW LAYOUTS (looks: ui10.css). state.ed.ly = 0..8, written to data-edlay on .editor-shell.
   Also builds the two extra controls that layouts 7 (MENU) and 8 (PAGER) need, and the chooser card in the EDITOR WINDOW tab. Nothing here changes what a tab does. */
(function () {
  'use strict';
  const OV = document.getElementById('editorOverlay'); if (!OV || typeof state === 'undefined') return;
  const SH = OV.querySelector('.editor-shell'), TABS = SH && SH.querySelector('.editor-tabs'), HEAD = SH && SH.querySelector('.editor-head'); if (!SH || !TABS || !HEAD) return;
  const UA = () => !(state.uiLang === 'EN'), L = (u, e) => UA() ? u : e, N = 10;   // 2.0: layout 9 = "Yamato 2.0" (editor2.css), the default
  const ed = () => (state.ed && typeof state.ed === 'object') ? state.ed : (state.ed = {});
  const cur = () => { const v = ed().ly | 0; return v >= 0 && v < N ? v : 0; };
  const mk = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
  const NAMES = [['КЛАСИЧНИЙ', 'CLASSIC', 'Бокова панель зліва, вкладки по групах (як було)', 'Left side bar with groups (as it was)'],
    ['ВЕРХНЯ СМУГА', 'TOP STRIP', 'Вкладки-таблетки в один ряд під заголовком', 'Pill tabs in one row under the title'],
    ['ПРАВА ПАНЕЛЬ', 'RIGHT PANEL', 'Панель справа, заголовок дзеркально', 'Bar on the right, title mirrored'],
    ['РЕЙКА', 'RAIL', 'Вузька колонка тільки зі значками', 'Slim column with icons only'],
    ['ДОК', 'DOCK', 'Значки з підписами внизу вікна', 'Icons with captions at the bottom'],
    ['ПЛИТКИ', 'TILES', 'Великі плитки у дві колонки', 'Big tiles in two columns'],
    ['ПЛАВАЮЧІ КАРТКИ', 'FLOATING CARDS', 'Заголовок, вкладки й сторінка окремими картками', 'Title, tabs and page as separate cards'],
    ['МЕНЮ', 'MENU', 'Одна кнопка відкриває сітку всіх вкладок', 'One button opens a grid of all tabs'],
    ['ГОРТАННЯ', 'PAGER', 'Стрілки ‹ НАЗВА › у заголовку, без списку вкладок', 'Arrows ‹ NAME › in the title, no tab list']];
  /* a tiny drawing of each layout: [kind, left, top, width, height] in % (h = title, t = tabs, p = page) */
  const PV = [
    [['h', 4, 4, 92, 6], ['t', 4, 18, 20, 74], ['p', 28, 18, 68, 74]],
    [['h', 4, 4, 92, 6], ['t', 4, 16, 92, 10], ['p', 4, 30, 92, 62]],
    [['h', 4, 4, 92, 6], ['t', 76, 18, 20, 74], ['p', 4, 18, 68, 74]],
    [['h', 4, 4, 92, 6], ['t', 4, 18, 8, 74], ['p', 16, 18, 80, 74]],
    [['h', 4, 4, 92, 6], ['p', 4, 16, 92, 54], ['t', 4, 74, 92, 18]],
    [['h', 4, 4, 92, 6], ['t', 4, 18, 13, 16], ['t', 19, 18, 13, 16], ['t', 4, 38, 13, 16], ['t', 19, 38, 13, 16], ['t', 4, 58, 13, 16], ['t', 19, 58, 13, 16], ['p', 36, 18, 60, 74]],
    [['h', 4, 4, 92, 8], ['t', 4, 18, 18, 74], ['p', 26, 18, 70, 74]],
    [['h', 4, 4, 92, 6], ['t', 4, 14, 24, 8], ['p', 4, 26, 92, 66], ['t', 4, 26, 10, 10], ['t', 16, 26, 10, 10], ['t', 28, 26, 10, 10], ['t', 40, 26, 10, 10]],
    [['h', 4, 4, 92, 6], ['t', 30, 14, 8, 8], ['t', 40, 14, 20, 8], ['t', 62, 14, 8, 8], ['p', 4, 26, 92, 66]]];

  // 2.0: the new default look of the settings (editor2.css): a side bar like Windows 11 / macOS settings, big page titles, calm cards
  NAMES.push(['YAMATO 2.0', 'YAMATO 2.0', 'Нові налаштування: бічна панель, великі заголовки, спокійні картки', 'The new settings: side bar, big titles, calm cards']);
  PV.push([['t', 4, 4, 24, 88], ['h', 32, 8, 40, 8], ['p', 32, 24, 64, 30], ['p', 32, 58, 64, 30]]);
  if (!ed().v2) { ed().v2 = 1; ed().ly = 9; try { if (typeof save === 'function') save(); } catch (_) {} }   // everybody moves to the new look once (can be changed back in EDITOR WINDOW)

  /* ---- the extra controls: [<] [ current tab v ] [>] in the title ---- */
  const nav = mk('div', 'ed-nav'), bp = mk('button', 'ed-np', '\u2039'), bc = mk('button', 'ed-cur'), bn = mk('button', 'ed-np', '\u203A');
  [bp, bc, bn].forEach(b => b.type = 'button'); bp.setAttribute('aria-label', 'Previous tab'); bn.setAttribute('aria-label', 'Next tab');
  nav.append(bp, bc, bn); HEAD.insertBefore(nav, HEAD.querySelector('.header-actions'));
  const tabs = () => [...TABS.querySelectorAll('.editor-tab')].filter(b => getComputedStyle(b).display !== 'none');
  const active = () => TABS.querySelector('.editor-tab.active');
  function step(d) { const a = tabs(), i = a.indexOf(active()); if (!a.length) return; a[(i + d + a.length) % a.length].click(); }
  bp.onclick = e => { e.stopPropagation(); step(-1); }; bn.onclick = e => { e.stopPropagation(); step(1); };
  const menu = o => SH.classList.toggle('ed-menu-open', o === undefined ? !SH.classList.contains('ed-menu-open') : !!o);
  bc.onclick = e => { e.stopPropagation(); if (cur() === 7) menu(); };
  TABS.addEventListener('click', e => { if (e.target.closest('.editor-tab')) menu(false); });
  document.addEventListener('click', e => { if (SH.classList.contains('ed-menu-open') && !e.target.closest('.editor-tabs,.ed-nav')) menu(false); });
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && SH.classList.contains('ed-menu-open')) { e.stopPropagation(); e.preventDefault(); menu(false); } }, true);
  document.addEventListener('keydown', e => { if (cur() === 8 && OV.classList.contains('open') && e.altKey && (e.key === 'ArrowLeft' || e.key === 'ArrowRight')) { e.preventDefault(); step(e.key === 'ArrowLeft' ? -1 : 1); } });

  function paintNav() {
    const a = active(); bc.querySelector('span') || bc.append(mk('span'));
    const t = a ? a.textContent.trim() : ''; const s = bc.querySelector('span'); if (s.textContent !== t) s.textContent = t;
    if (a) { const ic = getComputedStyle(a).getPropertyValue('--ic'); if (ic) bc.style.setProperty('--ic', ic); }
    bp.title = L('Попередня вкладка (Alt+←)', 'Previous tab (Alt+←)'); bn.title = L('Наступна вкладка (Alt+→)', 'Next tab (Alt+→)');
  }
  function paintTitles() { const on = cur() === 3; TABS.querySelectorAll('.editor-tab').forEach(b => { const t = b.textContent.trim(); if (on) { if (b.title !== t) b.title = t; } else if (b.title) b.removeAttribute('title'); }); }

  function apply() {
    const v = cur(); if (SH.getAttribute('data-edlay') !== String(v)) SH.setAttribute('data-edlay', String(v));
    if (v !== 7) menu(false);
    paintNav(); paintTitles();
    document.querySelectorAll('.ed-ly').forEach(b => { const on = +b.dataset.i === v; b.classList.toggle('active', on); b.setAttribute('aria-pressed', String(on)); });
  }
  window.edLayApply = apply;
  try { new MutationObserver(() => { paintNav(); paintTitles(); }).observe(TABS, {subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['class', 'style']}); } catch (_) {}

  /* ---- the chooser card in the EDITOR WINDOW tab ---- */
  function card() {
    const c = mk('div', 'layout-card move-card ed-lys-card');
    c.append(mk('div', 'card-title', L('РОЗТАШУВАННЯ НАЛАШТУВАНЬ', 'SETTINGS LAYOUT')), mk('p', '', L('Де стоять вкладки й кнопки і як між ними перемикатися. Зміна діє одразу, вміст вкладок той самий.', 'Where the tabs and buttons stand and how you switch between them. It applies at once; the content of the tabs is the same.')));
    const g = mk('div', 'ed-lys');
    NAMES.forEach((n, i) => {
      const b = mk('button', 'ed-ly'); b.type = 'button'; b.dataset.i = i;
      const pv = mk('span', 'ly-pv'); PV[i].forEach(r => { const x = mk('i', r[0]); x.style.cssText = 'left:' + r[1] + '%;top:' + r[2] + '%;width:' + r[3] + '%;height:' + r[4] + '%'; pv.append(x); });
      b.append(pv, mk('b', '', (i + 1) + '. ' + n[UA() ? 0 : 1]), mk('small', '', n[UA() ? 2 : 3]));
      b.onclick = () => { ed().ly = i; if (typeof save === 'function') save(); apply(); };
      g.append(b);
    });
    c.append(g); return c;
  }
  function ensureCard() {
    const root = document.getElementById('edWinRoot'); if (!root || root.querySelector('.ed-lys-card')) return;
    const c = card(), head = root.querySelector('.page-heading'); if (head && head.nextSibling) root.insertBefore(c, head.nextSibling); else root.append(c);
    apply();
  }
  const root = document.getElementById('edWinRoot');
  if (root) { try { new MutationObserver(ensureCard).observe(root, {childList: true}); } catch (_) {} ensureCard(); }
  document.addEventListener('yd-state', apply);
  const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); const o = document.querySelector('.ed-lys-card'); if (o) o.remove(); ensureCard(); apply(); return r; };
  apply();
})();
