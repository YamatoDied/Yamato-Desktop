/* mb2.js - 2.0 stage 3: OWN PICTURE / VIDEO WALLPAPERS, simple and clear (the user: "redo how they are set").
   One card at the top of STYLE -> MY WALLPAPERS:
   1. a big drop zone (or "Choose a file")   2. the own LIBRARY: every file you ever added stays (host GET /__bg/list), a click puts it on,
   3. the look: fill / whole / stretch, zoom, the focus point, darkening, blur   4. for a video: sound + volume, speed, loop or play once.
   The engine is still mybg.js (ydMyBgApply): this card only changes state.mybg {f, on, fit, z, pos, dim, bl, snd, vol, rate, once, lib}.
   YouTube, the video playlist and Wallpaper Engine stay in the cards under this one. */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof HOST === 'undefined') return;
  const UA = () => state.uiLang === 'UA', L = (u, e) => UA() ? u : e;
  const VID = /\.(mp4|m4v|webm|ogv)$/i, OKX = /^(jpe?g|png|webp|gif|bmp|mp4|m4v|webm|ogv)$/i, MAX = 1.5 * 1024 * 1024 * 1024, H = {'X-YD': '1'};
  const M = () => state.mybg || (state.mybg = {on: 0, f: '', fit: 0, dim: 0, bl: 0, lib: {}});
  const mk = (t, c, x) => { const e = document.createElement(t); if (c) e.className = c; if (x != null) e.textContent = x; return e; };
  const commit = () => { try { save(); } catch (_) {} try { ydMyBgApply(); } catch (_) {} try { if (window.ydMyBgSync) ydMyBgSync(); } catch (_) {} if (typeof ydScSync === 'function') try { ydScSync(); } catch (_) {} paint(); kick(); };
  let lib = [], card = null, ui = {};

  function list() {
    if (!HOST) return Promise.resolve();
    return fetch('/__bg/list', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : null).then(j => {
      if (j && Array.isArray(j.items)) lib = j.items.filter(x => x && /^bg_\d+\.[a-z0-9]{2,5}$/.test(x.f));
      else { const f = M().f; lib = f ? [{f, size: 0, t: 0}] : []; }   // an older host without the list: only the file in use
      paintLib(); kick();
    }).catch(() => {});
  }
  function use(f) {
    Object.assign(M(), {f, on: 1, u: '', pl: 0, w: '', wt: '', wf: '', wp: {}, yt: '', fn: (M().lib || {})[f] || ''});
    commit();
  }
  function del(f) {
    fetch('/__bg/del?f=' + encodeURIComponent(f), {method: 'POST', headers: H}).catch(() => {}).then(() => {
      if (M().lib) delete M().lib[f];
      if (M().f === f) Object.assign(M(), {f: '', on: 0, fn: ''});
      commit(); list();
    });
  }
  function upload(file) {
    const ext = (file.name.split('.').pop() || '').toLowerCase();
    if (!OKX.test(ext)) return status(L('Цей файл не підходить. Бери jpg, png, webp, gif, bmp, mp4 або webm.', 'This file does not fit. Use jpg, png, webp, gif, bmp, mp4 or webm.'), 1);
    if (file.size > MAX) return status(L('Файл більший за 1,5 ГБ.', 'The file is bigger than 1.5 GB.'), 1);
    const same = file.size > 50000 && lib.find(x => x.size === file.size && x.f.endsWith('.' + ext));   // the same file again: take the copy that is already here
    if (same) { use(same.f); return status(L('Цей файл уже є в бібліотеці: ', 'This file is already in your library: ') + file.name); }
    const x = new XMLHttpRequest(); x.open('POST', '/__bg/up?ext=' + encodeURIComponent(ext)); x.setRequestHeader('X-YD', '1');
    busyUi(1); bar(0); status(L('Додаю ', 'Adding ') + file.name + '…');
    x.upload.onprogress = e => { if (e.lengthComputable) bar(Math.round(e.loaded * 100 / e.total)); };
    x.onerror = () => { busyUi(0); status(L('Програма не відповіла.', 'The program did not answer.'), 1); };
    x.onload = () => {
      busyUi(0);
      let j = null; try { j = JSON.parse(x.responseText); } catch (_) {}
      if (x.status !== 200 || !j || !j.f) return status(L('Не вдалося зберегти файл (', 'Could not store the file (') + x.status + ').', 1);
      const m = M(); m.lib = m.lib || {}; m.lib[j.f] = file.name.replace(/[\u0000-\u001f<>]/g, '').slice(0, 90);
      use(j.f); list(); status(L('Готово: ', 'Done: ') + file.name);
    };
    x.send(file);
  }
  /* progress and messages show in both cards (HOME and Own wallpapers): you see them where you dropped the file */
  const all = (q, f) => document.querySelectorAll(q).forEach(f);
  const busyUi = on => all('.mb2-zone,.mb2-home', e => e.classList.toggle('busy', !!on));
  const bar = p => all('.mb2-zbar i', e => { e.style.width = p + '%'; });
  function status(t, err) { all('.mb2-st', e => { e.textContent = t || ''; e.classList.toggle('err', !!err); }); }

  /* ---------- the card ---------- */
  function seg(label, opts, get, set) {
    const r = mk('div', 'mb2-row'), s = mk('div', 'mb2-seg'); r.append(mk('span', 'mb2-l', label), s);
    const bs = opts.map(([v, n]) => { const b = mk('button', '', n); b.type = 'button'; b.onclick = () => { set(v); commit(); }; s.append(b); return [b, v]; });
    r._p = () => bs.forEach(([b, v]) => b.classList.toggle('on', get() === v));
    return r;
  }
  function range(label, min, max, unit, get, set) {
    const r = mk('div', 'mb2-row'), i = mk('input'), v = mk('span', 'mb2-v'); i.type = 'range'; i.min = min; i.max = max; i.step = 1;
    i.oninput = () => { set(+i.value); v.textContent = i.value + unit; i.style.setProperty('--pn', String((i.value - min) / (max - min))); try { save(); } catch (_) {} try { ydMyBgApply(); } catch (_) {} };
    r.append(mk('span', 'mb2-l', label), i, v);
    r._p = () => { if (document.activeElement !== i) i.value = get(); const tx = get() + unit; if (v.textContent !== tx) v.textContent = tx; i.style.setProperty('--pn', String((get() - min) / (max - min))); };
    return r;
  }
  function build() {
    const sp = document.querySelector('[data-subpage="mybg"]'); if (!sp || sp.querySelector('.mb2-card')) return;
    const c = card = mk('div', 'layout-card mb2-card'); c._lang = state.uiLang;
    const head = mk('div', 'mb2-head'), ht = mk('div'); ht.append(mk('div', 'card-title', L('Свої шпалери', 'Your own wallpapers')), mk('p', 'mb2-sub', L('Фото, GIF або відео — перетягни сюди. Усе, що додаси, лишається в бібліотеці.', 'A photo, GIF or video: drop it here. Everything you add stays in your library.')));
    const off = mk('button', 'mb2-off', L('Вимкнути', 'Switch off')); off.type = 'button'; off.onclick = () => { M().on = 0; commit(); };
    ui.off = off; ui.del = delBtn(); const bt = mk('div', 'mb2-btns'); bt.append(off, ui.del);
    head.append(ht, bt); c.append(head);
    if (!HOST) { c.append(mk('p', 'mb2-sub err', L('Потрібна програма Yamato Desktop (у Lively / Wallpaper Engine ця картка не працює).', 'Needs the Yamato Desktop program (this card does not work in Lively / Wallpaper Engine).'))); sp.prepend(c); return; }
    // drop zone
    const inp = mk('input'); inp.type = 'file'; inp.accept = 'image/*,video/mp4,video/webm,.gif,.mp4,.m4v,.webm,.ogv'; inp.hidden = true;
    inp.onchange = () => { const f = inp.files && inp.files[0]; inp.value = ''; if (f) upload(f); };
    const zone = ui.zone = mk('div', 'mb2-zone'); zone.tabIndex = 0; zone.setAttribute('role', 'button');
    const zi = mk('div', 'mb2-zi'); zi.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><path d="M12 16V4M7 9l5-5 5 5"/><path d="M4 16v3a1 1 0 0 0 1 1h14a1 1 0 0 0 1-1v-3"/></svg>';
    const zt = mk('div', 'mb2-zt'); zt.append(mk('b', '', L('Перетягни фото або відео сюди', 'Drop a photo or a video here')), mk('small', '', L('або натисни, щоб обрати · jpg, png, webp, gif, mp4, webm · до 1,5 ГБ', 'or click to choose · jpg, png, webp, gif, mp4, webm · up to 1.5 GB')));
    const zb = mk('div', 'mb2-zbar'); zb.append(mk('i'));
    zone.append(zi, zt, zb, inp);
    zone.onclick = () => inp.click(); zone.onkeydown = e => { e.stopPropagation(); if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); inp.click(); } };
    let dd = 0; const has = e => e.dataTransfer && [...(e.dataTransfer.types || [])].includes('Files');
    c.addEventListener('dragenter', e => { if (!has(e)) return; e.preventDefault(); e.stopPropagation(); dd++; zone.classList.add('over'); }, true);
    c.addEventListener('dragover', e => { if (has(e)) { e.preventDefault(); e.stopPropagation(); } }, true);
    c.addEventListener('dragleave', e => { e.stopPropagation(); dd = Math.max(0, dd - 1); if (!dd) zone.classList.remove('over'); }, true);
    c.addEventListener('drop', e => { if (!has(e)) return; e.preventDefault(); e.stopPropagation(); dd = 0; zone.classList.remove('over'); const f = e.dataTransfer.files && e.dataTransfer.files[0]; if (f) upload(f); }, true);
    c.append(zone, mk('div', 'mb2-st'));
    // library
    const lh = mk('div', 'mb2-lh'); lh.append(mk('span', '', L('Бібліотека', 'Library')), ui.cnt = mk('small'));
    ui.lib = mk('div', 'mb2-lib');
    c.append(lh, ui.lib);
    // look
    const look = ui.look = mk('div', 'mb2-look');
    ui.rows = [
      seg(L('Вписати', 'Fit'), [[0, L('Заповнити', 'Fill')], [1, L('Цілком', 'Whole')], [2, L('Розтягнути', 'Stretch')]], () => M().fit | 0, v => { M().fit = v; }),
      range(L('Масштаб', 'Zoom'), 100, 200, '%', () => M().z || 100, v => { M().z = v; }),
      range(L('Затемнення', 'Darken'), 0, 90, '%', () => M().dim | 0, v => { M().dim = v; }),
      range(L('Розмиття', 'Blur'), 0, 30, ' px', () => M().bl | 0, v => { M().bl = v; })
    ];
    // the focus point: 3 x 3 dots
    const fr = mk('div', 'mb2-row'), fg = mk('div', 'mb2-focus');
    const POS = ['left top', 'top', 'right top', 'left', '', 'right', 'left bottom', 'bottom', 'right bottom'];
    POS.forEach(p => { const b = mk('button'); b.type = 'button'; b.title = p || L('центр', 'centre'); b.onclick = () => { M().pos = p; commit(); }; b.dataset.p = p; fg.append(b); });
    fr.append(mk('span', 'mb2-l', L('Фокус', 'Focus')), fg, mk('small', 'mb2-hint', L('яка частина лишається видно, коли картинка обрізається', 'which part stays in view when the picture is cropped')));
    fr._p = () => fg.querySelectorAll('button').forEach(b => b.classList.toggle('on', (M().pos || '') === b.dataset.p));
    ui.rows.splice(2, 0, fr);
    // video
    const vh = ui.vh = mk('div', 'mb2-vh', L('Відео', 'Video'));
    const vrows = [
      seg(L('Звук', 'Sound'), [[0, L('Без звуку', 'Muted')], [1, L('Зі звуком', 'With sound')]], () => M().snd ? 1 : 0, v => { M().snd = v; }),
      range(L('Гучність', 'Volume'), 0, 100, '%', () => M().vol == null ? 50 : M().vol, v => { M().vol = v; }),
      seg(L('Швидкість', 'Speed'), [[.5, '0.5×'], [.75, '0.75×'], [1, '1×'], [1.25, '1.25×'], [1.5, '1.5×'], [2, '2×']], () => M().rate || 1, v => { M().rate = v; }),
      seg(L('Повтор', 'Repeat'), [[0, L('По колу', 'Loop')], [1, L('Один раз', 'Once')]], () => M().once ? 1 : 0, v => { M().once = v; })
    ];
    ui.vrows = vrows;
    look.append(...ui.rows, vh, ...vrows);
    c.append(look);
    const more = mk('p', 'mb2-more', L('YouTube, список відео й Wallpaper Engine — у картках нижче.', 'YouTube, the video list and Wallpaper Engine are in the cards below.'));
    c.append(more);
    sp.prepend(c);
    list(); paint();
  }
  /* one library tile (big card and HOME strip): picture / video frame, name, and a small ✕ that needs two clicks (no system dialog over the wallpaper) */
  function tile(it, named) {
    const m = M(), names = m.lib || {};
    const t = mk('div', 'mb2-tile' + (m.on && m.f === it.f ? ' on' : '')); t.tabIndex = 0; t.title = names[it.f] || it.f; t.dataset.f = it.f;
    const vid = VID.test(it.f), th = vid ? mk('video') : mk('img');
    if (vid) { th.muted = true; th.preload = 'metadata'; th.playsInline = true; th.src = '/media/' + it.f + '#t=0.5'; } else { th.loading = 'lazy'; th.alt = ''; th.src = '/media/' + it.f; }
    th.draggable = false; t.append(th);
    if (vid) t.append(mk('em', 'mb2-badge', '▶'));
    if (named) t.append(mk('span', 'mb2-n', names[it.f] || (vid ? L('Відео', 'Video') : L('Фото', 'Photo')) + (it.size ? ' · ' + (it.size / 1048576).toFixed(1) + ' MB' : '')));
    const x = mk('button', 'mb2-x', '✕'); x.type = 'button'; x.title = L('Видалити файл', 'Delete the file');
    armDelete(x, '✕', () => del(it.f));
    t.append(x);
    t.onclick = () => use(it.f); t.onkeydown = e => { if (e.key === 'Enter') use(it.f); };
    return t;
  }
  /* two-click delete: the first click asks "Delete?" for 3 s, the second does it */
  function armDelete(b, idle, run) {
    let tm = 0;
    b.addEventListener('click', e => {
      e.stopPropagation();
      if (!b.classList.contains('sure')) { b.classList.add('sure'); b.textContent = L('Видалити?', 'Delete?'); tm = setTimeout(() => { b.classList.remove('sure'); b.textContent = idle; }, 3000); return; }
      clearTimeout(tm); b.classList.remove('sure'); b.textContent = idle; run();
    });
  }
  function delBtn() {   // the clear "Delete" button of the file that is on the desktop now
    const b = mk('button', 'mb2-off mb2-del', L('Видалити', 'Delete')); b.type = 'button'; b.title = L('Видалити цей файл з диска й бібліотеки', 'Delete this file from the disk and the library');
    armDelete(b, L('Видалити', 'Delete'), () => { const f = M().f; if (f) del(f); });
    return b;
  }
  function paintLib() {
    if (!ui.lib) return;
    const m = M(), names = m.lib || {};
    ui.lib.textContent = '';
    const add = mk('button', 'mb2-tile mb2-add'); add.type = 'button'; add.innerHTML = '<span>+</span>'; add.title = L('Додати файл', 'Add a file'); add.onclick = () => ui.zone.click();
    ui.lib.append(add);
    lib.forEach(it => ui.lib.append(tile(it, true)));
    if (ui.cnt) ui.cnt.textContent = lib.length ? String(lib.length) : L('порожньо — додай перший файл', 'empty: add your first file');
  }
  function paint() {
    if (!card) return;
    const m = M(), on = !!(m.on && (m.f || m.u || m.w)), vid = on && (m.u || (m.f && VID.test(m.f)) || m.wt === 'video');
    card.classList.toggle('mb2-on', on);
    if (ui.off) ui.off.hidden = !on; if (ui.del) ui.del.hidden = !(on && m.f);
    ui.look && ui.look.classList.toggle('dim', !on);
    if (ui.vh) { ui.vh.hidden = !vid; ui.vrows.forEach(r => { r.hidden = !vid; }); }
    (ui.rows || []).concat(ui.vrows || []).forEach(r => r._p && r._p());
    ui.lib && ui.lib.querySelectorAll('.mb2-tile:not(.mb2-add)').forEach((t, i) => { const it = lib[i]; if (it) t.classList.toggle('on', on && m.f === it.f); });
  }
  /* ---------- HOME: the same thing, right on the first page ("own wallpaper at once when you open the settings") ---------- */
  function homeCard() {
    const pg = document.querySelector('.editor-page[data-page="home"]'); if (!pg || pg.childElementCount < 2 || !HOST) return;
    let c = pg.querySelector('.mb2-home');
    if (c && c._lang === state.uiLang) { homePaint(c); return; }
    if (c) c.remove();
    c = mk('div', 'layout-card s2-card mb2-home'); c._lang = state.uiLang;
    const head = mk('div', 'mb2-head'), ht = mk('div');
    ht.append(mk('div', 'card-title', L('Своє фото або відео на шпалери', 'Your own photo or video as the wallpaper')), mk('p', 'mb2-sub', L('Натисни або перетягни файл сюди — і воно одразу на столі.', 'Click or drop a file here and it is on your desktop at once.')));
    const off = mk('button', 'mb2-off', L('Вимкнути', 'Switch off')); off.type = 'button'; off.onclick = () => { M().on = 0; commit(); };
    const bt = mk('div', 'mb2-btns'); bt.append(off, delBtn());
    head.append(ht, bt);
    const inp = mk('input'); inp.type = 'file'; inp.accept = 'image/*,video/mp4,video/webm,.gif,.mp4,.m4v,.webm,.ogv'; inp.hidden = true;
    inp.onchange = () => { const f = inp.files && inp.files[0]; inp.value = ''; if (f) upload(f); };
    const pick = mk('button', 'wide-btn mb2-pick', L('＋ Обрати файл', '＋ Choose a file')); pick.type = 'button'; pick.onclick = () => inp.click();
    const row = mk('div', 'mb2-hrow'), zb = mk('div', 'mb2-zbar'); zb.append(mk('i')); row.append(pick, inp);
    const strip = mk('div', 'mb2-lib mb2-hlib');
    c.append(head, row, zb, mk('div', 'mb2-st'), strip);
    let dd = 0; const has = e => e.dataTransfer && [...(e.dataTransfer.types || [])].includes('Files');
    c.addEventListener('dragenter', e => { if (has(e)) { e.preventDefault(); dd++; c.classList.add('over'); } }, true);
    c.addEventListener('dragover', e => { if (has(e)) e.preventDefault(); }, true);
    c.addEventListener('dragleave', () => { dd = Math.max(0, dd - 1); if (!dd) c.classList.remove('over'); }, true);
    c.addEventListener('drop', e => { if (!has(e)) return; e.preventDefault(); dd = 0; c.classList.remove('over'); const f = e.dataTransfer.files && e.dataTransfer.files[0]; if (f) upload(f); }, true);
    pg.append(c);
    c._key = ''; homePaint(c);
  }
  function homePaint(c) {
    const m = M(), on = !!(m.on && m.f), key = lib.map(x => x.f).join() + '|' + (on ? m.f : '');
    c.classList.toggle('mb2-on', on); c.querySelectorAll('.mb2-btns > *').forEach(b => { b.hidden = !on; });
    if (c._key === key) return; c._key = key;
    const strip = c.querySelector('.mb2-hlib'); strip.textContent = '';
    lib.slice(0, 8).forEach(it => strip.append(tile(it, false)));
  }
  /* no polling: simple2.js (ydPages) calls refresh when the settings open and when a page was rebuilt (language); every change of ours calls it too */
  function refresh() {
    const old = document.querySelector('.mb2-card');
    if (!old || old._lang !== state.uiLang) { if (old) old.remove(); card = null; ui = {}; build(); }
    homeCard();
    const ov = document.getElementById('editorOverlay'); if (ov && ov.classList.contains('open')) paint();
  }
  let raf = 0;
  const kick = () => { if (!raf) raf = requestAnimationFrame(() => { raf = 0; refresh(); }); };
  function start() {
    if (window.ydPages) ydPages(refresh); else refresh();
    const ov = document.getElementById('editorOverlay');
    if (ov) new MutationObserver(() => { if (ov.classList.contains('open')) list(); }).observe(ov, {attributes: true, attributeFilter: ['class']});
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();})();
