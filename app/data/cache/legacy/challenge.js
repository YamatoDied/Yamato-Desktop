/* YD 3.98: a challenge now STARTS FROM ZERO: your whole run is copied away (zcoins, zupMax ... in the save), the game is reset (no upgrades, gadgets, prestiges, skins, bonuses at all) and the goal is played on its own.
   When the goal is reached, or when you press STOP, the copy is put back and your own progress returns exactly as it was (the challenge progress of a stopped one is lost). All numbers are calibrated for a start from zero.
   OLD NOTE (3.97): CHALLENGES (loaded by index.html and spinner-window.html AFTER spinner-shared.js).
   A challenge is a long goal with its own rules. You START one in the ACHIEVEMENTS tab of the spinner; while it is active some things are switched OFF
   (read as 0 by the view spChP, the same trick the singularity uses), and what you do counts toward the goal (turns / coins / seconds at high speed).
   - You keep all your progress of the normal game: nothing is spent or reset (only a no-prestige challenge breaks when you prestige).
   - STOP pauses a challenge (the progress stays); RESET PROGRESS (two taps) starts the goal again. Only one challenge is active at a time.
   - A finished challenge gives a LEGENDARY WALLPAPER (scenes.js: the scenes with a 6th field = the number of the challenge) and stays done forever.
   - Saved as plain numbers (the host only takes integers): chA = the active one (0 = none), chD = done (one bit each), cpa..cph = progress of challenge 1..8.
   - ALL the numbers (goals, rules, rewards) are in the table CH below: change them there. */
(function () {
'use strict';

/* m: what is counted: 't' = full turns, 'c' = coins earned, 's' = seconds spent at 90% of the top speed or more
   z: what is switched off: gad = gadgets, upg = upgrades (the ordinary ones), skin = the skin, pres = prestige bonuses (and the tree), late = hypercharge, paradoxes, minis, the tree
   hand: no hand clicks and no hold (only the automatic things spin the spinner)      np: a prestige breaks the challenge (the progress goes to 0)  */
const CH = [
  {id: 1,  k: 'clean',    m: 't', n: 500000,  z: ['gad']},
  {id: 2,  k: 'spart',    m: 't', n: 150000,  z: ['upg']},
  {id: 3,  k: 'pure',     m: 't', n: 50000,   z: ['upg', 'gad', 'skin', 'pres', 'late']},
  {id: 4,  k: 'zen',      m: 't', n: 40000,   z: [], nohold: true},
  {id: 5,  k: 'marathon', m: 's', n: 7200,    z: []},
  {id: 6,  k: 'nopres',   m: 'c', n: 1e9,     z: [], np: true},
  {id: 7,  k: 'minimal',  m: 't', n: 400000,  z: ['late']},
  {id: 8,  k: 'omega',    m: 't', n: 1000000, z: ['gad', 'skin', 'late']},
  {id: 9,  k: 'sprint',   m: 's', n: 3600,    z: ['upg']},
  {id: 10, k: 'tycoon',   m: 'c', n: 3e8,     z: ['gad', 'late']},
  {id: 11, k: 'ironman',   m: 'c', n: 3e10,    z: ['gad'], np: true, my: true},
  {id: 12, k: 'endless',   m: 's', n: 18000,   z: ['late'], my: true},
  {id: 13, k: 'ascend',    m: 't', n: 2000000, z: ['gad', 'skin', 'pres', 'late'], my: true}
];
const MID = CH.length + 1;   // the number of the 'all done' wallpaper

const RW = {1: 'lgalaxy', 2: 'lblackhole', 3: 'lcrystal', 4: 'lzen', 5: 'lstorm', 6: 'lgold', 7: 'lnova', 8: 'lomega', 9: 'lsprint', 10: 'ltycoon', 11: 'mquasar', 12: 'mmandala', 13: 'mtunnel', 14: 'lmaster'};   // the legendary wallpapers (scenes.js)
const FAST = .9;   // MARATHON: the speed counts from 90% of the top speed
const FLD = id => id <= 8 ? 'cp' + String.fromCharCode(96 + id) : 'cq' + String.fromCharCode(96 + id - 8);
const byId = id => CH.find(c => c.id === id) || null;
const bitOf = id => Math.pow(2, id - 1);
const isDone = (P, id) => !!P && Math.floor((P.chD || 0) / bitOf(id)) % 2 === 1;
const allDone = P => CH.every(c => isDone(P, c.id));
const active = P => (P && P.su !== 2 && P.chA) ? byId(P.chA) : null;
const prog = (P, c) => Math.min(c.n, Math.max(0, P[FLD(c.id)] || 0));

/* ---------- the view that switches things off ---------- */
const GRP = {gad: new Set(), upg: new Set()}, NXL = {gad: [], upg: []};
SP_UPS.forEach(u => { const g = u.grp === 'gad' ? 'gad' : 'upg'; if (u.pk === undefined) GRP[g].add(u.f); else NXL[g].push(u); });
const EXTRA = {skin: ['skin'], pres: ['pres', 'pt'], late: ['hy', 'px', 'mn', 'mi', 'pt']};
const VIEWS = new WeakMap();
function zeroSet(c) { const s = new Set(); c.z.forEach(g => { if (GRP[g]) GRP[g].forEach(k => s.add(k)); if (EXTRA[g]) EXTRA[g].forEach(k => s.add(k)); }); return s; }
window.spChP = function (P) {
  const c = active(P); if (!c || !c.z.length) return P;
  let e = VIEWS.get(P); if (e && e.id === c.id) return e.v;
  const zero = zeroSet(c), nx = []; c.z.forEach(g => { if (NXL[g]) NXL[g].forEach(u => nx.push(u)); });
  const v = new Proxy(P, {get: (t, k) => {
    if (typeof k === 'string') {
      if (zero.has(k)) return 0;
      if (k === 'nx' && nx.length) { let n = t.nx || 0; nx.forEach(u => { n -= (Math.floor((t.nx || 0) / spNxQ(u)) % spNxM(u)) * spNxQ(u); }); return Math.max(0, n); }
    }
    return t[k];
  }});
  VIEWS.set(P, {id: c.id, v}); return v;
};
window.spChBlocks = function (P, u) { const c = active(P); if (!c || !u) return false; return u.grp === 'gad' ? c.z.indexOf('gad') >= 0 : c.z.indexOf('upg') >= 0; };
window.spChNoHand = function (P) { const c = active(P); return !!(c && c.hand); };
window.spChNoHold = function (P) { const c = active(P); return !!(c && (c.hand || c.nohold)); };

/* ---------- 3.98: the copy of the run (start from zero / put it back) ---------- */
const ZERO1 = {skins: 1};
function stashOut(P) {   // copy the whole run away, then reset it
  if (P.chS) return;
  YD_ZK.forEach(k => { P[ydZn(k)] = Math.max(0, Math.round(P[k] || 0)); });
  YD_ZK.forEach(k => { P[k] = ZERO1[k] || 0; });
  P.chS = 1; CARRY.c = 0; CARRY.s = 0;
}
function stashBack(P) {   // put the run back
  if (!P.chS) return;
  YD_ZK.forEach(k => { P[k] = P[ydZn(k)] || 0; P[ydZn(k)] = 0; });
  P.chS = 0; CARRY.c = 0; CARRY.s = 0;
}
function resetRun(P) { YD_ZK.forEach(k => { P[k] = ZERO1[k] || 0; }); P[FLD(P.chA)] = 0; CARRY.c = 0; CARRY.s = 0; }

/* ---------- progress ---------- */
const CARRY = {c: 0, s: 0};
function add(P, c, n) { const f = FLD(c.id); P[f] = Math.min(c.n, (P[f] || 0) + n); }
window.spChTurns = function (P, n) { const c = active(P); if (!c || c.m !== 't') return; n = Math.floor(n); if (n > 0) add(P, c, n); };
window.spChCoins = function (P, n) {
  const c = active(P); if (!c || c.m !== 'c') return;
  CARRY.c += n; const k = Math.floor(CARRY.c); if (k > 0) { CARRY.c -= k; add(P, c, k); }
};
window.spChAdvance = function (P, w, dt) {
  const c = active(P); if (!c || c.m !== 's' || !(w > 0) || !(dt > 0)) return;
  let mx = 0; try { mx = spMaxW(P); } catch (_) {} if (!(mx > 0) || w < FAST * mx) return;
  CARRY.s += Math.min(.25, dt); const k = Math.floor(CARRY.s); if (k > 0) { CARRY.s -= k; add(P, c, k); }
};
window.spChPrestige = function (P) {
  const c = active(P); if (!c || !c.np) return;
  const f = FLD(c.id), had = P[f] || 0; P[f] = 0; CARRY.c = 0;
  if (had > 0 && typeof toast === 'function') toast(T().brk.replace('{n}', nm(c)));
};
window.spChScan = function (P) {   // sets the bit of every finished challenge; returns their numbers
  const got = []; if (!P || P.su === 2) return got;
  CH.forEach(c => { if (!isDone(P, c.id) && (P[FLD(c.id)] || 0) >= c.n) { P.chD = (P.chD || 0) + bitOf(c.id); if (P.chA === c.id) { P.chA = 0; stashBack(P); } got.push(c.id); } });
  return got;
};
window.ydChOwn = function (id, P) {   // (MID = all the challenges are done)
  P = P || (typeof state !== 'undefined' ? state.spinner : null); if (!P) return false;
  return id === MID ? allDone(P) : isDone(P, id);
};
window.YD_CH = CH; window.YD_CH_RW = RW;
if (typeof state !== 'undefined' && typeof SECONDARY !== 'undefined') {   // the wallpaper page: a legendary scene is locked until chD says it is earned, so look again when chD changes (also at start)
  let lastD = '';
  setInterval(() => { try { const d = ((state.spinner && state.spinner.chD) || 0) + '_' + ((state.spinner && state.spinner.wl) || 0); if (d === lastD) return; lastD = d; if (state.scene && typeof applyPalette === 'function') applyPalette(); if (typeof ydScUi === 'function' && document.getElementById('sceneGrid') && document.getElementById('sceneGrid').children.length) ydScUi(); } catch (_) {} }, 1500);
}
window.ydChName = id => id === MID ? T().master : (byId(id) ? T()[byId(id).k][0] : '');   // for the lock text in scenes.js

/* ---------- texts ---------- */
const TX = {
  UA: {
    head: 'ЧЕЛЕНДЖІ (ДОВГІ ВИПРОБУВАННЯ)', note: 'Довгі випробування зі своїми правилами. Поки челендж активний, дещо вимкнено, а зроблене рахується до мети. Челендж починається З НУЛЯ (без прокачок, бонусів і престижів), а твій звичайний прогрес ховається й повертається, коли виконаєш челендж або зупиниш його. За кожен челендж дається ЛЕГЕНДАРНА ШПАЛЕРА для столу (Edit -> СТИЛЬ -> КОЛЬОРИ, там їх можна подивитися наперед).',
    sum: 'Виконано {a} з {b}', now: 'ЗАРАЗ ЙДЕ:', none: 'Жодного челенджу не запущено.', start: 'ПОЧАТИ', sure: 'ТОЧНО? ТИСНИ ЩЕ', stop: 'ЗУПИНИТИ (ПОВЕРНУТИ МІЙ ПРОГРЕС)', rst: 'СПОЧАТКУ', rstSure: 'ТОЧНО? ЩЕ РАЗ', done: '\u2713 ВИКОНАНО',
    on: 'ТРИВАЄ', eta: 'ще приблизно {t}', turns: 'обертів', coins: 'монет', rule: 'Правила: ', reward: 'Нагорода: легендарна шпалера «{s}»', rewardM: 'Нагорода: МІФІЧНА шпалера «{s}»', rewardAll: 'Нагорода: МІФІЧНА шпалера «{s}» (за ВСІ челенджі)',
    started: 'Челендж почато: {n}', paused: 'Челендж зупинено: {n}. Твій прогрес повернувся.', brk: 'Челендж провалено: {n}. Престиж скинув прогрес.', h: 'год', m: 'хв', s: 'с', master: 'Усі челенджі',
    done1: 'ЧЕЛЕНДЖ ВИКОНАНО: {a} - нагорода: шпалера «{s}»!', doneAll: 'ВСІ ЧЕЛЕНДЖІ ВИКОНАНО! Нагорода: міфічна шпалера «{s}»!',
    rules: {gad: 'гаджети вимкнені', upg: 'прокачки вимкнені', skin: 'скін вимкнений', pres: 'бонуси престижу вимкнені', late: 'гіперзаряд, парадокси, мініки й дерево вимкнені', hand: 'кліки й утримання не працюють (тільки автоклікер, турбо, мотор і генератор)', nohold: 'утримання не працює: тільки кліки й автоматика', start0: 'старт з нуля: усе твоє ховається і повернеться, коли виконаєш або зупиниш', np: 'престиж скидає прогрес', excl: 'вічні (ексклюзивні) скіни не діють і їх не можна вдягнути', fast: 'рахується час на швидкості від 90% максимуму'},
    clean: ['Чисті руки', 'П\u2019ятсот тисяч обертів без жодного гаджета.', 'Спіральна галактика'],
    spart: ['Спартанець', 'Жодної прокачки за монети: тільки голі руки, гаджети, скіни й престижі.', 'Чорна діра'],
    pure: ['Голий спінер', 'Без прокачок, гаджетів, скіна, бонусів престижу й усього пізнього. Лише крутити.', 'Кришталевий палац'],
    zen: ['Дзен', 'Сорок тисяч обертів без утримання: тільки кліки та автоматика.', 'Дзен-сад'],
    marathon: ['Марафон', 'Дві години сумарно на швидкості від 90% максимуму.', 'Грозовий фронт'],
    nopres: ['Без престижу', 'Заробити мільярд монет, жодного разу не зробивши престиж. Престиж скидає прогрес.', 'Золота скарбниця'],
    minimal: ['Мінімалізм', 'Чотириста тисяч обертів без гіперзаряду, парадоксів, мініків і дерева престижу.', 'Наднова'],
    omega: ['Омега', 'Мільйон обертів без гаджетів, скіна, гіперзаряду, парадоксів і мініків. Справжній фінал.', 'Омега'],
    sprint: ['Спринт', 'Година сумарно на швидкості від 90% максимуму, але без прокачок.', 'Комета'],
    tycoon: ['Магнат', 'Заробити триста мільйонів монет без гаджетів і всього пізнього.', 'Золота лихоманка'],
    ironman: ['Залізна воля', 'Заробити тридцять мільярдів монет без престижу й гаджетів. Престиж скидає прогрес.', 'Квазар'],
    endless: ['Нескінченність', 'П\u2019ять годин сумарно на швидкості від 90% максимуму без гіперзаряду, парадоксів, мініків і дерева.', 'Жива мандала'],
    ascend: ['Вознесіння', 'Два мільйони обертів без гаджетів, скіна, бонусів престижу, гіперзаряду, парадоксів і мініків.', 'Тунель часу'],
    master: 'Серце Ямато'
  },
  EN: {
    head: 'CHALLENGES (LONG TRIALS)', note: 'Long trials with their own rules. While a challenge is active something is switched off, and what you do counts toward the goal. A challenge STARTS FROM ZERO (no upgrades, bonuses or prestiges) and your normal progress is put away; it comes back when you finish or stop the challenge. Every challenge gives a LEGENDARY WALLPAPER for the desktop (Edit -> STYLE -> COLOURS, you can preview them there).',
    sum: 'Done {a} of {b}', now: 'RUNNING NOW:', none: 'No challenge is running.', start: 'START', sure: 'SURE? TAP AGAIN', stop: 'STOP (GET MY PROGRESS BACK)', rst: 'RESTART', rstSure: 'SURE? AGAIN', done: '\u2713 DONE',
    on: 'RUNNING', eta: 'about {t} left', turns: 'turns', coins: 'coins', rule: 'Rules: ', reward: 'Reward: legendary wallpaper \u201c{s}\u201d', rewardM: 'Reward: MYTHIC wallpaper \u201c{s}\u201d', rewardAll: 'Reward: MYTHIC wallpaper \u201c{s}\u201d (for ALL the challenges)',
    started: 'Challenge started: {n}', paused: 'Challenge stopped: {n}. Your progress is back.', brk: 'Challenge failed: {n}. The prestige reset the progress.', h: 'h', m: 'min', s: 's', master: 'All challenges',
    done1: 'CHALLENGE DONE: {a} - reward: wallpaper \u201c{s}\u201d!', doneAll: 'ALL CHALLENGES DONE! Reward: mythic wallpaper \u201c{s}\u201d!',
    rules: {gad: 'gadgets are off', upg: 'upgrades are off', skin: 'the skin is off', pres: 'prestige bonuses are off', late: 'hypercharge, paradoxes, minis and the tree are off', hand: 'clicks and hold do nothing (only the autoclicker, turbo, motor and generator)', nohold: 'hold does nothing: only clicks and automation', start0: 'start from zero: all yours is put away and comes back when you finish or stop', np: 'a prestige resets the progress', excl: 'eternal (exclusive) skins do nothing and cannot be worn', fast: 'time at 90% of the top speed or more counts'},
    clean: ['Clean Hands', 'Half a million turns without a single gadget.', 'Spiral Galaxy'],
    spart: ['Spartan', 'No upgrades bought with coins: only bare hands, gadgets, skins and prestiges.', 'Black Hole'],
    pure: ['Naked Spinner', 'No upgrades, gadgets, skin, prestige bonuses or anything late. Just spin.', 'Crystal Palace'],
    zen: ['Zen', 'Forty thousand turns without holding: only clicks and automation.', 'Zen Garden'],
    marathon: ['Marathon', 'Two hours in total at 90% of the top speed or more.', 'Storm Front'],
    nopres: ['No Prestige', 'Earn a billion coins without ever making a prestige. A prestige resets the progress.', 'Golden Vault'],
    minimal: ['Minimalism', 'Four hundred thousand turns without hypercharge, paradoxes, minis or the prestige tree.', 'Supernova'],
    omega: ['Omega', 'A million turns without gadgets, skin, hypercharge, paradoxes and minis. The real finale.', 'Omega'],
    sprint: ['Sprint', 'One hour in total at 90% of the top speed or more, but with no upgrades.', 'Comet'],
    tycoon: ['Tycoon', 'Earn three hundred million coins without gadgets and anything late.', 'Gold Rush'],
    ironman: ['Iron Will', 'Earn thirty billion coins without prestige and gadgets. A prestige resets the progress.', 'Quasar'],
    endless: ['Infinity', 'Five hours in total at 90% of the top speed or more without hypercharge, paradoxes, minis and the tree.', 'Living Mandala'],
    ascend: ['Ascension', 'Two million turns without gadgets, skin, prestige bonuses, hypercharge, paradoxes and minis.', 'Time Tunnel'],
    master: 'Heart of Yamato'
  }
};
const lang = () => (typeof spLangNow === 'function' && spLangNow() === 'EN') ? 'EN' : 'UA';
const T = () => TX[lang()];
const nm = c => T()[c.k][0];
const fill = (s, o) => s.replace(/\{(\w+)\}/g, (m, k) => o[k] !== undefined ? o[k] : m);
window.spChMsg = function (id) {
  const t = T();
  if (id === MID) return fill(t.doneAll, {s: t.master});
  const c = byId(id); return c ? fill(t.done1, {a: t[c.k][0], s: t[c.k][2]}) : '';
};
const fmtTime = sec => { sec = Math.max(0, Math.round(sec)); const t = T(), h = Math.floor(sec / 3600), m = Math.floor(sec % 3600 / 60); return h > 0 ? h + ' ' + t.h + ' ' + m + ' ' + t.m : m > 0 ? m + ' ' + t.m : sec + ' ' + t.s; };
const fmtVal = (c, v) => c.m === 's' ? fmtTime(v) : spFmt(v) + ' ' + (c.m === 'c' ? T().coins : T().turns);
const rulesOf = c => { const t = T().rules, a = []; c.z.forEach(g => { if (t[g]) a.push(t[g]); }); a.unshift(t.start0, t.excl); if (c.hand) a.push(t.hand); if (c.nohold) a.push(t.nohold); if (c.np) a.push(t.np); if (c.m === 's') a.push(t.fast); return a.join('; '); };

/* ---------- the block in the ACHIEVEMENTS tab ---------- */
const css = `
.ch-box{margin:2px 0 14px;padding:10px 10px 8px;border-radius:14px;border:1px solid rgba(var(--a),.35);background:linear-gradient(180deg,rgba(var(--a),.10),rgba(var(--a),.03))}
.ch-head{display:flex;align-items:baseline;justify-content:space-between;gap:10px}
.ch-head b{font-size:13px;letter-spacing:.16em}.ch-head small{font-size:10.5px;opacity:.65}
.ch-note{font-size:10.5px;line-height:1.4;opacity:.62;margin:5px 0 8px}
.ch-now{font-size:11px;padding:6px 9px;margin:0 0 8px;border-radius:9px;background:rgba(var(--a),.16);border:1px solid rgba(var(--a),.4)}
.ch-row{position:relative;padding:9px 10px 9px;margin:6px 0;border-radius:11px;border:1px solid rgba(255,255,255,.08);background:rgba(0,0,0,.14)}
.ch-row.act{border-color:var(--accent);box-shadow:0 0 0 1px var(--accent),0 0 18px rgba(var(--a),.28)}
.ch-row.done{border-color:rgba(120,230,150,.45);background:rgba(60,160,90,.10)}
.ch-top{display:flex;align-items:center;justify-content:space-between;gap:8px}
.ch-top strong{font-size:12.5px;letter-spacing:.06em}
.ch-pill{font-size:9.5px;letter-spacing:.12em;padding:2px 8px;border-radius:99px;border:1px solid rgba(255,255,255,.2);opacity:.85;white-space:nowrap}
.ch-row.act .ch-pill{border-color:var(--accent);color:var(--accent);opacity:1}
.ch-row.done .ch-pill{border-color:rgba(120,230,150,.6);color:#8fe8a8;opacity:1}
.ch-goal{font-size:11px;line-height:1.38;opacity:.82;margin:4px 0 2px}
.ch-rule{font-size:10px;line-height:1.35;opacity:.58;margin:2px 0}
.ch-rw{font-size:10px;line-height:1.35;margin:2px 0 6px;color:var(--warm)}
.ch-bar{height:7px;border-radius:99px;background:rgba(255,255,255,.1);overflow:hidden;margin:6px 0 3px}
.ch-bar i{display:block;height:100%;width:0;border-radius:99px;background:linear-gradient(90deg,var(--accent),var(--warm));transition:width .4s ease}
.ch-num{display:flex;justify-content:space-between;gap:8px;font-size:10px;opacity:.72}
.ch-acts{display:flex;gap:6px;margin-top:7px}
.ch-acts button{flex:1;font:inherit;font-size:10.5px;letter-spacing:.08em;padding:6px 8px;border-radius:9px;border:1px solid rgba(var(--a),.5);background:rgba(var(--a),.14);color:inherit;cursor:pointer}
.ch-acts button.go{background:rgba(var(--a),.32);border-color:var(--accent)}
.ch-acts button.sure{background:rgba(255,170,60,.3);border-color:#ffb347}
.ch-acts button.sm{flex:0 0 auto;opacity:.75}
.ch-acts button:hover{filter:brightness(1.15)}
`;
const st = document.createElement('style'); st.textContent = css; document.head.appendChild(st);

const E = {box: null, rows: {}, sum: null, now: null, lang: '', sure: '', sureT: 0, samples: []};
function saveNow(P) {
  try { if (typeof state !== 'undefined' && state.spinner === P && typeof save === 'function') { save(); return; } } catch (_) {}
  try { dirty = true; if (typeof push === 'function') push(); } catch (_) {}
}
function refresh(P) { E.lang = ''; try { spuiChal(P); } catch (_) {} }
function act(P, id, a) {
  const c = byId(id); if (!c || isDone(P, id)) return;
  const key = a + id;
  if (a === 'go' || a === 'rst') {
    if (E.sure !== key) { E.sure = key; clearTimeout(E.sureT); E.sureT = setTimeout(() => { E.sure = ''; refresh(P); }, 3500); refresh(P); return; }
    E.sure = '';
    if (a === 'go') { P.chA && P.chA !== id && (P[FLD(P.chA)] = 0); stashOut(P); P.chA = id; resetRun(P); E.samples = []; saveNow(P); if (typeof toast === 'function') toast(fill(T().started, {n: nm(c)})); }
    else { resetRun(P); E.samples = []; saveNow(P); }
  } else if (a === 'stop') {
    P[FLD(id)] = 0; P.chA = 0; stashBack(P); saveNow(P); if (typeof toast === 'function') toast(fill(T().paused, {n: nm(c)}));
  }
  refresh(P);
}
function build(P) {
  const pane = document.querySelector('.sp-pane[data-pane="ach"]'); if (!pane) return false;
  const list = pane.querySelector('#spAchList'); if (!list) return false;
  let box = pane.querySelector('#spChBox'); if (!box) { box = document.createElement('div'); box.id = 'spChBox'; box.className = 'ch-box'; list.parentNode.insertBefore(box, list); }
  const t = T(); box.innerHTML = ''; E.rows = {};
  const hd = document.createElement('div'); hd.className = 'ch-head'; const hb = document.createElement('b'); hb.textContent = t.head; const hs = document.createElement('small'); hd.append(hb, hs); E.sum = hs;
  const nt = document.createElement('p'); nt.className = 'ch-note'; nt.textContent = t.note;
  const nw = document.createElement('div'); nw.className = 'ch-now'; E.now = nw;
  box.append(hd, nt, nw);
  CH.concat([{id: MID, k: 'master', m: 'x', n: CH.length, z: []}]).forEach(c => {
    const r = document.createElement('div'); r.className = 'ch-row'; r.dataset.id = c.id;
    const top = document.createElement('div'); top.className = 'ch-top'; const nmE = document.createElement('strong'), pill = document.createElement('span'); pill.className = 'ch-pill'; top.append(nmE, pill);
    const goal = document.createElement('div'); goal.className = 'ch-goal'; const rule = document.createElement('div'); rule.className = 'ch-rule'; const rw = document.createElement('div'); rw.className = 'ch-rw';
    const bar = document.createElement('div'); bar.className = 'ch-bar'; const bi = document.createElement('i'); bar.appendChild(bi);
    const num = document.createElement('div'); num.className = 'ch-num'; const n1 = document.createElement('span'), n2 = document.createElement('span'); num.append(n1, n2);
    const acts = document.createElement('div'); acts.className = 'ch-acts';
    r.append(top, goal, rule, rw, bar, num, acts); box.appendChild(r);
    E.rows[c.id] = {c, r, nmE, pill, goal, rule, rw, bi, n1, n2, acts, sig: ''};
  });
  box.onclick = e => { const b = e.target.closest && e.target.closest('button[data-a]'); if (!b) return; e.stopPropagation(); const Pn = E.P; if (Pn) act(Pn, +b.dataset.id, b.dataset.a); };
  return true;
}
function setT(el, s) { if (el.textContent !== s) el.textContent = s; }
window.spuiChal = function (P) {
  if (!P) return; E.P = P;
  const pane = document.querySelector('.sp-pane[data-pane="ach"]'); if (!pane) return;
  let box = pane.querySelector('#spChBox');
  if (P.su === 2) { if (box) box.style.display = 'none'; return; }   // the singularity has its own achievements
  if (!box || !E.rows[1] || E.lang !== lang()) { if (!build(P)) return; box = pane.querySelector('#spChBox'); E.lang = lang(); }
  box.style.display = '';
  const t = T(), a = active(P), done = CH.filter(c => isDone(P, c.id)).length;
  setT(E.sum, fill(t.sum, {a: done, b: CH.length}));
  // the speed of the running challenge (for the estimate), from the last 2 minutes
  const nowMs = Date.now(); let eta = '';
  if (a) {
    const v = P[FLD(a.id)] || 0, S = E.samples; if (!S.length || nowMs - S[S.length - 1][0] > 4000) S.push([nowMs, v]); while (S.length > 40 || (S.length > 1 && nowMs - S[0][0] > 120000)) S.shift();
    if (S.length > 2) { const dt = (S[S.length - 1][0] - S[0][0]) / 1000, dv = S[S.length - 1][1] - S[0][1]; if (dt >= 15 && dv > 0) eta = fill(t.eta, {t: fmtTime((a.n - v) / (dv / dt))}); }
  }
  setT(E.now, a ? t.now + ' ' + nm(a) + ' \u00b7 ' + Math.floor(prog(P, a) / a.n * 100) + '%' + (eta ? ' \u00b7 ' + eta : '') : t.none);
  E.now.style.opacity = a ? 1 : .6;
  [...CH, {id: MID, k: 'master', m: 'x', n: CH.length, z: []}].forEach(c => {
    const R = E.rows[c.id]; if (!R) return; const m9 = c.id === MID;
    const dn = m9 ? allDone(P) : isDone(P, c.id), on = !m9 && !!a && a.id === c.id, v = m9 ? done : prog(P, c), pct = dn ? 100 : Math.min(100, v / c.n * 100);
    R.r.classList.toggle('done', dn); R.r.classList.toggle('act', on);
    setT(R.nmE, m9 ? t.master : t[c.k][0]); setT(R.pill, dn ? t.done : on ? t.on : '');
    setT(R.goal, m9 ? (lang() === 'EN' ? 'Finish all the challenges.' : 'Виконай усі челенджі.') : t[c.k][1]);
    setT(R.rule, m9 ? '' : t.rule + rulesOf(c)); R.rule.style.display = m9 ? 'none' : '';
    setT(R.rw, fill(m9 ? t.rewardAll : c.my ? t.rewardM : t.reward, {s: m9 ? t.master : t[c.k][2]}));
    R.bi.style.width = pct.toFixed(1) + '%';
    setT(R.n1, m9 ? v + ' / ' + c.n : fmtVal(c, v)); setT(R.n2, m9 ? '' : '/ ' + fmtVal(c, c.n));
    const sig = [dn ? 'd' : on ? 'a' : 'i', on && v > 0 ? 1 : 0, E.sure, lang(), m9 ? 0 : 1].join('|');
    if (R.sig !== sig) {
      R.sig = sig; R.acts.innerHTML = '';
      if (!dn && !m9) {
        const mkb = (cls, label, ac) => { const b = document.createElement('button'); b.type = 'button'; b.className = cls; b.textContent = label; b.dataset.a = ac; b.dataset.id = c.id; R.acts.appendChild(b); };
        if (on) mkb('', t.stop, 'stop'); else mkb('go' + (E.sure === 'go' + c.id ? ' sure' : ''), E.sure === 'go' + c.id ? t.sure : t.start, 'go');
        if (on && v > 0) mkb('sm' + (E.sure === 'rst' + c.id ? ' sure' : ''), E.sure === 'rst' + c.id ? t.rstSure : t.rst, 'rst');
      }
    }
  });
};
})();
