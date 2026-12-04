/* clk3.js - 2.0: two clocks that are drawn, not typed.
   LIQUID GLASS (digital design 40): the digits are cut out of clear glass. A bevel (normal map) is computed from the text once a minute; the
     wallpaper is bent by it (backdrop-filter + feDisplacementMap) and the thin light on the edges is drawn from the same map. No plate behind.
     state.clk: lgo = tint of the glass 0-70 %, lgw = weight 200-800, lga = contrast by itself (dark glass over a bright wallpaper).
   NOTHING dot matrix (widget style 3, when no design is picked by hand): the dots stay in the page and only change their class, so a new digit
     flows in. state.clk: ndq = square dots, nds = a row of 60 second dots, ndd = the date in dots, ndg = soft glow. */
(function () {
  'use strict';
  if (typeof state === 'undefined') return;
  const $ = id => document.getElementById(id), K = () => state.clk || {};
  const NS = 'http://www.w3.org/2000/svg';
  const timeText = () => { const h = $('ch'), m = $('cm'); return h && m ? h.textContent.trim() + ':' + m.textContent.trim() : ''; };
  const apText = () => { const a = $('clkAp'); return a && getComputedStyle(a).display !== 'none' ? a.textContent.trim() : ''; };
  const lite = () => document.documentElement.classList.contains('yd-lite');

  /* ---------- how bright is the wallpaper under an element (0-1, null = unknown) ---------- */
  const tiny = document.createElement('canvas'); tiny.width = 24; tiny.height = 12;
  const tx = tiny.getContext('2d', {willReadFrequently: true});
  function read() {
    const d = tx.getImageData(0, 0, 24, 12).data; let s = 0, n = 0;
    for (let i = 0; i < d.length; i += 4) if (d[i + 3] > 20) { s += .2126 * d[i] + .7152 * d[i + 1] + .0722 * d[i + 2]; n++; }
    return n ? s / n / 255 : null;
  }
  function shot(src, sw, sh, r) {   // the part of the picture that lies under r (the picture covers the screen)
    const k = Math.max(innerWidth / sw, innerHeight / sh), ox = (innerWidth - sw * k) / 2, oy = (innerHeight - sh * k) / 2;
    tx.clearRect(0, 0, 24, 12);
    tx.drawImage(src, Math.max(0, (r.left - ox) / k), Math.max(0, (r.top - oy) / k), Math.max(1, r.width / k), Math.max(1, r.height / k), 0, 0, 24, 12);
    return read();
  }
  function bright(el, done) {
    const r = el.getBoundingClientRect(); if (!r.width) return;
    const safe = f => { try { const v = f(); if (v !== null) done(v); } catch (_) {} };   // a picture from another site cannot be read
    const own = document.querySelector('#myBg video,#myBg img');
    if (own && own.offsetWidth) return safe(() => shot(own, own.videoWidth || own.naturalWidth, own.videoHeight || own.naturalHeight, r));
    const big = [...document.querySelectorAll('#wallpaper canvas')].filter(c => c.offsetWidth > innerWidth * .8 && !c.closest('.editor-overlay'));
    const g = big.find(c => c.classList.contains('sc-webgl'));
    if (g) { window.ydGlTap = cn => safe(() => shot(cn, cn.width, cn.height, r)); return; }   // a WebGL picture can be read only right after it is drawn
    if (big[0]) return safe(() => shot(big[0], big[0].width, big[0].height, r));
    const m = getComputedStyle($('wallpaper')).backgroundColor.match(/[\d.]+/g);
    if (m && (m[3] === undefined || +m[3] > .5)) done((.2126 * m[0] + .7152 * m[1] + .0722 * m[2]) / 255);
  }

  /* ---------- LIQUID GLASS ---------- */
  let lgSig = '', lgN = 0, lgAt = 0, dark = false;
  const isLg = () => K().ds === 40 && K().don !== 0;
  function lgOff() { const e = $('lgClock'); if (e) e.remove(); lgSig = ''; document.body.classList.remove('lg-dark'); }
  function lgDraw() {
    const ck = $('clock'); if (!ck) return;
    if (!isLg()) { if (lgSig) lgOff(); return; }
    let el = $('lgClock');
    if (!el) {
      el = document.createElement('div'); el.id = 'lgClock'; el.setAttribute('aria-hidden', 'true');
      el.innerHTML = '<svg width="0" height="0" style="position:absolute"><defs></defs></svg><div class="lg-b"></div><canvas></canvas>';
      ck.append(el); lgSig = '';
    }
    const txt = timeText(), fs = parseFloat(getComputedStyle(ck).fontSize), z = +ck.style.zoom || 1, dpr = Math.min(2, window.devicePixelRatio || 1) * z;
    const sig = [txt, fs, dpr, K().lgo, K().lgw, dark, lite()].join('|');
    if (sig !== lgSig && fs > 10) { const fresh = lgSig.split('|')[0] !== txt; lgSig = sig; glass(el, txt, fs, dpr, fresh); }
    if (K().lga && Date.now() - lgAt > 15000 && !document.hidden) {
      lgAt = Date.now();
      bright(ck, v => { const d = v > (dark ? .56 : .64); if (d !== dark) { dark = d; document.body.classList.toggle('lg-dark', d); lgDraw(); } });
    } else if (!K().lga && dark) { dark = false; document.body.classList.remove('lg-dark'); lgDraw(); }
  }
  function glass(el, txt, fs, dpr, fresh) {
    const font = (K().lgw || 500) + ' ' + fs * dpr + 'px "SF Pro Rounded","SF Pro Display","Segoe UI Variable Display","Segoe UI",system-ui,sans-serif';
    const c = document.createElement('canvas'), x = c.getContext('2d', {willReadFrequently: true}), sp = (-.035 * fs * dpr) + 'px';
    x.font = font; x.letterSpacing = sp; const tw = x.measureText(txt).width, pad = Math.ceil(fs * dpr * .06);
    const W = c.width = Math.ceil(tw + pad * 2), H = c.height = Math.ceil(fs * dpr * .86);
    const put = (blur, a) => { x.filter = blur ? 'blur(' + blur + 'px)' : 'none'; x.font = font; x.letterSpacing = sp; x.textBaseline = 'alphabetic'; x.fillStyle = 'rgba(255,255,255,' + a + ')'; x.fillText(txt, pad, H - pad * 1.6); };
    put(0, 1);
    const A = x.getImageData(0, 0, W, H).data, mask = c.toDataURL();
    x.clearRect(0, 0, W, H); put(fs * dpr * .016, 1);
    const B = x.getImageData(0, 0, W, H).data;
    // the bevel: where the soft text gets darker, the glass bends to that side
    const map = x.createImageData(W, H), spec = x.createImageData(W, H), M = map.data, S = spec.data, k = fs * dpr * .016 * 2.4 / 255;
    const tint = dark ? 12 : 255, fill = (K().lgo || 0) / 100;
    for (let y = 0; y < H; y++) for (let i = 0; i < W; i++) {
      const p = (y * W + i) * 4, l = B[(y * W + Math.max(0, i - 1)) * 4 + 3], r = B[(y * W + Math.min(W - 1, i + 1)) * 4 + 3];
      const u = B[(Math.max(0, y - 1) * W + i) * 4 + 3], d = B[(Math.min(H - 1, y + 1) * W + i) * 4 + 3];
      const nx = Math.max(-1, Math.min(1, (l - r) * k * .5)), ny = Math.max(-1, Math.min(1, (u - d) * k * .5));
      M[p] = 128 - 127 * nx; M[p + 1] = 128 - 127 * ny; M[p + 2] = 128; M[p + 3] = 255;
      const a = A[p + 3] / 255; if (!a) continue;
      // light from the upper left, a weaker answer from the lower right (as on real glass); a faint line all around
      const e = Math.min(1, Math.hypot(nx, ny)), li = -(nx * .55 + ny * .84), hi = Math.pow(Math.max(0, li), 1.6) + .55 * Math.pow(Math.max(0, -li), 2.2) + .16 * e * e;
      const s = Math.min(1, hi * 1.15), o = fill + (1 - fill) * s * (dark ? .75 : .95), q = o ? s / o : 0;
      const col = dark ? tint + (255 - tint) * q * .9 : 255;
      S[p] = S[p + 1] = S[p + 2] = col; S[p + 3] = 255 * a * Math.min(1, o);
    }
    const w = W / dpr, h = H / dpr, b = el.querySelector('.lg-b'), cv = el.querySelector('canvas');
    el.style.width = w + 'px'; el.style.height = h + 'px';
    cv.width = W; cv.height = H; cv.getContext('2d').putImageData(spec, 0, 0);
    if (lite()) b.style.display = 'none';
    else {
      x.putImageData(map, 0, 0); const id = 'lgF' + (++lgN);   // a new id each time: the browser keeps the old result of a filter otherwise
      el.querySelector('defs').innerHTML = '<filter id="' + id + '" x="0" y="0" width="' + w + '" height="' + h + '" filterUnits="userSpaceOnUse" primitiveUnits="userSpaceOnUse" color-interpolation-filters="sRGB">' +
        '<feImage href="' + c.toDataURL() + '" x="0" y="0" width="' + w + '" height="' + h + '" preserveAspectRatio="none" result="m"/>' +
        '<feDisplacementMap in="SourceGraphic" in2="m" scale="' + (fs * .16).toFixed(1) + '" xChannelSelector="R" yChannelSelector="G"/></filter>';
      b.style.display = ''; b.style.maskImage = 'url(' + mask + ')';
      b.style.backdropFilter = 'url(#' + id + ') blur(1.2px) saturate(1.45) brightness(' + (dark ? .82 : 1.16) + ')';
    }
    if (fresh && el.animate) el.animate([{opacity: .25}, {opacity: 1}], {duration: 420, easing: 'ease-out'});
  }

  /* ---------- NOTHING: dots (5 x 7) ---------- */
  const G = {
    '0': ['01110', '10001', '10011', '10101', '11001', '10001', '01110'], '1': ['00100', '01100', '00100', '00100', '00100', '00100', '01110'],
    '2': ['01110', '10001', '00001', '00010', '00100', '01000', '11111'], '3': ['11111', '00010', '00100', '00010', '00001', '10001', '01110'],
    '4': ['00010', '00110', '01010', '10010', '11111', '00010', '00010'], '5': ['11111', '10000', '11110', '00001', '00001', '10001', '01110'],
    '6': ['00110', '01000', '10000', '11110', '10001', '10001', '01110'], '7': ['11111', '00001', '00010', '00100', '01000', '01000', '01000'],
    '8': ['01110', '10001', '10001', '01110', '10001', '10001', '01110'], '9': ['01110', '10001', '10001', '01111', '00001', '00010', '01100'],
    '.': ['0', '0', '0', '0', '0', '0', '1'], ' ': ['00', '00', '00', '00', '00', '00', '00'],
    'П': ['11111', '10001', '10001', '10001', '10001', '10001', '10001'], 'Н': ['10001', '10001', '10001', '11111', '10001', '10001', '10001'],
    'В': ['11110', '10001', '10001', '11110', '10001', '10001', '11110'], 'Т': ['11111', '00100', '00100', '00100', '00100', '00100', '00100'],
    'С': ['01110', '10001', '10000', '10000', '10000', '10001', '01110'], 'Р': ['11110', '10001', '10001', '11110', '10000', '10000', '10000'],
    'Ч': ['10001', '10001', '10001', '01111', '00001', '00001', '00001'], 'Б': ['11111', '10000', '10000', '11110', '10001', '10001', '11110'],
    'Д': ['00110', '01010', '01010', '01010', '01010', '11111', '10001'],
    'M': ['10001', '11011', '10101', '10101', '10001', '10001', '10001'], 'O': ['01110', '10001', '10001', '10001', '10001', '10001', '01110'],
    'N': ['10001', '11001', '10101', '10011', '10001', '10001', '10001'], 'U': ['10001', '10001', '10001', '10001', '10001', '10001', '01110'],
    'E': ['11111', '10000', '10000', '11110', '10000', '10000', '11111'], 'W': ['10001', '10001', '10001', '10101', '10101', '11011', '10001'],
    'F': ['11111', '10000', '10000', '11110', '10000', '10000', '10000'], 'I': ['01110', '00100', '00100', '00100', '00100', '00100', '01110'],
    'A': ['01110', '10001', '10001', '11111', '10001', '10001', '10001'], 'D': ['11110', '10001', '10001', '10001', '10001', '10001', '11110']
  };
  G.T = G['Т']; G.H = G['Н']; G.R = ['11110', '10001', '10001', '11110', '10100', '10010', '10001']; G.S = ['01111', '10000', '10000', '01110', '00001', '00001', '11110'];
  const WD = {UA: ['НД', 'ПН', 'ВТ', 'СР', 'ЧТ', 'ПТ', 'СБ'], EN: ['SUN', 'MON', 'TUE', 'WED', 'THU', 'FRI', 'SAT']};
  function bits(txt) {   // text -> columns of 7 values
    const cols = [];
    for (const c of txt) {
      if (c === ':') cols.push([0, 0, 2, 0, 2, 0, 0]);
      else { const g = G[c] || G[' ']; for (let i = 0; i < g[0].length; i++) cols.push(g.map(r => +r[i])); }
      cols.push([0, 0, 0, 0, 0, 0, 0]);
    }
    cols.pop(); return cols;
  }
  function matrix(box, cols, grid) {   // the dots are made once; later only their classes change (CSS does the rest)
    let sv = box.firstElementChild;
    if (!sv || sv._n !== cols.length) {
      sv = document.createElementNS(NS, 'svg'); sv._n = cols.length; sv.setAttribute('viewBox', '0 0 ' + cols.length + ' 7'); sv._d = [];
      cols.forEach((col, x) => col.forEach((v, y) => {
        const r = document.createElementNS(NS, 'rect'); r.setAttribute('x', x + .13); r.setAttribute('y', y + .13); r.setAttribute('width', .74); r.setAttribute('height', .74);
        r.style.transitionDelay = (x % 6 * 22 + y * 16) + 'ms'; sv.append(r); sv._d.push(r);
      }));
      box.replaceChildren(sv);
    }
    let i = 0;
    cols.forEach(col => col.forEach(v => { const r = sv._d[i++], c = v === 1 ? 'on' : v === 2 ? 'cl' : grid ? 'off' : 'no'; if (r._c !== c) { r._c = c; r.setAttribute('class', c); } }));
  }
  function ndDraw() {
    const hc = $('heroCopy'), ck = $('clock'); if (!hc || !ck) return;
    let el = $('ndClock'); const on = (state.ys | 0) === 3 && !(K().ds >= 0);   // a clock design picked by hand wins
    document.body.classList.toggle('nd-dd', on && !!K().ndd);
    if (!on) { if (el) el.remove(); return; }
    if (!el) { el = document.createElement('div'); el.id = 'ndClock'; el.setAttribute('aria-hidden', 'true'); el.innerHTML = '<div class="nd-r"><div class="nd-t"></div><span></span></div><div class="nd-s"></div><div class="nd-d"></div>'; hc.insertBefore(el, ck); }
    const now = new Date(), s = now.getSeconds(), k = K();
    el.className = (s % 2 ? 'off2' : '') + (k.ndq ? ' sq' : '') + (k.ndg ? ' gl' : '');
    const h = k.cpx ? k.cpx + 'px' : k.cs && k.cs !== 100 ? 'calc(var(--ndh)*' + k.cs / 100 + ')' : ''; if (el._h !== h) { el._h = h; el.style.setProperty('--nd', h || 'var(--ndh)'); }
    const [a, b, d] = [el.querySelector('.nd-t'), el.querySelector('.nd-s'), el.querySelector('.nd-d')];
    const t = timeText().split(':'); matrix(a, bits(t[0].padStart(2, '0') + ':' + (t[1] || '').padStart(2, '0')), true);
    const ap = el.querySelector('span'), apT = apText(); if (ap.textContent !== apT) ap.textContent = apT;
    if (!k.nds) { if (b.firstChild) b.replaceChildren(); }
    else {
      if (!b.firstChild) for (let i = 0; i < 60; i++) b.append(document.createElement('i'));
      if (b._s !== s) { b._s = s; [...b.children].forEach((e, i) => { const c = i === s ? 'n' : i < s ? 'p' : ''; if (e.className !== c) e.className = c; }); }
    }
    const dd = k.ndd && k.dateon !== 0 ? WD[state.uiLang === 'UA' ? 'UA' : 'EN'][now.getDay()] + ' ' + String(now.getDate()).padStart(2, '0') + '.' + String(now.getMonth() + 1).padStart(2, '0') : '';
    if (d._t !== dd) { d._t = dd; if (dd) matrix(d, bits(dd), false); else d.replaceChildren(); }
  }

  window.ydClk3 = function () { try { ndDraw(); lgDraw(); } catch (e) { if (typeof ydNote === 'function') ydNote('clk3: ' + (e && e.message)); } };
  window.ydBright = bright;
  setInterval(ydClk3, 1000); ydClk3();
  if (document.fonts && document.fonts.ready) document.fonts.ready.then(() => { lgSig = ''; ydClk3(); });
})();
