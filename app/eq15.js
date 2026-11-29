/* eq15.js - Release 1.5: the EQUALIZER card in SOUND. A system-wide 10-band equalizer through Equalizer APO (host: class EqApo, GET / POST /__eq).
   Only numbers go to the host; the host clamps them to -15..+15 dB and writes them into Equalizer APO's config\yamato-eq.txt. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof HOST === 'undefined' || !HOST || (typeof SECONDARY !== 'undefined' && SECONDARY)) return;
  const UA = () => state.uiLang === 'UA', L = (u, e) => UA() ? u : e;
  const HZ = ['31', '62', '125', '250', '500', '1k', '2k', '4k', '8k', '16k'];
  const PRESETS = [
    ['Рівно', 'Flat', [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]],
    ['Бас', 'Bass', [6, 5, 4, 2, 0, 0, 0, 0, 0, 0]],
    ['Голос', 'Vocal', [-2, -1, 0, 2, 4, 4, 3, 1, 0, -1]],
    ['Високі', 'Treble', [0, 0, 0, 0, 0, 1, 2, 4, 5, 6]],
    ['Гучність', 'Loudness', [5, 4, 2, 0, -1, -1, 0, 2, 4, 5]],
    ['Ніч', 'Night', [-3, -2, -1, 0, 1, 1, 1, 0, -2, -4]],
    // 2.0
    ['Ігри', 'Gaming', [-2, -1, 0, 1, 3, 4, 4, 3, 1, 0]],       // steps and voices in front, the boom a little back
    ['Кіно', 'Cinema', [4, 3, 1, 0, -1, 0, 1, 2, 3, 2]],
    ['Подкаст', 'Podcast', [-4, -3, -1, 1, 3, 4, 3, 1, -1, -3]],
    ['Електро', 'Electronic', [5, 4, 1, 0, -2, 0, 1, 3, 4, 5]],
    ['Акустика', 'Acoustic', [2, 2, 1, 0, 1, 2, 2, 2, 1, 1]],
    ['Супербас', 'Bass boost', [9, 7, 5, 2, 0, -1, 0, 0, 0, 0]]
  ];
  let cur = {installed: false, writable: false, on: false, g: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0]}, card = null, tm = 0;

  function call(method, body) {
    const o = {method: method, headers: {'X-YD': '1'}, cache: 'no-store'};
    if (body) { o.headers['Content-Type'] = 'application/json'; o.body = JSON.stringify(body); }
    return fetch('/__eq', o).then(r => r.ok ? r.json() : null).catch(() => null);
  }
  function push() { clearTimeout(tm); tm = setTimeout(() => call('POST', {on: cur.on, g: cur.g}).then(j => { if (j) { cur = j; paint(); } }), 220); }

  function el(t, cls, txt) { const e = document.createElement(t); if (cls) e.className = cls; if (txt != null) e.textContent = txt; return e; }

  function build() {
    const page = document.querySelector('.editor-page[data-page="sound"]'); if (!page || page.querySelector('.eq-card')) return;
    card = el('div', 'layout-card move-card eq-card');
    card.append(el('div', 'card-title', L('// ЕКВАЛАЙЗЕР', '// EQUALIZER')));
    card.append(el('p', 'eq-sub', L('Для всього звуку Windows: музика, ігри, відео, браузер.', 'For all Windows sound: music, games, videos, the browser.')));
    const st = el('p', 'eq-st'); card.append(st);
    const top = el('div', 'eq-top');
    const sw = el('button', 'eq-sw'); sw.type = 'button'; sw.onclick = () => { cur.on = !cur.on; paint(); push(); };
    const pr = el('div', 'eq-pr');
    PRESETS.forEach(p => { const b = el('button', 'mini-btn', L(p[0], p[1])); b.type = 'button'; b.onclick = () => { cur.g = p[2].slice(); cur.on = true; paint(); push(); }; pr.append(b); });
    top.append(sw, pr); card.append(top);
    const bands = el('div', 'eq-bands');
    HZ.forEach((hz, i) => {
      const col = el('label', 'eq-band'), val = el('b', 'eq-v', '0'), r = el('input');
      r.type = 'range'; r.min = '-12'; r.max = '12'; r.step = '0.5'; r.className = 'eq-r'; r.setAttribute('aria-label', hz + ' Hz');
      r.oninput = () => { cur.g[i] = +r.value; cur.on = true; paint(); push(); };
      const wrap = el('span', 'eq-rw'); wrap.append(r);   // a normal horizontal slider turned by 90 degrees (the app styles every range input)
      col.append(val, wrap, el('span', 'eq-hz', hz)); bands.append(col);
    });
    // 2.0: the curve of the sound (a smooth line through the knobs, glowing, with a soft fill) and the 0 dB line, behind the sliders
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg'); svg.setAttribute('class', 'eq-curve'); svg.setAttribute('aria-hidden', 'true');
    svg.innerHTML = '<defs><linearGradient id="eqFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="var(--accent)" stop-opacity=".32"/><stop offset="1" stop-color="var(--accent)" stop-opacity="0"/></linearGradient></defs>'
      + '<line class="eq-zero"/><path class="eq-area" fill="url(#eqFill)"/><path class="eq-line"/>';
    bands.prepend(svg);
    card.append(bands);
    const heading = page.querySelector('.page-heading');
    if (heading && heading.nextSibling) page.insertBefore(card, heading.nextSibling); else page.prepend(card);
    paint();
  }

  function paint() {
    if (!card) return;
    const st = card.querySelector('.eq-st'), ok = cur.installed && cur.writable;
    st.classList.toggle('keep', !ok);
    st.textContent = !cur.installed
      ? L('Потрібен безкоштовний Equalizer APO (equalizerapo.com, відкритий код). Під час встановлення постав галочку на свої навушники / колонки й перезавантаж ПК, тоді повзунки запрацюють.',
          'Needs the free Equalizer APO (equalizerapo.com, open source). While installing tick your headphones / speakers and restart the PC, then the sliders work.')
      : !cur.writable
        ? L('Немає доступу до папки Equalizer APO (config). Один раз запусти Yamato Desktop від імені адміністратора або дай своєму користувачу право запису на цю папку.',
            'No access to the Equalizer APO folder (config). Run Yamato Desktop as administrator once, or give your user write access to that folder.')
        : (cur.on ? L('Увімкнено. Зміни чути одразу.', 'On. Changes are heard at once.') : L('Вимкнено: звук як був.', 'Off: the sound is as it was.'));
    const sw = card.querySelector('.eq-sw'); sw.textContent = cur.on ? L('УВІМКНЕНО', 'ON') : L('ВИМКНЕНО', 'OFF'); sw.classList.toggle('on', cur.on); sw.disabled = !ok;
    card.classList.toggle('eq-off', !ok);
    card.querySelectorAll('.eq-pr button').forEach(b => { b.disabled = !ok; });
    card.querySelectorAll('.eq-band').forEach((b, i) => {
      const r = b.querySelector('input'), v = cur.g[i] || 0;
      if (document.activeElement !== r) r.value = String(v);
      const pn = (v + 12) / 24;
      r.disabled = !ok; r.style.setProperty('--pn', pn.toFixed(3));
      r.style.setProperty('--lo', (Math.min(.5, pn) * 100).toFixed(1) + '%'); r.style.setProperty('--hi', (Math.max(.5, pn) * 100).toFixed(1) + '%');   // the fill goes from 0 dB to the knob
      b.querySelector('.eq-v').textContent = (v > 0 ? '+' : '') + v;
      b.classList.toggle('pos', v > 0); b.classList.toggle('neg', v < 0);
    });
    card.querySelectorAll('.eq-pr button').forEach((b, i) => b.classList.toggle('active', cur.on && PRESETS[i][2].every((x, k) => x === (cur.g[k] || 0))));
    curve();
  }
  // a smooth line (Catmull-Rom -> cubic Bezier) through the middle of every knob
  function curve() {
    if (!card) return; const bands = card.querySelector('.eq-bands'), svg = card.querySelector('.eq-curve'); if (!bands || !svg) return;
    const B = bands.getBoundingClientRect(); if (!B.width) return;   // the Sound page is not open: drawn when it opens (see below)
    const pts = [...card.querySelectorAll('.eq-rw')].map((w, i) => {
      const r = w.getBoundingClientRect(), v = cur.g[i] || 0, pn = (v + 12) / 24;
      return [r.left + r.width / 2 - B.left, r.top + 9 + (r.height - 18) * (1 - pn) - B.top];   // 9 = half of the knob: the knob centre never reaches the very ends
    });
    if (pts.length < 2) return;
    svg.setAttribute('viewBox', '0 0 ' + B.width.toFixed(1) + ' ' + B.height.toFixed(1));
    const w0 = card.querySelector('.eq-rw').getBoundingClientRect(), zy = w0.top + w0.height / 2 - B.top;
    const z = svg.querySelector('.eq-zero'); z.setAttribute('x1', pts[0][0] - 10); z.setAttribute('x2', pts[pts.length - 1][0] + 10); z.setAttribute('y1', zy); z.setAttribute('y2', zy);
    let d = 'M' + pts[0][0].toFixed(1) + ' ' + pts[0][1].toFixed(1);
    for (let i = 0; i < pts.length - 1; i++) {
      const p0 = pts[Math.max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.min(pts.length - 1, i + 2)];
      const c1 = [p1[0] + (p2[0] - p0[0]) / 6, p1[1] + (p2[1] - p0[1]) / 6], c2 = [p2[0] - (p3[0] - p1[0]) / 6, p2[1] - (p3[1] - p1[1]) / 6];
      d += ' C' + c1[0].toFixed(1) + ' ' + c1[1].toFixed(1) + ' ' + c2[0].toFixed(1) + ' ' + c2[1].toFixed(1) + ' ' + p2[0].toFixed(1) + ' ' + p2[1].toFixed(1);
    }
    svg.querySelector('.eq-line').setAttribute('d', d);
    const bottom = (w0.bottom - B.top).toFixed(1);
    svg.querySelector('.eq-area').setAttribute('d', d + ' L' + pts[pts.length - 1][0].toFixed(1) + ' ' + bottom + ' L' + pts[0][0].toFixed(1) + ' ' + bottom + ' Z');
  }
  addEventListener('resize', () => curve());
  document.addEventListener('click', e => { if (e.target.closest && e.target.closest('.editor-tab[data-tab="sound"]')) setTimeout(curve, 60); }, true);
  let lastW = 0; setInterval(() => { const b = card && card.querySelector('.eq-bands'); const w = b ? b.getBoundingClientRect().width : 0; if (w && w !== lastW) curve(); lastW = w; }, 700);   // opened / resized by other means

  function start() { build(); call('GET').then(j => { if (j) { cur = j; paint(); } }); }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
  // the Sound page can be rebuilt; the language can change
  setInterval(() => { if (!document.querySelector('.eq-card')) { card = null; build(); } }, 3000);
  window.ydEqLang = () => { const c = document.querySelector('.eq-card'); if (c) { c.remove(); card = null; build(); } };
})();
