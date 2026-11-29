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
    ['Ніч', 'Night', [-3, -2, -1, 0, 1, 1, 1, 0, -2, -4]]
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
      r.disabled = !ok; r.style.setProperty('--pn', ((v + 12) / 24).toFixed(3));
      b.querySelector('.eq-v').textContent = (v > 0 ? '+' : '') + v;
    });
  }

  function start() { build(); call('GET').then(j => { if (j) { cur = j; paint(); } }); }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
  // the Sound page can be rebuilt; the language can change
  setInterval(() => { if (!document.querySelector('.eq-card')) { card = null; build(); } }, 3000);
  window.ydEqLang = () => { const c = document.querySelector('.eq-card'); if (c) { c.remove(); card = null; build(); } };
})();
