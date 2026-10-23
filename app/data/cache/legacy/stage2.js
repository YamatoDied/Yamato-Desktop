/* YD 3.98: STAGE II has NO window any more. The 16 upgrades / gadgets below simply go on past their old maximum in the ordinary lists (levels in t2a..t2c, price x10,
   no condition: the first level past the cap is bought like any other). The old text below describes the 3.97 window. */
/* YD 3.97: STAGE II of the upgrades (loaded after spinner-shared.js and challenge.js, by both pages).
   When EVERYTHING is maxed (upgrades, gadgets, hypercharge, paradoxes: the same moment the singularity opens; if the singularity is already open it is unlocked at once),
   a second stage of 16 upgrades / gadgets opens in its OWN WINDOW on top of the spinner panel (the STAGE II button at the top of the UPGRADES tab). Each has a SECOND set of levels (t2a, t2b, t2c, 7 bits per level) that go on where the first set stopped:
   the formulas see level + stage-II level (the view spS2P, the same trick as the singularity and the challenges), so the bonuses simply grow further.
   The price is the price the next level would have (the same growth, the same discounts) x SP_S2_MUL. Left out on purpose (they already hit a hard ceiling of their effect): lucky turn, coasting,
   discount, double click, chain reaction, autoclicker speed, coin rain. Stage II works in the normal game only (not in the singularity). */
(function () {
'use strict';
const SP_S2_MUL = 10;
const IT = [['max', 100], ['kick', 100], ['motor', 30], ['coin', 100], ['bonus', 100], ['reson', 100], ['res', 30], ['resT', 12], ['resR', 30], ['hold', 30], ['combo', 30], ['gen', 40], ['apow', 30], ['jack', 20], ['turbo', 20], ['gyro', 25]]
  .map(([id, c], i) => ({u: SP_UPD[id], c, i, f: 't2' + 'abc'[Math.floor(i / 7)], q: Math.pow(128, i % 7)})).filter(x => x.u);
const BYF = {}; IT.forEach(x => { if (x.u.pk === undefined) BYF[x.u.f] = x; });
const NXI = IT.filter(x => x.u.pk !== undefined);
const lv2 = (P, x) => Math.floor(((P && P[x.f]) || 0) / x.q) % 128;
const VIEWS = new WeakMap();
window.spS2P = function (P) {
  let v = VIEWS.get(P); if (v) return v;
  v = new Proxy(P, {get: (t, k) => {
    if (typeof k === 'string') {
      if (k === '__v') return true;
      const x = BYF[k]; if (x) return (t[k] || 0) + lv2(t, x);
      if (k === 'nx' && NXI.length) { let n = t.nx || 0; NXI.forEach(y => { n += lv2(t, y) * spNxQ(y.u); }); return n; }
    }
    return t[k];
  }});
  VIEWS.set(P, v); return v;
};
const BYID = {}; IT.forEach(x => { BYID[x.u.id] = x; });
window.spS2Cap = (P, u) => { const x = BYID[u.id]; return (x && !window.YD_S2_OFF && P.su !== 2) ? x.c : 0; };   // 3.98: extra levels past the old cap
window.spS2Lv = (P, u) => { const x = BYID[u.id]; return (x && P.su !== 2) ? lv2(P, x) : 0; };
window.spS2Mul = u => BYID[u.id] ? SP_S2_MUL : 1;
window.spS2Split = (P, u, n) => { const x = BYID[u.id]; if (!x) return n; const cap = u.cap || 0, l2 = Math.max(0, Math.min(x.c, n - cap)); P[x.f] = (P[x.f] || 0) - lv2(P, x) * x.q + l2 * x.q; return Math.min(n, cap); };
window.spS2Fix = function (v, k) { let out = 0; IT.forEach(x => { if (Math.floor(x.i / 7) === k) out += Math.min(x.c, Math.floor((v || 0) / x.q) % 128) * x.q; }); return out; };   // cut every level to its cap
const price = (P, x, lvl) => { const p = spPriceOf(P, x.u, x.u.cap + lvl); return Number.isFinite(p) ? p * SP_S2_MUL : Infinity; };
window.spS2Buy = function (P, id, all) {   // returns how many levels were bought
  const x = IT.find(y => y.u.id === id); if (!x || !P.s2 || P.su === 2) return 0;
  let n = 0;
  for (;;) { const lv = lv2(P, x); if (lv >= x.c) break; const c = price(P, x, lv); if (!(c <= P.coins)) break; P.coins -= c; P[x.f] = (P[x.f] || 0) + x.q; n++; if (!all) break; }
  return n;
};
window.spS2Msg = () => spx('s2Open');
const TX = {
  UA: {head: 'ЕТАП II', btn: 'ЕТАП II', btnLock: 'ЕТАП II (закрито)', note: 'Другі рівні прокачок: ідуть далі за максимум, дорожчі в {m} разів, бонуси зростають далі. Лише звичайні монети (у сингулярності етап II не діє).', lock: 'Етап II відкриється, коли все вимаксовано: прокачки, гаджети, гіперзаряд і парадокси. Тоді в кожної з 16 прокачок з\u2019являться другі рівні: ще дорожче й ще більше бонусів.', buy: '+1', max: 'МАКС', maxed: 'МАКС. РІВЕНЬ', total: 'разом', close: 'Закрити', coins: 'Монети'},
  EN: {head: 'STAGE II', btn: 'STAGE II', btnLock: 'STAGE II (locked)', note: 'Second levels of the upgrades: they go on past the maximum, cost {m} times more, the bonuses keep growing. Normal coins only (stage II does not work in the singularity).', lock: 'Stage II opens when everything is maxed: upgrades, gadgets, hypercharge and paradoxes. Then each of the 16 upgrades gets second levels: dearer and even more bonuses.', buy: '+1', max: 'MAX', maxed: 'MAX LEVEL', total: 'total', close: 'Close', coins: 'Coins'}
};
const T = () => TX[(typeof spLangNow === 'function' && spLangNow() === 'EN') ? 'EN' : 'UA'];
const css = `
.s2-btn{display:flex;align-items:center;justify-content:center;gap:8px;width:100%;margin:0 0 10px;padding:10px 12px;font:inherit;font-size:12px;letter-spacing:.2em;border-radius:12px;cursor:pointer;color:inherit;border:1px solid var(--warm);background:linear-gradient(90deg,rgba(var(--a),.28),rgba(255,200,90,.22))}
.s2-btn.lock{opacity:.55;border-color:rgba(255,255,255,.25);background:rgba(255,255,255,.05)}
.s2-btn.can{animation:s2Pulse 1.6s ease-in-out infinite}
@keyframes s2Pulse{50%{box-shadow:0 0 18px rgba(255,200,90,.6)}}
.s2-ov{position:fixed;z-index:180;display:none;flex-direction:column;overflow:hidden;box-sizing:border-box;border:1px solid var(--warm);border-radius:inherit;background:rgba(var(--p),.985);backdrop-filter:blur(16px);box-shadow:0 0 0 1px rgba(var(--a),.4),0 24px 70px rgba(0,0,0,.65)}
.s2-ov.open{display:flex;animation:s2In .22s ease-out}
@keyframes s2In{from{opacity:0;transform:translateY(10px) scale(.98)}}
.s2-top{display:flex;align-items:center;justify-content:space-between;gap:10px;padding:12px 14px 8px;border-bottom:1px solid rgba(255,255,255,.1)}
.s2-top b{font-size:15px;letter-spacing:.22em;color:var(--warm)}
.s2-top .s2-coins{font-size:11px;opacity:.75;margin-left:auto}
.s2-x{font:inherit;font-size:16px;line-height:1;width:30px;height:30px;border-radius:9px;border:1px solid rgba(255,255,255,.25);background:rgba(255,255,255,.06);color:inherit;cursor:pointer}
.s2-body{flex:1;overflow-y:auto;padding:8px 12px 14px}
`;
const st = document.createElement('style'); st.textContent = css; document.head.appendChild(st);
const E = {ov: null, body: null, rows: {}, lang: '', P: null, open: false, btn: null};
function saveNow(P) {
  try { if (typeof state !== 'undefined' && state.spinner === P && typeof save === 'function') { save(); return; } } catch (_) {}
  try { dirty = true; if (typeof push === 'function') push(); } catch (_) {}
}
const nmOf = u => { const k = 'pn_' + u.id, s = spx(k); return s === k ? (spx('hn_' + u.id) === 'hn_' + u.id ? u.id : spx('hn_' + u.id)) : s; };
const setT = (el, s) => { if (el.textContent !== s) el.textContent = s; };
function buildOv() {
  if (E.ov && E.ov.isConnected) return;
  const ov = document.createElement('div'); ov.className = 's2-ov'; E.ov = ov; E.rows = {};
  const top = document.createElement('div'); top.className = 's2-top'; const hb = document.createElement('b'), cn = document.createElement('span'); cn.className = 's2-coins'; const x = document.createElement('button'); x.type = 'button'; x.className = 's2-x'; x.textContent = '\u2715'; x.onclick = () => { E.open = false; place(); }; top.append(hb, cn, x);
  const body = document.createElement('div'); body.className = 's2-body'; const nt = document.createElement('p'); nt.className = 'ch-note'; body.appendChild(nt);
  ov.append(top, body); document.body.appendChild(ov); E.hb = hb; E.cn = cn; E.nt = nt; E.body = body;
  IT.forEach(xx => {
    const r = document.createElement('div'); r.className = 'ch-row'; const tp = document.createElement('div'); tp.className = 'ch-top'; const a = document.createElement('strong'), b = document.createElement('span'); b.className = 'ch-pill'; tp.append(a, b);
    const bar = document.createElement('div'); bar.className = 'ch-bar'; const bi = document.createElement('i'); bar.appendChild(bi);
    const num = document.createElement('div'); num.className = 'ch-num'; const n1 = document.createElement('span'), n2 = document.createElement('span'); num.append(n1, n2);
    const acts = document.createElement('div'); acts.className = 'ch-acts';
    ['1', 'all'].forEach(m => { const bt = document.createElement('button'); bt.type = 'button'; bt.dataset.id = xx.u.id; bt.dataset.m = m; acts.appendChild(bt); });
    r.append(tp, bar, num, acts); body.appendChild(r); E.rows[xx.u.id] = {x: xx, r, a, b, bi, n1, n2, b1: acts.children[0], b2: acts.children[1]};
  });
  body.onclick = e => { const b = e.target.closest && e.target.closest('button[data-id]'); if (!b || b.disabled) return; e.stopPropagation(); const P = E.P; if (!P) return; if (spS2Buy(P, b.dataset.id, b.dataset.m === 'all')) { saveNow(P); spuiS2(P); } };
  ov.addEventListener('pointerdown', e => e.stopPropagation());
}
function place() {   // the window lies exactly over the spinner panel
  if (!E.ov) return; const pop = document.getElementById('spPopup'), r = pop && pop.getBoundingClientRect();
  const show = E.open && r && r.width > 40 && getComputedStyle(pop).display !== 'none';
  E.ov.classList.toggle('open', !!show); if (!show) return;
  E.ov.style.left = r.left + 'px'; E.ov.style.top = r.top + 'px'; E.ov.style.width = r.width + 'px'; E.ov.style.height = r.height + 'px';
}
window.spuiS2 = function () { const b = document.getElementById('spS2Btn'); if (b) b.remove(); if (E.ov) { E.ov.remove(); E.ov = null; } };   // 3.98: no window and no button any more
   // the panel can be moved or resized
})();
