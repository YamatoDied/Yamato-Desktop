/* wfast.js - part 38: OFF by default. localStorage yd.aglass=1 lights html.yd-aglass only while the wallpaper really animates (CSS fx or canvas scene) */
(function () {
  'use strict';
  let flag = false; try { flag = localStorage.getItem('yd.aglass') === '1'; } catch (_) {}
  if (!flag) return;
  const H = document.documentElement, B = document.body;
  let on = null;
  function calc() {
    const animated = (B.hasAttribute('data-fx') || B.hasAttribute('data-scene')) && !H.classList.contains('pf-still');
    if (animated === on) return; on = animated; H.classList.toggle('yd-aglass', animated);
  }
  new MutationObserver(calc).observe(B, {attributes: true, attributeFilter: ['data-fx', 'data-scene']});
  new MutationObserver(calc).observe(H, {attributes: true, attributeFilter: ['class']});
  calc();
})();
