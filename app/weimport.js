/* ===========================================================================================================================================
   weimport.js - Release 1.4 part 5: WALLPAPER ENGINE wallpapers as the background (STYLE -> MY WALLPAPERS).

   What works:  VIDEO wallpapers (mp4 / webm / m4v / ogv / mov) and WEB wallpapers (an html page with its scripts, properties and the sound spectrum).
   What cannot: SCENE wallpapers (scene.pkg: Wallpaper Engine's own 3D / particle renderer) and APPLICATION wallpapers (exe). For a scene only its preview
                picture (preview.gif / jpg) can be shown, as a still / animated background. Videos with avi / wmv / mkv are not played by Edge: re-encode to mp4.
   Two ways in:  1) SCAN: the host looks into the Steam libraries (workshop\content\431960 + the Wallpaper Engine projects folder) and lists what it finds;
                 2) DROP: the person drops a wallpaper folder (the one with project.json) on the card, or picks it with the button; the files are uploaded one by one.
   Both COPY the wallpaper into %LOCALAPPDATA%\YamatoDesktop\we\w<12 hex>\ (video: the video; web: the whole folder; scene / app: project.json + preview).
   The chosen one is state.mybg = {on, w: id, wt: video | web | img, wf: file inside the folder, wp: property overrides}; mybg.js draws it (a web wallpaper in a
   sandboxed iframe), this file talks to the frame (properties, sound, pause) through postMessage, see weshim.js.
   Host calls: GET /__we/scan | list | job | thumb, POST /__we/import | up | del, GET /we/<id>/<file>. Needs the standalone host (HOST).
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof HOST === 'undefined') return;
  const L = (u, e) => state.uiLang === 'UA' ? u : e;
  const H = {'X-YD': '1'};
  const MAXF = 1.5 * 1024 * 1024 * 1024, MAXT = 3 * 1024 * 1024 * 1024, MAXN = 6000;
  const VEXT = /\.(mp4|m4v|webm|ogv|mov)$/i, IMG = /\.(gif|png|jpe?g|webp|bmp)$/i;
  const OKX = /\.(html?|m?js|css|json|txt|glsl|frag|vert|mtl|obj|xml|svg|png|jpe?g|gif|webp|bmp|ico|mp4|m4v|webm|ogv|mov|ogg|opus|mp3|wav|flac|m4a|aac|woff2?|ttf|otf|wasm|glb|gltf|bin|hdr|ktx2|dds|fbx)$/i;
  const M = () => state.mybg || (state.mybg = {on: 0, f: '', w: '', wt: '', wf: '', wp: {}, fit: 0, dim: 0, bl: 0});
  const el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  const norm = s => String(s || '').replace(/\\/g, '/').replace(/^(\.\/)+/, '').replace(/^\/+/, '');

  /* ---------- project.json -> what we need ---------- */
  function meta(txt) {
    let o; try { o = JSON.parse(txt); } catch (_) { return null; }
    if (!o || typeof o !== 'object' || Array.isArray(o)) return null;
    const t = String(o.type || '').toLowerCase(), g = (o.general && typeof o.general === 'object') ? o.general : {};
    return {title: String(o.title || '').slice(0, 90) || '—', type: ['video', 'web', 'scene', 'application'].includes(t) ? t : 'other', file: norm(o.file).slice(0, 200), preview: norm(o.preview).slice(0, 100),
      props: (g.properties && typeof g.properties === 'object') ? g.properties : {}, loc: (g.localization && typeof g.localization === 'object') ? g.localization : null, wid: String(o.workshopid || '')};
  }
  // ok = plays as it is, img = only the preview picture, fmt = a video format Edge does not play, no = cannot be shown
  function support(m) {
    if (m.type === 'video') return VEXT.test(m.file) ? 'ok' : 'fmt';
    if (m.type === 'web') return /\.html?$/i.test(m.file) && sanitizeWePath(m.file) ? 'ok' : 'no';
    if (m.type === 'scene') return (m.preview && IMG.test(m.preview) && sanitizeWePath(m.preview)) ? 'img' : 'no';
    return 'no';
  }
  const TAG = {video: 'VIDEO', web: 'WEB', scene: 'SCENE', application: 'APP', other: '?'};
  const SUPTXT = () => ({ok: L('Працює', 'Works'), img: L('Лише картинка-превʼю (сцена)', 'Preview picture only (scene)'), fmt: L('Формат відео не грає Edge: перекодуй у mp4', 'Edge cannot play this video format: re-encode to mp4'), no: L('Не підтримується', 'Not supported')});

  /* ---------- the library (imported wallpapers) ---------- */
  const lib = {items: [], loaded: false, p: null};
  function fetchList() {
    if (!HOST) return Promise.resolve();
    if (lib.p) return lib.p;
    lib.p = fetch('/__we/list', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
      const a = []; for (const x of (j && j.items) || []) { const m = meta(x.j); if (m && /^w[0-9a-f]{12}$/.test(x.id)) a.push({id: x.id, m}); }
      a.sort((p, q) => p.m.title.localeCompare(q.m.title)); lib.items = a; lib.loaded = true;
    }).catch(() => { lib.loaded = true; }).then(() => { lib.p = null; });
    return lib.p;
  }
  const byId = id => lib.items.find(x => x.id === id);
  const activeId = () => (M().on && M().w) ? M().w : '';

  /* ---------- the frame bridge (properties, sound, pause) ---------- */
  let cur = null;
  const post = o => { if (!cur || !cur.ifr.isConnected) return; try { cur.ifr.contentWindow.postMessage(o, '*'); } catch (_) {} };
  window.ydWeAttach = (ifr, id) => { cur = {ifr, id, au: false}; };
  window.ydWeDetach = () => { cur = null; };
  window.ydWeInfo = id => { const it = byId(id); return it ? {title: it.m.title, type: it.m.type, thumb: it.m.preview && sanitizeWePath(it.m.preview) ? '/__we/thumb?id=' + it.id + '&p=' + encodeURIComponent(it.m.preview) : ''} : null; };   // part 10: the "in use" block of the card in mybg.js
  window.ydWePause = v => post({yd: 'we-pause', v: !!v});
  window.ydWeVol = () => { const m = M(); post({yd: 'we-vol', m: !(window.ydSoundHere ? window.ydSoundHere() : m.snd), v: (m.vol == null ? 50 : m.vol) / 100}); };   // sound of a web wallpaper: off unless the SOUND switch is on
  function effective(it) {
    const out = {}, wp = M().wp || {};
    for (const k of Object.keys(it.m.props)) { const p = it.m.props[k]; if (!p || typeof p !== 'object' || p.type === 'text') continue; const v = (k in wp) ? wp[k] : p.value; if (v !== undefined) out[k] = {value: v}; }
    return out;
  }
  async function sendInit() {
    if (!cur) return; const id = cur.id; let it = byId(id); if (!it) { await fetchList(); it = byId(id); }
    if (cur && cur.id === id) { post({yd: 'we-init', props: it ? effective(it) : {}, fps: 30}); window.ydWeVol(); }
  }
  addEventListener('message', e => {
    const d = e.data; if (!cur || !cur.ifr.isConnected || e.source !== cur.ifr.contentWindow || !d || typeof d !== 'object') return;
    if (d.yd === 'we-hello') sendInit(); else if (d.yd === 'we-audio-on') cur.au = true;
  });
  function audio128() {   // the 16 bars of the music analysis -> 64 values, the same for left and right (Wallpaper Engine gives 64 + 64)
    const tb = (typeof MX !== 'undefined' && MX && MX.tb && MX.tb.length) ? MX.tb : null, n = tb ? tb.length : 0, a = new Array(128);
    for (let i = 0; i < 64; i++) { let v = 0; if (n) { const x = i * (n - 1) / 63, i0 = Math.floor(x), i1 = Math.min(n - 1, i0 + 1), f = x - i0; v = (tb[i0] || 0) * (1 - f) + (tb[i1] || 0) * f; } v = Math.round(v * 1000) / 1000; a[i] = v; a[64 + i] = v; }
    return a;
  }
  setInterval(() => { if (!cur || !cur.au || !cur.ifr.isConnected || document.hidden || document.documentElement.classList.contains('yd-paused')) return; post({yd: 'we-audio', a: audio128()}); }, 66);

  /* ---------- using / removing ---------- */
  const delBg = f => { try { fetch('/__bg/del?f=' + encodeURIComponent(f), {method: 'POST', headers: H}).catch(() => {}); } catch (_) {} };
  function useItem(it) {
    const m = it.m, sp = support(m); if (sp !== 'ok' && sp !== 'img') return false;
    const wt = m.type === 'video' ? 'video' : m.type === 'web' ? 'web' : 'img', wf = wt === 'img' ? m.preview : m.file;
    if (!sanitizeWePath(wf)) return false;
    const old = M().f; Object.assign(state.mybg, {on: 1, f: '', u: '', pl: 0, w: it.id, wt, wf, wp: {}, yt: '', fn: '', fit: wt === 'img' ? 1 : 0}); if (old) delBg(old);   // part 10: a leftover STRETCH made wallpapers crooked; a scene preview (small, often square) is shown WHOLE on a blurred copy, video / web FILL
    save(); if (window.ydMyBgApply) ydMyBgApply(); if (window.ydMyBgSync) ydMyBgSync(); sync(); return true;
  }
  function removeItem(it) {
    fetch('/__we/del?id=' + it.id, {method: 'POST', headers: H}).catch(() => {}).then(() => {
      if (M().w === it.id) { Object.assign(state.mybg, {on: 0, w: '', wt: '', wf: '', wp: {}}); save(); if (window.ydMyBgApply) ydMyBgApply(); if (window.ydMyBgSync) ydMyBgSync(); }
      lib.items = lib.items.filter(x => x.id !== it.id); sync();
    });
  }

  /* ---------- the card ---------- */
  let card = null, stEl = null, barEl = null, barI = null, libBox = null, foundBox = null, propBox = null, found = [], foundMore = 48, foundQ = '', scanInfo = '', busy = false;
  const syncs = []; function sync() { syncs.forEach(f => { try { f(); } catch (_) {} }); }
  function setSt(t, err) { if (!stEl) return; stEl.textContent = t || ''; stEl.classList.toggle('err', !!err); }
  function setBar(p) { if (!barEl) return; barEl.style.display = p < 0 ? 'none' : 'block'; if (p >= 0) barI.style.width = Math.min(100, Math.round(p)) + '%'; }

  const io = ('IntersectionObserver' in window) ? new IntersectionObserver(es => { es.forEach(x => { if (x.isIntersecting) { io.unobserve(x.target); const f = x.target._load; if (f) { x.target._load = null; f(); } } }); }, {rootMargin: '200px'}) : null;
  function thumb(img, url) {
    const go = () => fetch(url, {headers: H}).then(r => r.ok ? r.blob() : Promise.reject()).then(b => { const u = URL.createObjectURL(b); img.onload = () => URL.revokeObjectURL(u); img.src = u; }).catch(() => img.classList.add('none'));
    if (io) { img._load = go; io.observe(img); } else go();
  }
  function itemCard(m, thumbUrl, st, btns, active) {
    const d = el('div', 'we-item' + (active ? ' we-active' : '') + ((st === 'no' || st === 'fmt') ? ' we-dim' : ''));
    const th = el('div', 'we-th'), img = el('img'); img.alt = ''; img.draggable = false; th.append(img, el('span', 'we-tag we-t-' + m.type, TAG[m.type])); if (thumbUrl) thumb(img, thumbUrl); else img.classList.add('none');
    d.append(th, el('div', 'we-ti', esc(m.title)), el('div', 'we-sub ' + (st === 'ok' ? 'we-ok' : ''), esc(SUPTXT()[st])));
    const b = el('div', 'we-btns'); btns.forEach(x => b.append(x)); d.append(b); return d;
  }
  const btn = (txt, fn, cls) => { const b = el('button', 'mini-btn we-b' + (cls ? ' ' + cls : ''), esc(txt)); b.type = 'button'; b.onclick = e => { e.stopPropagation(); fn(b); }; return b; };

  function renderLib() {
    if (!libBox) return; libBox.innerHTML = '';
    if (!lib.items.length) { libBox.append(el('div', 'we-empty', L('Бібліотека порожня. Знайди свої шпалери або перетягни папку шпалер на картку вище.', 'The library is empty. Find your wallpapers or drop a wallpaper folder on the card above.'))); return; }
    const g = el('div', 'we-grid');
    for (const it of lib.items) {
      const sp = support(it.m), act = activeId() === it.id, bs = [];
      if (sp === 'ok' || sp === 'img') bs.push(btn(act ? L('ЗАСТОСОВАНО', 'IN USE') : L('ЗАСТОСУВАТИ', 'USE'), () => { if (!act) useItem(it); }, act ? 'active' : 'primary'));
      bs.push(btn(L('ВИДАЛИТИ', 'DELETE'), () => removeItem(it), 'we-del'));
      g.append(itemCard(it.m, it.m.preview && sanitizeWePath(it.m.preview) ? '/__we/thumb?id=' + it.id + '&p=' + encodeURIComponent(it.m.preview) : '', sp, bs, act));
    }
    libBox.append(g);
  }
  function renderFound() {
    if (!foundBox) return; foundBox.innerHTML = '';
    if (scanInfo) foundBox.append(el('div', 'we-empty', esc(scanInfo)));
    if (!found.length) return;
    foundBox.append(el('div', 'we-h2', L('ЗНАЙДЕНО В STEAM / WALLPAPER ENGINE', 'FOUND IN STEAM / WALLPAPER ENGINE')));
    const q = el('input', 'we-q'); q.type = 'search'; q.placeholder = L('Пошук за назвою…', 'Search by title…'); q.value = foundQ;
    q.oninput = () => { foundQ = q.value.trim().toLowerCase(); foundMore = 48; const pos = q.selectionStart; renderFound(); const n = foundBox.querySelector('.we-q'); if (n) { n.focus(); try { n.setSelectionRange(pos, pos); } catch (_) {} } };
    foundBox.append(q);
    const rank = {ok: 0, img: 1, fmt: 2, no: 3}, have = new Set(lib.items.map(x => x.id));
    const list = found.filter(f => !foundQ || f.m.title.toLowerCase().includes(foundQ)).sort((a, b) => rank[support(a.m)] - rank[support(b.m)] || a.m.title.localeCompare(b.m.title));
    const g = el('div', 'we-grid');
    for (const f of list.slice(0, foundMore)) {
      const sp = support(f.m), bs = [], has = have.has(f.k);
      if (sp === 'ok' || sp === 'img') bs.push(btn(has ? L('ЗАСТОСУВАТИ', 'USE') : L('ДОДАТИ Й ЗАСТОСУВАТИ', 'ADD AND USE'), b => has ? useItem(byId(f.k)) : importFound(f, b), 'primary'));
      g.append(itemCard(f.m, f.m.preview && sanitizeWePath(f.m.preview) ? '/__we/thumb?k=' + f.k + '&p=' + encodeURIComponent(f.m.preview) : '', sp, bs, activeId() === f.k));
    }
    foundBox.append(g);
    if (list.length > foundMore) { const more = el('button', 'wide-btn', L('ПОКАЗАТИ ЩЕ', 'SHOW MORE') + ' (' + (list.length - foundMore) + ')'); more.type = 'button'; more.onclick = () => { foundMore += 48; renderFound(); }; foundBox.append(more); }
  }

  /* ---------- 1) scan ---------- */
  function scan(b) {
    if (busy) return; busy = true; b.disabled = true; setSt(L('Шукаю шпалери Wallpaper Engine у бібліотеках Steam…', 'Looking for Wallpaper Engine wallpapers in the Steam libraries…')); scanInfo = '';
    fetch('/__we/scan', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject(new Error(String(r.status)))).then(j => {
      found = []; for (const x of j.items || []) { const m = meta(x.j); if (m && /^w[0-9a-f]{12}$/.test(x.k)) found.push({k: x.k, m}); }
      scanInfo = found.length ? '' : (j.libs ? L('Папок Steam знайдено: ', 'Steam folders found: ') + j.libs + L('. Шпалер Wallpaper Engine в них немає (Workshop або projects). Додай папку вручну.', '. No Wallpaper Engine wallpapers in them (Workshop or projects). Add a folder by hand.') : L('Steam не знайдено. Перетягни папку шпалер на картку або обери її кнопкою.', 'Steam was not found. Drop a wallpaper folder on the card or pick it with the button.'));
      setSt(found.length ? L('Знайдено шпалер: ', 'Wallpapers found: ') + found.length : ''); foundMore = 48; renderFound();
    }).catch(e => { setSt(String(e && e.message) === '404' ? L('Потрібен оновлений YamatoDesktop.exe (запусти Build.bat).', 'Needs the rebuilt YamatoDesktop.exe (run Build.bat).') : L('Не вдалося переглянути бібліотеки.', 'Could not look into the libraries.'), true); })
      .then(() => { busy = false; b.disabled = false; });
  }
  function importFound(f, b) {
    if (busy) return; busy = true; if (b) b.disabled = true; setSt(L('Копіюю «', 'Copying "') + f.m.title + L('»…', '"…')); setBar(0);
    const q = '/__we/import?k=' + f.k + '&t=' + f.m.type + '&f=' + encodeURIComponent(f.m.file || '') + '&p=' + encodeURIComponent(f.m.preview || '');
    const fail = msg => { busy = false; if (b) b.disabled = false; setBar(-1); setSt(msg, true); };
    fetch(q, {method: 'POST', headers: H}).then(r => r.ok ? r.json() : Promise.reject(new Error(String(r.status)))).then(j => {
      if (!j || !j.ok) { fail(j && j.err === 'busy' ? L('Копіювання вже йде.', 'A copy is already running.') : L('Хост відхилив шпалеру (', 'The host refused the wallpaper (') + ((j && j.err) || '?') + ').'); return; }
      const tick = () => fetch('/__we/job', {headers: H, cache: 'no-store'}).then(r => r.json()).then(s => {
        if (s.st === 'run') { setBar(s.of ? s.n * 100 / s.of : 5); setTimeout(tick, 350); return; }
        if (s.st === 'done') { busy = false; if (b) b.disabled = false; setBar(-1); fetchList().then(() => { const it = byId(f.k); if (it && useItem(it)) setSt(f.m.title); else setSt(L('Додано, але ця шпалера не показується.', 'Added, but this wallpaper cannot be shown.'), true); renderLib(); renderFound(); }); return; }
        fail(L('Не вдалося скопіювати: ', 'Could not copy: ') + (s.msg || s.st));
      }).catch(() => fail(L('Хост не відповів.', 'The host did not answer.')));
      tick();
    }).catch(e => fail(String(e && e.message) === '404' ? L('Потрібен оновлений YamatoDesktop.exe (запусти Build.bat).', 'Needs the rebuilt YamatoDesktop.exe (run Build.bat).') : L('Хост не відповів.', 'The host did not answer.')));
  }

  /* ---------- 2) a folder dropped / picked ---------- */
  const readAll = r => new Promise((res, rej) => { const all = []; (function next() { r.readEntries(es => { if (!es.length) res(all); else { all.push.apply(all, es); next(); } }, rej); })(); });
  async function walk(entry, base, out, depth) {
    if (out.length > 9000 || depth > 10) return;
    if (entry.isFile) await new Promise(res => entry.file(f => { out.push({f, p: base + entry.name}); res(); }, () => res()));
    else if (entry.isDirectory) { const es = await readAll(entry.createReader()).catch(() => []); for (const e of es) await walk(e, base + entry.name + '/', out, depth + 1); }
  }
  async function fromDrop(dt) {
    const ents = [...(dt.items || [])].map(i => (i.webkitGetAsEntry ? i.webkitGetAsEntry() : null)).filter(Boolean), out = [];   // read BEFORE any await: the items are gone afterwards
    for (const e of ents) await walk(e, '', out, 0);
    return out;
  }
  const rid = () => { const a = new Uint8Array(6); crypto.getRandomValues(a); return 'w' + [...a].map(x => x.toString(16).padStart(2, '0')).join(''); };
  function plan(m, ents) {   // ents: [{f, rel}] of ONE wallpaper folder -> files to upload (project.json first)
    const low = new Map(ents.map(e => [e.rel.toLowerCase(), e])), out = [], seen = new Set();
    const add = rel => { const e = low.get(norm(rel).toLowerCase()); if (!e || seen.has(e.rel) || !sanitizeWePath(e.rel) || !OKX.test(e.rel) || e.f.size > MAXF) return false; seen.add(e.rel); out.push(e); return true; };
    add('project.json'); if (m.preview) add(m.preview);
    if (m.type === 'web') ents.forEach(e => add(e.rel)); else if (m.type === 'video' && m.file) { if (!add(m.file)) return {err: L('У папці немає відеофайлу «', 'The video file is missing: "') + m.file + L('».', '".')}; }
    if (m.type === 'web' && !low.has(norm(m.file).toLowerCase())) return {err: L('У папці немає сторінки «', 'The page is missing: "') + m.file + L('».', '".')};
    const tot = out.reduce((s, e) => s + e.f.size, 0); if (tot > MAXT || out.length > MAXN) return {err: L('Шпалери завеликі (понад 3 ГБ або 6000 файлів).', 'The wallpaper is too big (over 3 GB or 6000 files).')};
    return {files: out, total: tot};
  }
  function upOne(id, e, onBytes) {
    return new Promise((res, rej) => {
      const x = new XMLHttpRequest(); x.open('POST', '/__we/up?id=' + id + '&p=' + encodeURIComponent(e.rel)); x.setRequestHeader('X-YD', '1'); let last = 0;
      x.upload.onprogress = ev => { if (ev.lengthComputable) { onBytes(ev.loaded - last); last = ev.loaded; } };
      x.onload = () => { onBytes(e.f.size - last); if (x.status === 200) res(); else rej(new Error(String(x.status))); }; x.onerror = () => rej(new Error('net'));
      x.send(e.f);
    });
  }
  async function importFiles(list) {   // list: [{f: File, p: 'Folder/sub/file'}]
    if (busy) return; busy = true;
    try {
      const dirs = []; for (const e of list) { const mm = /^(.*\/)?project\.json$/i.exec(e.p); if (mm) dirs.push(mm[1] || ''); }
      dirs.sort((a, b) => a.length - b.length); const roots = []; for (const d of dirs) if (!roots.some(r => d.startsWith(r))) roots.push(d);
      if (!roots.length) { setSt(L('Тут немає project.json. Потрібна папка шпалер Wallpaper Engine (з файлом project.json). Звичайне фото чи відео додай карткою вище.', 'No project.json here. Pick a Wallpaper Engine wallpaper folder (with a project.json). A plain photo or video goes into the card above.'), true); return; }
      let lastId = '', okN = 0, bad = '';
      for (const root of roots.slice(0, 40)) {
        const ents = list.filter(e => e.p.startsWith(root)).map(e => ({f: e.f, rel: e.p.slice(root.length)})), pj = ents.find(e => e.rel.toLowerCase() === 'project.json');
        if (!pj || pj.f.size > 262144) continue; let m = null; try { m = meta(await pj.f.text()); } catch (_) {}
        if (!m) { bad = L('project.json не читається.', 'project.json cannot be read.'); continue; }
        const pl = plan(m, ents); if (pl.err) { bad = m.title + ': ' + pl.err; continue; }
        const id = rid(); let done = 0; setSt(L('Завантажую «', 'Uploading "') + m.title + L('»…', '"…')); setBar(0);
        const q = pl.files.slice(); let failed = null;
        const worker = async () => { while (q.length && !failed) { const e = q.shift(); try { await upOne(id, e, d => { done += d; setBar(pl.total ? done * 100 / pl.total : 50); }); } catch (er) { failed = er; } } };
        await Promise.all([worker(), worker(), worker(), worker()]);
        if (failed) { fetch('/__we/del?id=' + id, {method: 'POST', headers: H}).catch(() => {}); bad = m.title + ': ' + (String(failed.message) === '404' ? L('потрібен оновлений YamatoDesktop.exe (Build.bat)', 'needs the rebuilt YamatoDesktop.exe (Build.bat)') : String(failed.message) === '413' ? L('завелике', 'too big') : L('не вдалося завантажити', 'upload failed')); continue; }
        lastId = id; okN++;
      }
      setBar(-1); await fetchList(); const it = lastId && byId(lastId);
      if (it && useItem(it)) setSt((okN > 1 ? L('Додано шпалер: ', 'Wallpapers added: ') + okN + ' · ' : '') + it.m.title + (bad ? ' · ' + bad : ''), !!bad && okN === 0);
      else if (it) setSt(L('Додано в бібліотеку: ', 'Added to the library: ') + it.m.title + ' · ' + SUPTXT()[support(it.m)], true);
      else setSt(bad || L('Нічого не додано.', 'Nothing was added.'), true);
      renderLib(); renderFound();
    } finally { busy = false; setBar(-1); }
  }

  /* ---------- properties of the wallpaper in use (web only) ---------- */
  const hex2 = v => { const p = String(v).trim().split(/\s+/).map(Number); if (p.length < 3 || p.some(x => !Number.isFinite(x))) return '#ffffff'; return '#' + p.slice(0, 3).map(x => Math.round(Math.max(0, Math.min(1, x)) * 255).toString(16).padStart(2, '0')).join(''); };
  const hex2we = h => { const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(h); return m ? [1, 2, 3].map(i => (parseInt(m[i], 16) / 255).toFixed(4).replace(/0+$/, '').replace(/\.$/, '')).join(' ') : '1 1 1'; };
  function label(it, key, p) {
    let t = String(p.text || key); const loc = it.m.loc; if (loc) { const t1 = loc['en-us'] || loc[Object.keys(loc)[0]]; if (t1 && typeof t1 === 'object' && typeof t1[t] === 'string') t = t1[t]; }
    t = t.replace(/<[^>]*>/g, '').trim(); return (t.startsWith('ui_') ? key : t).slice(0, 70) || key;
  }
  let saveT = 0;
  function setProp(key, v) { if (!state.mybg.wp) state.mybg.wp = {}; state.mybg.wp[key] = v; clearTimeout(saveT); saveT = setTimeout(save, 300); post({yd: 'we-props', props: {[key]: {value: v}}}); }
  function renderProps() {
    if (!propBox) return; propBox.innerHTML = ''; const it = byId(activeId());
    if (!it || it.m.type !== 'web') return;
    const keys = Object.keys(it.m.props).filter(k => /^[A-Za-z0-9_]{1,40}$/.test(k) && it.m.props[k] && ['slider', 'bool', 'color', 'combo', 'textinput'].includes(it.m.props[k].type)).sort((a, b) => (it.m.props[a].order || 0) - (it.m.props[b].order || 0)).slice(0, 40);
    if (!keys.length) return;
    propBox.append(el('div', 'we-ph', L('НАЛАШТУВАННЯ ШПАЛЕР', 'WALLPAPER SETTINGS')));
    const wp = () => M().wp || {};
    for (const k of keys) {
      const p = it.m.props[k], v0 = (k in wp()) ? wp()[k] : p.value, row = el('label', 'ex-field we-prop'), tx = el('span', '', esc(label(it, k, p)));
      row.append(tx);
      if (p.type === 'slider') {
        const lo = Number.isFinite(+p.min) ? +p.min : 0, hi = Number.isFinite(+p.max) ? +p.max : 100, r = el('input', 'tw-range'); r.type = 'range'; r.min = lo; r.max = hi; r.step = Number.isFinite(+p.step) && +p.step > 0 ? +p.step : (hi - lo > 20 ? 1 : 0.01); r.value = Number.isFinite(+v0) ? +v0 : lo;
        const val = el('span', 'we-pv', String(Math.round(+r.value * 100) / 100)); tx.append(' · ', val); r.oninput = () => { val.textContent = String(Math.round(+r.value * 100) / 100); setProp(k, +r.value); }; row.append(r);
      } else if (p.type === 'bool') {
        const b = el('button', 'switch' + (v0 ? ' on' : ''), '<i></i>'); b.type = 'button'; b.setAttribute('role', 'switch'); b.setAttribute('aria-checked', String(!!v0)); b.onclick = e => { e.preventDefault(); const n = !b.classList.contains('on'); b.classList.toggle('on', n); b.setAttribute('aria-checked', String(n)); setProp(k, n); }; row.append(b);
      } else if (p.type === 'color') {
        const c = el('input'); c.type = 'color'; c.value = hex2(v0); c.oninput = () => setProp(k, hex2we(c.value)); row.append(c);
      } else if (p.type === 'combo' && Array.isArray(p.options)) {
        const s = el('select', 'wd-sel'); p.options.slice(0, 60).forEach((o, i) => { if (!o || typeof o !== 'object') return; const op = el('option', '', esc(String(o.label || o.value).replace(/<[^>]*>/g, '').slice(0, 60))); op.value = String(i); s.append(op); if (String(o.value) === String(v0)) s.value = String(i); });
        s.onchange = () => { const o = p.options[+s.value]; if (o) setProp(k, (typeof o.value === 'number' || typeof o.value === 'string') ? o.value : String(o.value)); }; row.append(s);
      } else { const t = el('input'); t.type = 'text'; t.maxLength = 200; t.value = String(v0 == null ? '' : v0); t.oninput = () => setProp(k, t.value); row.append(t); }
      propBox.append(row);
    }
    const rs = el('button', 'wide-btn', L('СКИНУТИ НАЛАШТУВАННЯ ШПАЛЕР', 'RESET WALLPAPER SETTINGS')); rs.type = 'button'; rs.onclick = () => { state.mybg.wp = {}; save(); post({yd: 'we-init', props: effective(it), fps: 30}); renderProps(); }; propBox.append(rs);
  }

  /* ---------- build ---------- */
  function build() {
    const sp = document.querySelector('[data-subpage="mybg"]'); if (!sp || sp.querySelector('.we-card')) return;
    card = el('div', 'layout-card we-card');
    card.append(el('div', 'card-title', L('ШПАЛЕРИ З WALLPAPER ENGINE', 'WALLPAPERS FROM WALLPAPER ENGINE')));
    card.append(el('p', '', L('Тицьни сюди свої улюблені шпалери: програма сама знайде їх у Steam або перетягни папку шпалер на цю картку. Шпалера копіюється в теку програми (з Wallpaper Engine нічого не видаляється).', 'Put your favourite wallpapers here: the program finds them in Steam by itself, or drop a wallpaper folder on this card. The wallpaper is copied into the program folder (nothing is removed from Wallpaper Engine).')));
    card.append(el('p', 'we-note', L('<b>Працюють:</b> відео-шпалери (mp4, webm) і веб-шпалери (зі звуком і налаштуваннями). <b>Сцени</b> (scene.pkg) — власний рушій Wallpaper Engine, тут можлива лише картинка-превʼю. Програми (exe) не підтримуються.', '<b>Work:</b> video wallpapers (mp4, webm) and web wallpapers (with sound and settings). <b>Scenes</b> (scene.pkg) use the own engine of Wallpaper Engine: only the preview picture is possible here. Applications (exe) are not supported.')));
    if (!HOST) { card.append(el('p', 'we-st err', L('Потрібна окрема програма (хост): у Lively / Wallpaper Engine ця картка не працює.', 'Needs the standalone program (host): this card does not work in Lively / Wallpaper Engine.'))); sp.append(card); return; }
    const row = el('div', 'we-row'), b1 = el('button', 'wide-btn primary', L('ЗНАЙТИ МОЇ ШПАЛЕРИ WALLPAPER ENGINE', 'FIND MY WALLPAPER ENGINE WALLPAPERS')); b1.type = 'button'; b1.onclick = () => scan(b1);
    const inp = el('input'); inp.type = 'file'; inp.multiple = true; inp.setAttribute('webkitdirectory', ''); inp.style.display = 'none';
    inp.onchange = () => { const fs = [...(inp.files || [])]; inp.value = ''; if (fs.length) importFiles(fs.map(f => ({f, p: f.webkitRelativePath || f.name}))); };
    const b2 = el('button', 'wide-btn', L('ДОДАТИ ПАПКУ…', 'ADD A FOLDER…')); b2.type = 'button'; b2.onclick = () => inp.click();
    row.append(b1, b2); card.append(row, inp);
    const drop = el('div', 'we-drop', L('Перетягни сюди папку шпалер (де лежить project.json)', 'Drop a wallpaper folder here (the one with project.json)')); drop.tabIndex = 0;
    drop.onclick = () => inp.click(); drop.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); inp.click(); } };
    let dd = 0; const over = on => drop.classList.toggle('over', on);
    card.addEventListener('dragenter', e => { e.preventDefault(); dd++; over(true); }); card.addEventListener('dragover', e => { e.preventDefault(); });
    card.addEventListener('dragleave', () => { dd = Math.max(0, dd - 1); if (!dd) over(false); });
    card.addEventListener('drop', async e => { e.preventDefault(); dd = 0; over(false); if (busy) return; const dt = e.dataTransfer; if (!dt) return; setSt(L('Читаю папку…', 'Reading the folder…')); let list = []; try { list = await fromDrop(dt); } catch (_) {} if (!list.length) { setSt(L('Перетягни саме ПАПКУ шпалер (не окремий файл).', 'Drop the wallpaper FOLDER (not a single file).'), true); return; } importFiles(list); });
    card.append(drop);
    barEl = el('div', 'mb-bar'); barI = el('i'); barEl.append(barI); stEl = el('div', 'mb-st we-stl'); card.append(barEl, stEl);
    card.append(el('div', 'we-h2', L('МОЯ БІБЛІОТЕКА', 'MY LIBRARY'))); libBox = el('div', 'we-lib'); card.append(libBox);
    propBox = el('div', 'we-props'); card.append(propBox);
    foundBox = el('div', 'we-found'); card.append(foundBox);
    sp.append(card);
    syncs.push(() => { renderLib(); renderProps(); if (found.length) renderFound(); });
    fetchList().then(() => { sync(); if (window.ydMyBgSync) window.ydMyBgSync(); });
  }
  build();
  document.addEventListener('yd-state', () => { if (card) sync(); });
  window.ydWeSync = () => { if (card) sync(); };
  window.ydWeImport = importFiles;   // also the entry for tests: [{f: File, p: 'Folder/file'}]
})();
