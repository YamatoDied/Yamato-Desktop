/* act5.js - Yamato 2.0 (stage 2.5): the widget ACTIVITY: how long every program was in front, for the last 24 hours or for the current session.
   The host counts (class Usage, GET /__activity) only while some monitor shows the widget. A session = since the last break of half an hour.
   state.sq.act = {m: 1 session / 0 day, w: window titles, d: the desktop counts too, c: {program: own category}} (sanitizeSq). sq2.js calls ydAct.draw() when the size or the settings change. */
(function () {
  'use strict';
  const el = document.getElementById('actWidget'), UA = () => state.uiLang !== 'EN', L = (u, e) => UA() ? u : e, HOST_ON = typeof HOST !== 'undefined' && !!HOST;
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c])), pad = n => (n < 10 ? '0' : '') + n;
  const A = () => state.sq.act, on = () => !(state.hidden && state.hidden.act), Z = () => el.dataset.z || '1x1';
  /* the order is fixed: it gives the colours (act5.css --uz-0 ...) */
  const CAT = {work: ['Робота', 'Work'], game: ['Ігри', 'Games'], web: ['Браузер', 'Browser'], media: ['Музика й відео', 'Music and video'], talk: ['Спілкування', 'Chats'], art: ['Творчість', 'Creative'], sys: ['Система', 'System'], other: ['Інше', 'Other']}, CK = Object.keys(CAT);
  const RULES = [   // looked for in the exe file or the Store id + the name, the first hit wins
    ['game', /minecraft|javaw|roblox|steam|epicgames|battle\.net|riotclient|valorant|league of|genshin|gog ?galaxy|ubisoft|ea ?desktop|xbox|playnite|osu!|\bcs2\b|dota/],
    ['talk', /telegram|discord|whatsapp|viber|signal|slack|teams|zoom|skype|messenger|thunderbird|outlook|olk\.exe|\bmail/],
    ['media', /spotify|vlc|mpc-|mpv|zunemusic|zunevideo|media ?player|itunes|apple ?music|deezer|foobar|aimp|winamp|netflix|megogo|stremio|plex|youtube/],
    ['art', /photoshop|illustrator|premiere|afterfx|after effects|lightroom|figma|blender|gimp|krita|inkscape|davinci|resolve|capcut|audacity|fl64|fl studio|ableton|reaper|obs(64|\.exe| studio)|paint|clipstudio|canva|cinema 4d|unity|unreal/],
    ['web', /chrome|msedge|firefox|opera|brave|vivaldi|browser|\barc\.exe/],
    ['work', /winword|excel|powerpnt|onenote|word\.exe|office|acrobat|acrord|sumatra|notepad|obsidian|notion|code\.exe|cursor|devenv|rider|idea|pycharm|webstorm|clion|studio|sublime|terminal|powershell|cmd\.exe|claude|chatgpt|codex|docker|postman|github|libreoffice|soffice|calc/],
    ['sys', /explorer|taskmgr|immersivecontrolpanel|systemsettings|control\.exe|mmc|regedit|wsclient|windowsstore|setup|install/]];
  const catOf = a => A().c[a.id] || (a.id === 'desk' ? 'sys' : a.g ? 'game' : (RULES.find(r => r[1].test((a.x + ' ' + a.n).toLowerCase())) || ['other'])[0]);
  const nameOf = a => a.id === 'desk' ? L('Робочий стіл', 'Desktop') : a.n;
  const col = k => 'var(--uz-' + CK.indexOf(k) + ')';
  const dur = s => { const m = Math.round(s / 60), h = Math.floor(m / 60); return m < 1 ? L('< 1 хв', '< 1 min') : (h ? h + L(' год', ' h') + (m % 60 ? ' ' : '') : '') + (m % 60 || !h ? m % 60 + L(' хв', ' min') : ''); };
  const shortDur = s => { const m = Math.round(s / 60); return m < 60 ? Math.max(1, m) + L(' хв', ' m') : Math.floor(m / 60) + ':' + pad(m % 60); };
  const clock = ms => { const d = new Date(ms); return pad(d.getHours()) + ':' + pad(d.getMinutes()); };
  const sum = a => a.reduce((n, x) => n + x[1], 0);
  let D = null, B = null, sent = null, open = null, openT = 0, sig = '', fill = () => {};   // D: what the host told, B: worked out from it, open: the program whose windows are shown

  function post(q) { return fetch('/__activity?' + q, {method: 'POST', headers: {'X-YD': '1'}}).catch(() => {}); }
  const get = q => fetch('/__activity' + q, {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : null).catch(() => null);
  function tell() {   // the host counts only for a widget that is on
    if (!HOST_ON) return; const s = 'on=' + (on() ? 1 : 0) + '&w=' + A().w; if (s === sent) return; sent = s; post(s + '&m=' + MON).then(() => setTimeout(poll, 300));
  }
  function poll() {
    if (!HOST_ON || !on() || document.hidden || document.documentElement.classList.contains('yd-paused')) return;
    get('').then(j => { if (!j || !j.a) return; D = j; if (!j.on) sent = null; paint(); });   // not counting: the program was started again
  }

  /* ================= the numbers ================= */
  function work() {
    const o = A(), now = D.s, live = new Set(), hour = s => Math.floor((s * 600 - new Date(s * 6e5).getTimezoneOffset() * 60) / 3600), bins = []; let from = now - 143, step = 6, bin;
    if (o.m) {
      D.a.forEach(a => a.s.forEach(x => live.add(x[0]))); from = live.size ? Math.max(...live) : now;
      while ([1, 2, 3].some(i => live.has(from - i))) from--;   // three empty slots in a row = a break
      const len = now - from + 1; step = [1, 2, 3, 6].find(s => len / s <= 24) || 6; for (let i = 0; i < Math.max(12, Math.ceil(len / step)); i++) bins.push({t: (from + i * step) * 6e5}); bin = s => Math.floor((s - from) / step);
    } else {
      const h = hour(now); let s = now; while (hour(s - 1) === h) s--;   // the first slot of this hour
      for (let i = 23; i >= 0; i--) bins.push({t: (s - i * 6) * 6e5}); from = Math.max(from, s - 138); bin = x => 23 - (h - hour(x));
    }
    bins.forEach(b => { b.c = {}; b.s = 0; b.a = {}; b.e = b.t + step * 6e5; });
    const cats = {}, list = D.a.filter(a => o.d || a.id !== 'desk').map(a => {
      const k = catOf(a); let s = 0;
      a.s.forEach(x => { const b = bins[bin(x[0])]; if (x[0] < from || !b) return; s += x[1]; b.s += x[1]; b.c[k] = (b.c[k] || 0) + x[1]; b.a[a.id] = (b.a[a.id] || 0) + x[1]; });
      cats[k] = (cats[k] || 0) + s; return {id: a.id, n: nameOf(a), k, s};
    }).filter(a => a.s >= 5).sort((a, b) => b.s - a.s);
    B = {bins, full: step * 600, list, from, tot: list.reduce((n, a) => n + a.s, 0), cats: CK.filter(k => cats[k] >= 30).map(k => [k, cats[k]])};
  }

  /* ================= drawing ================= */
  const ICO = {}, DESK = '<svg viewBox="0 0 24 24"><rect x="3" y="4.5" width="18" height="12" rx="2"/><path d="M9 20h6M12 16.5V20"/></svg>';
  function icons() {
    el.querySelectorAll('i[data-ico]').forEach(i => {
      const id = i.dataset.ico, put = u => { if (u) i.style.backgroundImage = 'url("' + u + '")'; else i.classList.add('uz-no'); };
      if (id === 'desk') return; if (id in ICO) return put(ICO[id]);
      fetch('/__activity?icon=' + id, {headers: {'X-YD': '1'}}).then(r => r.ok ? r.text() : '').then(u => put(ICO[id] = /^data:image\//.test(u) ? u : '')).catch(() => {});
    });
  }
  const ico = a => '<i class="uz-i" data-ico="' + esc(a.id) + '">' + (a.id === 'desk' ? DESK : '<u>' + esc(a.n.slice(0, 1).toUpperCase()) + '</u>') + '</i>';
  const row = (a, max, time) => '<button type="button" class="uz-r" data-id="' + esc(a.id || '') + '" title="' + esc(a.n) + '">' + (a.id ? ico(a) : '') + '<span>' + esc(a.n) + '</span><em>' + time(a.s) + '</em><s><b style="width:' + Math.max(2, a.s / max * 100).toFixed(1) + '%;background:' + col(a.k) + '"></b></s></button>';
  const head = () => '<div class="sq-head"><span>' + L('Активність', 'Activity') + '</span><span class="uz-sw">' + [L('Доба', 'Day'), L('Сесія', 'Session')].map((n, i) => '<button type="button" data-m="' + i + '" class="' + (A().m === i ? 'on' : '') + '">' + n + '</button>').join('') + '</span></div>';
  const since = () => A().m ? L('від ', 'since ') + clock(B.from * 6e5) : L('за останню добу', 'in the last 24 hours');
  function draw() {
    if (!on()) return; tell();
    if (!HOST_ON || !D) { el.innerHTML = '<div class="sq-in">' + head() + '<div class="sq-empty">' + (HOST_ON ? L('Рахую час…', 'Counting the time…') : L('Потрібна програма YamatoDesktop.exe', 'Needs YamatoDesktop.exe')) + '</div></div>'; return; }
    work(); fill(); if (open) return drawOpen();
    const z = Z(), n = {'1x1': 3, '2x1': 4, '1x2': 6, '2x2': 4, '3x1': 4, '3x2': 10}[z], legend = z === '2x2' || z[0] === '3', top = B.list[0];
    const seg = b => legend ? CK.filter(k => b.c[k] > 0).map(k => '<u style="flex-grow:' + b.c[k] + ';background:' + col(k) + '"></u>').join('') : '<u style="background:var(--accent)"></u>';
    const list = B.list.slice(0, n);
    el.innerHTML = '<div class="sq-in uz-in">' + head() + '<div class="uz-t"><b>' + dur(B.tot) + '</b><small>' + since() + '</small></div>' +
      '<div class="uz-ch"><div class="uz-bars">' + B.bins.map(b => '<div>' + (b.s ? '<i style="height:' + Math.min(100, Math.max(4, b.s / B.full * 100)).toFixed(1) + '%">' + seg(b) + '</i>' : '') + '</div>').join('') + '</div><div class="uz-ax"><span>' + clock(B.bins[0].t) + '</span><span>' + clock(B.bins[B.bins.length >> 1].t) + '</span><span>' + (A().m ? clock(B.bins[B.bins.length - 1].e) : L('зараз', 'now')) + '</span></div></div>' +
      (legend ? '<div class="uz-cats">' + B.cats.sort((a, b) => b[1] - a[1]).slice(0, z === '3x1' ? 4 : 6).map(c => '<span><i style="background:' + col(c[0]) + '"></i>' + L(CAT[c[0]][0], CAT[c[0]][1]) + '<b>' + shortDur(c[1]) + '</b></span>').join('') + '</div>' : '') +
      '<div class="uz-l">' + (top ? list.map(a => row(a, top.s, z === '2x2' || z === '3x2' ? dur : shortDur)).join('') : '<div class="sq-empty">' + L('Рахую час…', 'Counting the time…') + '</div>') + '</div></div>';
    icons();
  }
  /* the windows of one program */
  function drawOpen() {
    const a = B.list.find(x => x.id === open.id); if (!a) { open = null; return draw(); }
    const w = (open.w || []).map(x => ({n: x.n, k: a.k, s: sum(x.s.filter(s => s[0] >= B.from))})).filter(x => x.s >= 5).sort((x, y) => y.s - x.s), room = Math.max(1, Math.floor((el.clientHeight / (parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--wgs')) || 1) / (+el.style.getPropertyValue('--sq-k') || 1) - 96) / 31));
    const no = !open.w ? '' : !A().w ? L('Назви вікон вимкнено', 'Window titles are off') : L('Поки немає назв вікон', 'No window titles yet');
    el.innerHTML = '<div class="sq-in uz-in uz-open"><div class="sq-head"><span>' + esc(a.n) + '</span><button type="button" class="uz-back" aria-label="' + L('Назад', 'Back') + '">‹</button></div><div class="uz-t">' + ico(a) + '<div><b>' + dur(a.s) + '</b><small>' + L(CAT[a.k][0], CAT[a.k][1]) + '</small></div></div><div class="uz-l">' +
      (w.length ? w.slice(0, room).map(x => row(x, w[0].s, dur)).join('') : '<div class="sq-empty">' + no + '</div>') + '</div></div>';
    icons();
  }
  function paint() {   // only when something really changed: the tile keeps what is under the mouse
    if (!D || !on() || el.classList.contains('uz-hv')) return; const s = JSON.stringify(D.a) + D.s; if (s === sig && el.firstChild) return; sig = s; draw(); if (open) load();
  }
  const load = () => { const o = open; return get('?id=' + o.id).then(j => { if (open !== o) return; o.w = j && j.w || []; draw(); }); };
  const shut = () => { open = null; clearTimeout(openT); draw(); };

  el.addEventListener('click', e => {
    if (document.body.classList.contains('move-mode')) return; const m = e.target.closest('[data-m]'), r = e.target.closest('.uz-r[data-id]');
    if (m) { e.stopPropagation(); A().m = /^(2x2|3x2)$/.test(Z()) ? +m.dataset.m : 1 - A().m; try { save(); } catch (_) {} draw(); }   // the smaller tiles show only the button that is on
    else if (e.target.closest('.uz-back')) { e.stopPropagation(); shut(); }
    else if (r && r.dataset.id && r.dataset.id !== 'desk') { e.stopPropagation(); open = {id: r.dataset.id, w: null}; clearTimeout(openT); openT = setTimeout(shut, 60000); draw(); load(); }
  });
  /* a bar under the pointer: how long at that time and in what most of all */
  function hover(b) {
    const t = el.querySelector('.uz-t'); if (!t || !B || open) return; el.classList.toggle('uz-hv', !!b); el.querySelectorAll('.uz-bars>div').forEach((d, i) => d.classList.toggle('on', B.bins[i] === b));
    const top = b && B.list.filter(a => b.a[a.id]).sort((x, y) => b.a[y.id] - b.a[x.id])[0];
    t.firstChild.textContent = b ? b.s ? dur(b.s) : '–' : dur(B.tot); t.lastChild.textContent = b ? clock(b.t) + '–' + clock(b.e) + (top ? ' · ' + top.n : '') : since();
  }
  el.addEventListener('pointermove', e => { const box = e.target.closest('.uz-bars'); if (!box) { if (el.classList.contains('uz-hv')) hover(null); return; } const r = box.getBoundingClientRect(); hover(B && B.bins[Math.min(B.bins.length - 1, Math.max(0, Math.floor((e.clientX - r.left) / r.width * B.bins.length)))]); });
  el.addEventListener('pointerleave', () => { if (el.classList.contains('uz-hv')) { hover(null); paint(); } });

  /* ================= the card on the WIDGETS page ================= */
  function card(root) {
    const c = w2Card(L('Активність', 'Activity'), L('Скільки часу ти провів у кожній програмі: за добу або від останньої перерви. Рахується лише тоді, коли віджет увімкнено, і лишається на цьому комп’ютері.', 'How long you spent in every program: in 24 hours or since the last break. Counted only while the widget is on, and it stays on this computer.'));
    w2Inst(c, 'act'); const b = w2El('div', 'w2-box'); c.append(b);
    w2Sw(b, L('Вікна всередині програм', 'Windows inside the programs'), L('Клацни програму на віджеті. Назви не записуються на диск, приватні вікна пропускаються', 'Click a program on the widget. Titles are not written to the disk, private windows are skipped'), () => A().w, v => { A().w = v ? 1 : 0; draw(); });
    w2Sw(b, L('Рахувати робочий стіл', 'Count the desktop'), '', () => A().d, v => { A().d = v ? 1 : 0; draw(); });
    const box = w2El('div', 'uz-set'); b.append(box);
    W2S.push(fill = () => {   // the category of every program can be changed
      const l = B ? B.list.filter(a => a.id !== 'desk').slice(0, 12) : [], s = state.uiLang + l.map(a => a.id + a.k).join(); if (box._s === s || box.contains(document.activeElement)) return; box._s = s; box.textContent = '';
      l.forEach(a => {
        const r = w2El('div', 'wd-row', '<span>' + esc(a.n) + '</span>'), q = w2El('select', 'wd-sel'); CK.forEach(k => { const o = w2El('option', '', L(CAT[k][0], CAT[k][1])); o.value = k; q.append(o); }); q.value = a.k;
        q.onchange = () => { A().c[a.id] = q.value; draw(); w2Commit(); }; r.append(q); box.append(r);
      });
    });
    const d = w2El('button', 'wide-btn', L('Стерти історію', 'Clear the history')); d.type = 'button';
    d.onclick = () => { if (!d._y) { d._y = 1; d.textContent = L('Точно стерти?', 'Really clear?'); setTimeout(() => { d._y = 0; d.textContent = L('Стерти історію', 'Clear the history'); }, 4000); return; } post('clear=1').then(poll); };
    b.append(d); root.append(c);
  }
  window.ydAct = {draw, card};
  setInterval(() => { tell(); poll(); }, 15000);
  setTimeout(tell, 1500);
})();
