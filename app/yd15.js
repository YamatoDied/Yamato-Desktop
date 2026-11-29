/* yd15.js - Release 1.5: widget FAMILIES (looks in yd15.css). state.ys: 0 classic, 1 iOS, 2 Material You (Pixel), 3 Nothing.
   - puts html[data-ys] in sync with the state (also after another monitor or an undo changed it)
   - the families have their own headers: the "// " in front of a widget title is hidden while a family is on (restored for classic)
   - a picker card at the top of the WIDGETS tab */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const UA = () => state.uiLang === 'UA';
  const FAM = [
    ['Класичний', 'Classic', 'Скло і рамки, як було', 'Glass and frames, as before', '12:30'],
    ['iOS', 'iOS', 'Матове скло, великі заокруглення', 'Frosted glass, big round corners', '12:30'],
    ['Pixel', 'Pixel', 'Material You: кольори від акценту', 'Material You: tones from the accent', '12:30'],
    ['Nothing', 'Nothing', 'Чорний, моно, крапкові цифри', 'Black, mono, dot-matrix digits', '12:30'],
    ['Yamato 2.0', 'Yamato 2.0', 'Як острів: глибоке скло, тонкі смужки', 'Like the Island: deep glass, thin glowing bars', '12:30']
  ];
  const HEADS = '.panel-head>span:first-child,.tw-head>span:first-child,.dw-head>span:first-child,.cl-head>span:first-child,.pw-head>span:first-child,.wt-head>span:first-child,.ch-head>span:first-child';

  function heads() {   // "// NOTES" -> "NOTES" while a family is on; the original text comes back for classic
    const on = (state.ys | 0) > 0;
    document.querySelectorAll(HEADS).forEach(function (el) {
      if (el.children.length) return;   // only plain-text titles
      const t = el.textContent;
      if (on && t.indexOf('// ') === 0) { el.textContent = t.slice(3); el.dataset.ysCut = '1'; }
      else if (!on && el.dataset.ysCut === '1' && t.indexOf('// ') !== 0) { el.textContent = '// ' + t; delete el.dataset.ysCut; }
    });
  }
  function apply() {
    const v = state.ys | 0, h = document.documentElement;
    if (v) { if (h.dataset.ys !== String(v)) h.dataset.ys = String(v); } else if (h.dataset.ys) delete h.dataset.ys;
    heads();
    document.querySelectorAll('.ys-opt[data-v]').forEach(function (b) { b.classList.toggle('on', +b.dataset.v === v); });
  }
  window.ydYsApply = apply;

  // titles are rebuilt by several modules (translations, widget rebuilds): fix them whenever they change
  let queued = false;
  new MutationObserver(function () { if (queued) return; queued = true; requestAnimationFrame(function () { queued = false; heads(); }); })
    .observe(document.body, {childList: true, subtree: true, characterData: true});

  function card() {
    const page = document.querySelector('.editor-page[data-page="widgets"]'); if (!page || page.querySelector('.ys-card')) return;
    const c = document.createElement('div'); c.className = 'layout-card ys-card';
    const tt = document.createElement('div'); tt.className = 'card-title'; tt.textContent = UA() ? '// СТИЛЬ ВІДЖЕТІВ' : '// WIDGET STYLE';
    const p = document.createElement('p'); p.textContent = UA() ? 'Змінює форму, шрифт, смужки й кнопки одразу всіх віджетів. Окремі дизайни віджетів нижче діють у класичному стилі.' : 'Changes the shape, type, bars and buttons of every widget at once. The per-widget designs below apply in the classic style.';
    const row = document.createElement('div'); row.className = 'ys-row';
    FAM.forEach(function (f, i) {
      const b = document.createElement('button'); b.type = 'button'; b.className = 'ys-opt'; b.dataset.v = String(i);
      const pv = document.createElement('div'); pv.className = 'ys-pv p' + i; const sp = document.createElement('span'); sp.textContent = f[4]; pv.append(sp);
      const nb = document.createElement('b'); nb.textContent = UA() ? f[0] : f[1];
      const sm = document.createElement('small'); sm.textContent = UA() ? f[2] : f[3];
      b.append(pv, nb, sm);
      b.onclick = function () { state.ys = i; try { save(); } catch (_) {} apply(); };
      row.append(b);
    });
    c.append(tt, p, row);
    page.prepend(c);
    apply();
    islCard(c);
  }
  // 2.0: the Island at the top of the screen can be switched off here (the host keeps the switch in the registry)
  function islCard(after) {
    if (typeof HOST === 'undefined' || !HOST || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
    const c = document.createElement('div'); c.className = 'layout-card ys-card isl-card';
    const tt = document.createElement('div'); tt.className = 'card-title'; tt.textContent = UA() ? '// ОСТРІВ' : '// ISLAND';
    const p = document.createElement('p'); p.textContent = UA() ? 'Пігулка вгорі екрана: наведи курсор — музика, твої програми й пошук. У повноекранних іграх ховається сама.' : 'A pill at the top of the screen: hover it for music, your apps and search. Hides itself in fullscreen games.';
    const b = document.createElement('button'); b.type = 'button'; b.className = 'ys-opt isl-tg';
    const show = on => { b.textContent = on ? (UA() ? 'Увімкнено' : 'On') : (UA() ? 'Вимкнено' : 'Off'); b.classList.toggle('on', on); b.dataset.on = on ? '1' : '0'; };
    const call = v => fetch('/__island/on' + (v === undefined ? '' : '?v=' + v), {method: v === undefined ? 'GET' : 'POST', headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => { if (j) show(!!j.on); else c.remove(); }).catch(() => c.remove());
    b.onclick = () => { const v = b.dataset.on === '1' ? 0 : 1; call(v); if (v) fetch('/__island/mode?hide=0', {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {}); };   // switching it on also brings back an Island hidden from its own button
    c.append(tt, p, b); after.after(c); call();
  }

  function start() { apply(); card(); }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
  setInterval(function () { if ((state.ys | 0) !== (+document.documentElement.dataset.ys || 0)) apply(); if (!document.querySelector('.ys-card')) card(); }, 2000);
})();
