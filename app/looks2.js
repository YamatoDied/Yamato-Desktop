/* looks2.js - Yamato 2.0: LOOKS (themes in one click). A look = a wallpaper + a widget style (+ a couple of wallpaper effects) that were made to go together.
   A card at the top of the STYLE tab: big tiles, a click puts the whole look on the desktop; "Surprise me" picks one at random.
   Only existing settings are changed (state.scene, state.ys, state.wfx.par / fin), so everything can still be fine-tuned by hand afterwards. */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const UA = () => state.uiLang === 'UA';
  // [scene id, widget style (yd15: 1 iOS, 2 Pixel, 3 Nothing, 4 Yamato 2.0), 'UA|EN' name, 'UA|EN' line]
  const LOOKS = [
    ['g2glass', 1, 'Кольорове скло|Colour glass', 'М’який градієнт · iOS|A soft gradient · iOS'],
    ['g2rain', 1, 'Дощ у місті|City rain', 'Краплі на склі · iOS|Drops on the glass · iOS'],
    ['g2lava', 2, 'Лава-лампа|Lava lamp', 'Тепле ретро · Pixel|Warm retro · Pixel'],
    ['g2silk', 1, 'Шовк|Silk', 'Розкіш і спокій · iOS|Calm luxury · iOS'],
    ['g2aurora', 4, 'Північ|Northern lights', 'Живе сяйво · Yamato 2.0|Living aurora · Yamato 2.0'],
    ['g2synth', 4, 'Нічна траса|Night drive', 'Синтвейв під музику · Yamato 2.0|Synthwave to the beat · Yamato 2.0'],
    ['g2dots', 3, 'Nothing|Nothing', 'Крапки під музику · Nothing|Dots to the music · Nothing'],
    ['g2liquid', 1, 'Рідке скло|Liquid glass', 'Рідкий хром · iOS|Liquid chrome · iOS'],
    ['g2nebula', 4, 'Глибокий космос|Deep space', 'Туманність і зорі · Yamato 2.0|Nebula and stars · Yamato 2.0'],
    ['g2ocean', 1, 'Океан|Ocean', 'Сонце за справжнім часом · iOS|The sun follows the real time · iOS'],
    ['g2waves', 2, 'Хвилі|Waves', 'Спокійні кольори · Pixel|Calm colours · Pixel'],
    ['g2dune', 4, 'Дюни|Dunes', 'Пустеля за часом доби · Yamato 2.0|A desert by the time of day · Yamato 2.0'],
    ['g2bokeh', 4, 'Боке|Bokeh', 'Вогні під музику · Yamato 2.0|Lights to the music · Yamato 2.0'],
    ['sakura', 1, 'Сакура|Sakura', 'Пелюстки на вітрі · iOS|Petals in the wind · iOS'],
    ['softblobs', 2, 'Material|Material', 'М’які кольори · Pixel|Soft colours · Pixel'],
    ['neoncity', 4, 'Неонове місто|Neon city', 'Нічні вогні · Yamato 2.0|Night lights · Yamato 2.0'],
    ['vaporwave', 2, 'Vaporwave|Vaporwave', 'Ретро-захід · Pixel|Retro sunset · Pixel'],
    ['starrynight', 3, 'Зоряна ніч|Starry night', 'Зорі й тиша · Nothing|Stars and silence · Nothing'],
    ['moonlake', 1, 'Місячне озеро|Moonlit lake', 'Спокій і місяць · iOS|Calm and the moon · iOS'],
    ['eclipse', 4, 'Затемнення|Eclipse', 'Чорне сонце · Yamato 2.0|A black sun · Yamato 2.0']
  ];
  const nm = s => s.split('|')[UA() ? 0 : 1];
  const sceneIdx = id => (window.ydSceneList || []).findIndex(s => s[0] === id);

  function apply(L) {
    const i = sceneIdx(L[0]); if (i < 0) return;
    if ((state.scene | 0) !== i + 1 && typeof ydScSet === 'function') ydScSet(i);   // ydScSet with the scene that is already on would switch it off
    state.ys = L[1];
    state.wfx = Object.assign({}, state.wfx || {}, {par: 1, fin: 1});   // parallax + the film finish suit every look
    try { save(); } catch (_) {}
    try { if (window.ydYsApply) ydYsApply(); } catch (_) {}
    try { if (typeof ydWfxSync === 'function') ydWfxSync(); } catch (_) {}
    try { if (typeof ydScUi === 'function') ydScUi(); } catch (_) {}
    mark();
  }
  function mark() {
    document.querySelectorAll('.lk-tile').forEach(t => {
      const L = LOOKS[+t.dataset.i], i = sceneIdx(L[0]);
      t.classList.toggle('on', i >= 0 && (state.scene | 0) === i + 1 && (state.ys | 0) === L[1]);
    });
  }
  function card() { ['style', 'presets'].forEach(cardIn); }   // at the top of STYLE and of MY PRESETS (HOME has the ready desktops, wiz2.js)
  function cardIn(pageName) {
    const page = document.querySelector('.editor-page[data-page="' + pageName + '"]'); if (!page || page.querySelector('.lk-card')) return;
    const c = document.createElement('div'); c.className = 'layout-card lk-card';
    const head = document.createElement('div'); head.className = 'lk-head';
    const tt = document.createElement('div'); tt.className = 'card-title'; tt.textContent = UA() ? '// ОБРАЗИ В ОДИН КЛІК' : '// LOOKS IN ONE CLICK';
    const rnd = document.createElement('button'); rnd.type = 'button'; rnd.className = 'lk-rnd'; rnd.textContent = UA() ? '🎲 Здивуй мене' : '🎲 Surprise me';
    rnd.onclick = () => { const pool = LOOKS.filter(L => sceneIdx(L[0]) >= 0 && !(sceneIdx(L[0]) + 1 === (state.scene | 0) && L[1] === (state.ys | 0))); if (pool.length) apply(pool[Math.floor(Math.random() * pool.length)]); };
    const all = document.createElement('button'); all.type = 'button'; all.className = 'lk-rnd lk-more';   // one row first: the wallpapers below are what people come for
    const more = () => { const on = c.classList.contains('lk-all'); all.textContent = on ? (UA() ? 'Згорнути' : 'Less') : (UA() ? 'Показати всі' : 'Show all'); all.setAttribute('aria-expanded', String(on)); };
    all.onclick = () => { c.classList.toggle('lk-all'); more(); }; more();
    head.append(tt, all, rnd);
    const p = document.createElement('p'); p.textContent = UA() ? 'Шпалера й стиль віджетів, які створені одне для одного. Після вибору все можна підкрутити нижче.' : 'A wallpaper and a widget style made for each other. Fine-tune anything below afterwards.';
    const grid = document.createElement('div'); grid.className = 'lk-grid';
    LOOKS.forEach((L, k) => {
      const i = sceneIdx(L[0]); if (i < 0) return;
      const sc = window.ydSceneList[i];
      const b = document.createElement('button'); b.type = 'button'; b.className = 'lk-tile ys' + L[1]; b.dataset.i = String(k);
      const pv = document.createElement('div'); pv.className = 'lk-pv'; pv.style.background = sc[3];
      const w = document.createElement('i'); w.className = 'lk-w'; w.style.setProperty('--lk-a', sc[2][2]); pv.append(w);
      const b1 = document.createElement('b'); b1.textContent = nm(L[2]);
      const s1 = document.createElement('small'); s1.textContent = nm(L[3]);
      b.append(pv, b1, s1); b.onclick = () => apply(L);
      grid.append(b);
    });
    c.append(head, p, grid);
    const ph = page.querySelector(':scope > .page-heading');   // under the page title, above everything else
    if (ph) ph.after(c); else page.prepend(c);
    mark();
  }
  window.ydLooks = {list: LOOKS, apply, name: nm, sceneIdx};   // 2.0 stage 4: the first-run wizard (qs.js) offers the same looks
  function start() { card(); }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
  if (window.ydPages) ydPages(() => { card(); mark(); });
})();
