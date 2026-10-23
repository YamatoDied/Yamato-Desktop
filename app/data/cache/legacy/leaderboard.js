'use strict';
/* Yamato Desktop YD 3.41 - LEADERBOARD (tab RATING in the spinner panel).
   Loaded by BOTH pages that show the spinner (index.html and spinner-window.html), after spinner-shared.js and leaderboard-config.js.
   The database is a GitHub repository (see leaderboard-config.js):
   - READING: leaderboard.json of the repository (raw.githubusercontent.com, no key needed). It holds every player: a hash of the secret id, the nickname,
     prestiges (p), turns of all time (t) and coins (c). The three tops are sorted here.
   - WRITING: the game cannot write to a repository without a key, so it opens an issue titled "LB" with its numbers (the key in leaderboard-config.js can ONLY create issues
     in that one repository). A GitHub Action in the repository checks the numbers, updates leaderboard.json and closes the issue (a minute or two).
   - NICKNAMES: automatic "player12345"; the player may choose his own (3-16 characters, letters / digits / _ / -, unique, not case sensitive). The repository decides who gets a name:
     the game checks the list first, the Action checks again. The nickname is stored inside the spinner object (a flat object of numbers: it is packed into two numbers, see lbPack).
   - The page that is "active" sends (the wallpaper widget, or the own window while it is open): at most once per 15 minutes and only when something changed; a prestige and a new nickname go sooner. */

const LB_VER = '3.41';
const LB_CS = 'abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-';   // 64 characters, value 0 of a packed character = "end of the nickname"
const LB_NICK_RX = /^[A-Za-z0-9_-]{3,16}$/;
const LB_EVERY = 5 * 60e3, LB_MIN_GAP = 60e3, LB_TOP = 50;
const LB = {hooks: null, board: null, boardAt: 0, fetching: null, err: '', fetchRetry: 0, cat: 'p', msg: '', msgAt: 0, pending: null, force: false, nextTry: 0, sentAt: 0, sent: null,
  t0: 0, hFor: '', h: '', sig: '', mounted: false, inited: false, sendErr: ''};
const lbCfg = () => (typeof window !== 'undefined' && window.LB_CFG) || {};
const lbP = () => (LB.hooks && LB.hooks.get()) || null;

/* ---------- the nickname packed into numbers (8 characters per number, 65 values per character: 0 = end, 1..64 = LB_CS) ---------- */
function lbPack(str) { let v = 0; for (let i = 0; i < 8; i++) v = v * 65 + (i < str.length ? LB_CS.indexOf(str[i]) + 1 : 0); return v; }
function lbUnpack(v) {
  const d = []; for (let i = 7; i >= 0; i--) { d[i] = v % 65; v = Math.floor(v / 65); }
  let s = ''; for (const x of d) { if (!x) break; s += LB_CS[x - 1]; }
  return s;
}
const lbNickEnc = n => [lbPack(n.slice(0, 8)), lbPack(n.slice(8, 16))];
const lbNickDec = (a, b) => lbUnpack(a || 0) + lbUnpack(b || 0);

/* ---------- SHA-256 (small, so it works on every page; the repository only ever sees the hash of the id) ---------- */
const LB_K = [0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5, 0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
  0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da, 0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
  0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85, 0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
  0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3, 0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2];
function lbSha(str) {   // ASCII text -> 64 hex characters
  const m = []; for (let i = 0; i < str.length; i++) m.push(str.charCodeAt(i) & 255);
  const bits = m.length * 8; m.push(0x80); while (m.length % 64 !== 56) m.push(0);
  for (let i = 7; i >= 0; i--) m.push(i > 3 ? 0 : (bits >>> (i * 8)) & 255);
  const H = [0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19], w = new Array(64);
  const rr = (x, n) => (x >>> n) | (x << (32 - n));
  for (let o = 0; o < m.length; o += 64) {
    for (let i = 0; i < 16; i++) w[i] = ((m[o + i * 4] << 24) | (m[o + i * 4 + 1] << 16) | (m[o + i * 4 + 2] << 8) | m[o + i * 4 + 3]) | 0;
    for (let i = 16; i < 64; i++) { const a = w[i - 15], b = w[i - 2]; w[i] = (w[i - 16] + (rr(a, 7) ^ rr(a, 18) ^ (a >>> 3)) + w[i - 7] + (rr(b, 17) ^ rr(b, 19) ^ (b >>> 10))) | 0; }
    let [a, b, c, d, e, f, g, h] = H;
    for (let i = 0; i < 64; i++) {
      const t1 = (h + (rr(e, 6) ^ rr(e, 11) ^ rr(e, 25)) + ((e & f) ^ (~e & g)) + LB_K[i] + w[i]) | 0, t2 = ((rr(a, 2) ^ rr(a, 13) ^ rr(a, 22)) + ((a & b) ^ (a & c) ^ (b & c))) | 0;
      h = g; g = f; f = e; e = (d + t1) | 0; d = c; c = b; b = a; a = (t1 + t2) | 0;
    }
    H[0] = (H[0] + a) | 0; H[1] = (H[1] + b) | 0; H[2] = (H[2] + c) | 0; H[3] = (H[3] + d) | 0; H[4] = (H[4] + e) | 0; H[5] = (H[5] + f) | 0; H[6] = (H[6] + g) | 0; H[7] = (H[7] + h) | 0;
  }
  return H.map(x => ('00000000' + (x >>> 0).toString(16)).slice(-8)).join('');
}

/* ---------- who am I ---------- */
function lbRnd() {
  try { const a = new Uint32Array(2); crypto.getRandomValues(a); return (a[0] * 2097152 + (a[1] >>> 11)) % 8.9e15 + 1; } catch (_) {}
  return Math.floor(Math.random() * 8.9e15) + 1;
}
function lbEnsure(P) { if (!P.lbIdA || !P.lbIdB) { P.lbIdA = lbRnd(); P.lbIdB = lbRnd(); if (LB.hooks) LB.hooks.touch(); } }
const lbIdStr = P => P.lbIdA + '-' + P.lbIdB;
const lbAuto = P => 'player' + (10000 + (P.lbIdA % 90000));
const lbCustom = P => lbNickDec(P.lbNickA, P.lbNickB);
function lbMyH(P) {
  if (!P.lbIdA || !P.lbIdB) return '';
  const id = lbIdStr(P); if (LB.hFor !== id) { LB.hFor = id; LB.h = lbSha(id).slice(0, 32); }
  return LB.h;
}
function lbRow(P) { const h = lbMyH(P); return h && LB.board ? LB.board.players.find(r => r.h === h) || null : null; }
const lbShownNick = P => { const r = lbRow(P); return r ? r.n : (lbCustom(P) || lbAuto(P)); };

/* ---------- reading the board ---------- */
function lbFetch(force) {
  const c = lbCfg(); if (!c.repo) return Promise.resolve(null);
  const now = Date.now();
  if (LB.fetching) return LB.fetching;
  if (!force && LB.board && now - LB.boardAt < 60e3) return Promise.resolve(LB.board);
  const url = 'https://raw.githubusercontent.com/' + c.repo + '/' + (c.branch || 'main') + '/leaderboard.json?t=' + Math.floor(now / 20000);
  LB.fetching = fetch(url, {cache: 'no-store'})
    .then(r => { if (!r.ok) throw new Error(r.status === 404 ? 'the board file was not found in the repository' : 'GitHub answered ' + r.status); return r.json(); })
    .then(j => {
      const num = v => Number.isFinite(v) ? v : 0;
      const players = (j && Array.isArray(j.players) ? j.players : []).filter(r => r && typeof r.h === 'string' && typeof r.n === 'string').map(r => ({h: r.h, n: r.n.slice(0, 16), p: num(r.p), t: num(r.t), c: num(r.c), u: String(r.u || '')}));
      LB.board = {players, updated: Date.parse(j && j.updated) || 0}; LB.boardAt = Date.now(); LB.err = ''; LB.fetchRetry = 0;
      lbAfterBoard();
      return LB.board;
    })
    .catch(e => { LB.err = String((e && e.message) || e); LB.fetchRetry = Date.now() + 30e3; return null; })
    .then(r => { LB.fetching = null; if (LB.mounted) lbRender(lbP(), true); return r; });
  return LB.fetching;
}
function lbAfterBoard() {   // did the repository accept the nickname we asked for?
  const P = lbP(), pd = LB.pending; if (!P || !pd) return;
  const row = lbRow(P);
  if (row && row.n.toLowerCase() === pd.nick.toLowerCase()) { LB.pending = null; lbSay('Nickname set: ' + row.n); if (LB.hooks.toast) LB.hooks.toast('Nickname: ' + row.n); return; }
  if (Date.now() - pd.at > 4 * 60e3 && LB.board.updated > pd.at) {   // the repository has worked since, and the name is still not ours
    LB.pending = null;
    if (row && !/^player\d+$/i.test(row.n)) { const e = lbNickEnc(row.n); P.lbNickA = e[0]; P.lbNickB = e[1]; } else { P.lbNickA = 0; P.lbNickB = 0; }
    LB.hooks.touch(); lbSay('The nickname "' + pd.nick + '" was not accepted (taken?). Your name is ' + lbShownNick(P) + '.');
    if (LB.hooks.toast) LB.hooks.toast('Nickname was not accepted');
  }
}

/* ---------- writing (an issue "LB") ---------- */
function lbChanged(P) {
  const s = LB.sent; if (!s) return true;
  return P.tot !== s.t || P.pres !== s.p || (lbCustom(P) || lbAuto(P)) !== s.n || Math.abs(P.coins - s.c) > Math.max(10, s.c * .2);
}
function lbSubmit() {
  const P = lbP(), c = lbCfg();
  if (!P || P.lbOff || !c.repo || !c.token || P.chS || window.ADMIN_SNAP) return Promise.resolve(false);   // 3.61: the ADMIN test mode never sends anything
  lbEnsure(P);
  const custom = lbCustom(P), body = {id: lbIdStr(P), n: custom || lbAuto(P), a: custom ? 0 : 1, p: P.pres | 0, t: P.tot, c: P.coins, v: LB_VER};
  LB.sentAt = Date.now(); LB.force = false;
  try { localStorage.setItem('yd_lb_sent', String(LB.sentAt)); } catch (_) {}
  return fetch('https://api.github.com/repos/' + c.repo + '/issues', {
    method: 'POST', cache: 'no-store',
    headers: {Authorization: 'Bearer ' + c.token, Accept: 'application/vnd.github+json', 'X-GitHub-Api-Version': '2022-11-28', 'Content-Type': 'application/json'},
    body: JSON.stringify({title: 'LB', body: JSON.stringify(body)})
  }).then(r => {
    if (r.status === 201) {
      LB.sent = {t: body.t, p: body.p, c: body.c, n: body.n}; LB.sendErr = ''; LB.nextTry = 0;
      setTimeout(() => lbFetch(true), 90e3); setTimeout(() => lbFetch(true), 5 * 60e3 + 20e3);   // look again after the Action had time to work
      return true;
    }
    const hour = 3600e3;
    if (r.status === 401) { LB.sendErr = 'The key in leaderboard-config.js was refused (wrong or expired).'; LB.nextTry = Date.now() + 6 * hour; }
    else if (r.status === 403 || r.status === 429) { LB.sendErr = 'GitHub limited the requests, will try again later.'; LB.nextTry = Date.now() + hour; }
    else if (r.status === 404 || r.status === 410 || r.status === 422) { LB.sendErr = 'GitHub refused the result (' + r.status + '): check the repository name and that Issues are on.'; LB.nextTry = Date.now() + 6 * hour; }
    else { LB.sendErr = 'GitHub answered ' + r.status + ', will try again.'; LB.nextTry = Date.now() + 10 * 60e3; }
    return false;
  }).catch(() => { LB.sendErr = 'No connection, will try again.'; LB.nextTry = Date.now() + 10 * 60e3; return false; });
}
function lbTick() {
  const P = lbP(); if (!P || !LB.hooks.active() || window.ADMIN_SNAP) return;   // 3.61: nothing is sent in the ADMIN test mode
  const now = Date.now(); if (!LB.t0) LB.t0 = now;
  if (now - LB.t0 < 40e3) return;   // not right at start-up
  if (!LB.boardAt && now >= LB.fetchRetry && !LB.fetching) lbFetch();
  if (P.lbOff || !lbCfg().token || now < LB.nextTry || LB.fetching) return;
  let last = LB.sentAt; try { last = Math.max(last, Number(localStorage.getItem('yd_lb_sent')) || 0); } catch (_) {}
  const gap = LB.force ? LB_MIN_GAP : LB_EVERY;
  if (now - last >= gap && (LB.force || lbChanged(P))) lbSubmit();
  else if (now - LB.boardAt > 20 * 60e3 && now >= LB.fetchRetry) lbFetch();   // keeps my nickname in sync with the repository
}
function lbKick() { LB.force = true; setTimeout(lbTick, 4000); }   // a prestige (or a new nickname): send soon
function lbInit(hooks) {
  if (LB.inited) return; LB.inited = true; LB.hooks = hooks;
  const P = lbP(); if (P) lbEnsure(P);
  setInterval(lbTick, 30e3);
}

/* ---------- choosing a nickname ---------- */
function lbSay(s) { LB.msg = s; LB.msgAt = Date.now(); if (LB.mounted) lbRender(lbP(), true); }
function lbSetNick(raw) {
  const P = lbP(), n = String(raw || '').trim(), c = lbCfg();
  if (!P) return;
  if (!LB_NICK_RX.test(n)) { lbSay('Use 3-16 characters: letters, digits, _ and -'); return; }
  if (/^player\d+$/i.test(n)) { lbSay('Names like player12345 are only given automatically.'); return; }
  if (!c.token) { lbSay('Nicknames need the key in leaderboard-config.js (sending is off).'); return; }
  if (n === lbShownNick(P)) { lbSay('That is already your name.'); return; }
  lbSay('Checking the name...');
  lbFetch(true).then(b => {
    if (!b) { lbSay('Could not check the name: ' + (LB.err || 'no connection') + '.'); return; }
    const me = lbMyH(P), taken = b.players.some(r => r.n.toLowerCase() === n.toLowerCase() && r.h !== me);
    if (taken) { lbSay('The name "' + n + '" is already taken.'); return; }
    const e = lbNickEnc(n); P.lbNickA = e[0]; P.lbNickB = e[1]; lbEnsure(P); LB.hooks.touch();
    LB.pending = {nick: n, at: Date.now()}; LB.force = true;
    lbSay('Name "' + n + '" sent. It appears in the table in a minute or two.');
    lbSubmit().then(ok => { if (!ok) lbSay('The name is saved here but could not be sent yet: ' + (LB.sendErr || 'try later') ); });
  });
}

/* ---------- the tab ---------- */
function lbPaneHtml() {
  return '<div class="sp-buymode lb-cats" role="group"><button type="button" data-c="p">PRESTIGE</button><button type="button" data-c="t">TOTAL TURNS</button><button type="button" data-c="c">COINS NOW</button></div>' +
    '<div id="lbMe" class="lb-me"></div><div id="lbList" class="lb-list"></div><div id="lbFoot" class="lb-foot"></div>' +
    '<div class="sp-sub lb-sub">YOUR NICKNAME</div><div class="lb-nick"><input id="lbNickIn" type="text" maxlength="16" autocomplete="off" spellcheck="false" placeholder="3-16 characters"><button id="lbSet" class="lb-set" type="button">SET</button></div>' +
    '<p id="lbMsg" class="sp-note lb-msg"></p><p class="sp-note">Letters, digits, _ and -. Every name is unique. If the keyboard does not work on the wallpaper, open the spinner in its own window.</p>' +
    '<button id="lbOn" class="wide-btn" type="button"></button><button id="lbRef" class="wide-btn" type="button">REFRESH THE TABLE</button>';
}
function lbMount() {
  const q = id => document.getElementById(id); if (!q('lbList') || LB.mounted) return;
  LB.mounted = true;
  document.querySelectorAll('.lb-cats button').forEach(b => { b.onclick = () => { LB.cat = b.dataset.c; lbRender(lbP(), true); }; });
  const inp = q('lbNickIn');
  ['keydown', 'keyup', 'keypress'].forEach(ev => inp.addEventListener(ev, e => e.stopPropagation()));   // typing must not reach the hotkeys of the page
  inp.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); lbSetNick(inp.value); } });
  q('lbSet').onclick = () => lbSetNick(inp.value);
  q('lbOn').onclick = () => { const P = lbP(); if (!P) return; P.lbOff = P.lbOff ? 0 : 1; LB.hooks.touch(); if (!P.lbOff) lbKick(); lbRender(P, true); };
  q('lbRef').onclick = () => { lbSay('Loading...'); lbFetch(true).then(b => lbSay(b ? '' : 'Could not load the table: ' + LB.err + '.')); };
}
const lbVal = (cat, r) => cat === 'p' ? '★ ' + r.p : cat === 't' ? spAbbr(r.t) : spFmt(r.c);
const lbAgo = ms => { const s = Math.max(0, Math.round((Date.now() - ms) / 1000)); return s < 90 ? s + ' s' : s < 5400 ? Math.round(s / 60) + ' min' : Math.round(s / 3600) + ' h'; };
function lbRender(P, force) {
  if (!LB.mounted || !P) return;
  const q = id => document.getElementById(id), now = Date.now();
  document.querySelectorAll('.lb-cats button').forEach(b => b.classList.toggle('on', b.dataset.c === LB.cat));
  if (!LB.fetching && now >= LB.fetchRetry && now - LB.boardAt > 60e3) lbFetch();   // opening the tab loads a fresh table
  const set = (el, s) => { if (el && el.textContent !== s) el.textContent = s; };
  const cfg = lbCfg(), row = lbRow(P), cat = LB.cat;
  const on = q('lbOn'); set(on, P.lbOff ? 'NOT SHARING MY RESULTS (press to join)' : 'SHARING MY RESULTS (press to stop)'); on.classList.toggle('lb-off', !!P.lbOff);
  set(q('lbMsg'), LB.msg);
  // the list is rebuilt only when something it shows has changed
  const all = LB.board ? LB.board.players : [];
  const sig = [cat, LB.boardAt, row ? row.n + row.p + row.t + row.c : lbShownNick(P), all.length].join('|');
  if (sig !== LB.sig || force) {
    LB.sig = sig;
    const list = q('lbList'); list.textContent = '';
    if (!LB.board) { const d = document.createElement('div'); d.className = 'lb-empty'; d.textContent = LB.err ? 'Could not load the table: ' + LB.err + '.' : 'Loading the table...'; list.appendChild(d); }
    else if (!all.length) { const d = document.createElement('div'); d.className = 'lb-empty'; d.textContent = 'The table is empty. Be the first!'; list.appendChild(d); }
    else {
      const sorted = all.slice().sort((a, b) => b[cat] - a[cat] || b.t - a.t || (a.u < b.u ? -1 : a.u > b.u ? 1 : 0)), me = lbMyH(P);
      const add = (r, i, gap) => {
        const d = document.createElement('div'); d.className = 'lb-row' + (r.h === me ? ' me' : '') + (i < 3 ? ' top' + (i + 1) : '') + (gap ? ' gap' : '');
        ['lb-rk', 'lb-nm', 'lb-v'].forEach((c, k) => { const s = document.createElement('span'); s.className = c; s.textContent = k === 0 ? '#' + (i + 1) : k === 1 ? r.n : lbVal(cat, r); d.appendChild(s); });
        list.appendChild(d);
      };
      sorted.slice(0, LB_TOP).forEach((r, i) => add(r, i, false));
      const mi = sorted.findIndex(r => r.h === me); if (mi >= LB_TOP) add(sorted[mi], mi, true);
    }
    // my line
    const meEl = q('lbMe'), nm = lbShownNick(P);
    if (row && LB.board) {
      const sorted = LB.board.players.slice().sort((a, b) => b[cat] - a[cat] || b.t - a.t), rank = sorted.findIndex(r => r.h === row.h) + 1;
      set(meEl, nm + '  ·  #' + rank + ' of ' + sorted.length + '  ·  ' + lbVal(cat, row));
    } else set(meEl, nm + '  ·  not in the table yet' + (cfg.token && !P.lbOff ? ' (your numbers are sent soon)' : ''));
  }
  // the line under the table
  let foot = LB.board ? 'Table updated ' + lbAgo(LB.board.updated || LB.boardAt) + ' ago · ' + all.length + ' players. ' : '';
  if (!cfg.repo) foot = 'No repository is set in leaderboard-config.js.';
  else if (!cfg.token) foot += 'Sending is off: there is no key in leaderboard-config.js.';
  else if (P.lbOff) foot += 'You are not sending your results.';
  else if (LB.sendErr) foot += LB.sendErr;
  else foot += 'Your results are sent about every 5 minutes.';
  set(q('lbFoot'), foot);
}
