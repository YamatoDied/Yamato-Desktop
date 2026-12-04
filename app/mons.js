/* ===========================================================================================================================================
   mons.js - Release 1.4 part 11: SETTINGS PER MONITOR (EDIT -> STYLE -> MY WALLPAPERS -> card MONITORS).

   state.mons = {snd, m: {id: {p, dim, bl, fit}}}
   - p   = this monitor is PAUSED (it sleeps like under a fullscreen window, the video stops, a web wallpaper is hidden) until it is resumed;
   - dim / bl / fit = own darkening / blur / fit of this monitor; -1 (or missing) = as in the general card above;
   - snd = the id of the ONE monitor that plays the wallpaper sound (0 = the primary one). Before, every monitor played the same video with sound = doubled sound.
   Only the primary page writes the settings. The extra monitors get the change LIVE (script.js: window.monLive), without a page reload.
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof state === 'undefined' || typeof HOST === 'undefined') return;
  const L = (u, e) => state.uiLang === 'UA' ? u : e;
  const H = {'X-YD': '1'};
  const el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
  const MO = id => (state.mons && state.mons.m && state.mons.m[id]) || null;
  const own = id => { if (!state.mons) state.mons = {snd: 0, m: {}}; if (!state.mons.m) state.mons.m = {}; return state.mons.m[id] || (state.mons.m[id] = {p: 0, dim: -1, bl: -1, fit: -1}); };
  const tidy = id => { const o = state.mons.m[id]; if (o && !o.p && !o.own && !(o.dim >= 0) && !(o.bl >= 0) && !(o.fit >= 0)) delete state.mons.m[id]; };

  /* ---------- apply to THIS page (every monitor runs it) ---------- */
  function apply() {
    const o = MO(MON | 0);
    if (window.ydMonPause) window.ydMonPause(!!(o && o.p));
    if (window.ydMyBgApply) window.ydMyBgApply();
    document.documentElement.classList.toggle('yd-monpaused', !!(o && o.p));
  }
  /* the extra monitors: only state.mons changed in the settings file -> apply it, no page reload (script.js calls this) */
  window.monLive = function (txt) {
    try {
      const o = JSON.parse(txt), tmp = {mons: o.mons};
      sanitizeMons(tmp);
      if (tmp.mons) state.mons = tmp.mons;
      apply(); return true;
    } catch (_) { return false; }
  };
  if (OWN) { try { monLive(hostLoad('/__state').text); } catch (_) {} }   // the monitor card belongs to the main settings
  apply();
  document.addEventListener('yd-state', apply);

  /* this screen: its own settings or the same as the main one (a card on the first settings page of every extra monitor) */
  function ownSet(id, on) {   // written into the MAIN settings file; every page hears about it (script.js) and the screen reloads itself
    return fetch('/__state', {headers: H, cache: 'no-store'}).then(r => r.json()).then(s => {
      const M2 = s.mons = s.mons || {snd: 0, m: {}}; M2.m = M2.m || {}; M2.m[id] = Object.assign({p: 0, dim: -1, bl: -1, fit: -1}, M2.m[id], {own: on ? 1 : 0});
      return fetch('/__state?by=' + MON, {method: 'POST', headers: {'X-YD': '1', 'Content-Type': 'application/json'}, body: JSON.stringify(s)});
    });
  }
  if (EXTRA && window.addEventListener) addEventListener('load', () => { if (!window.ydPages) return; ydPages(() => {
    const pg = document.querySelector('.editor-page[data-page="home"]'); if (!pg || pg.querySelector('.mon-own')) return;
    const c = el('div', 'layout-card mon-own'); c.style.cssText = 'flex:none;order:-1';
    c.append(el('div', 'card-title', L('Цей екран', 'This screen')), sw(OWN, L('Незалежні налаштування на цьому екрані', 'Own settings on this screen'), L('Увімкнено: свої шпалери, віджети, розкладка й стиль. Вимкнено: усе як на головному екрані.', 'On: its own wallpaper, widgets, layout and style. Off: the same as the main screen.'), () => hostFlush().then(() => ownSet(MON, !OWN)).then(() => setTimeout(() => location.reload(), 300))));
    pg.prepend(c);
  }); });

  if (EXTRA) return;   // the card exists only on the primary monitor (it is the one that edits)

  /* ---------- the list of monitors (host: /__mons); an old host without it -> two monitors ---------- */
  let list = [0, 1], lastFetch = 0, hostList = false;
  function fetchList(cb) {
    fetch('/__mons', {headers: H, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject()).then(j => {
      const ids = (j && j.mons || []).map(x => x.id | 0); hostList = true;
      list = ids.length ? ids : [0]; if (cb) cb();
    }).catch(() => { hostList = false; if (cb) cb(); });
  }

  /* ---------- the card ---------- */
  let card = null, rowsBox = null, hint = null, openMonId = 0;
  const CHG = fn => { fn(); save(); apply(); render(); };
  function sw(on, label, small, onclick) {
    const r = el('div', 'switch-row', '<div class="switch-text"><b>' + label + '</b><small>' + small + '</small></div>');
    const b = el('button', 'switch' + (on ? ' on' : ''), '<i></i>'); b.type = 'button'; b.setAttribute('role', 'switch'); b.setAttribute('aria-checked', String(!!on)); b.onclick = onclick; r.append(b); return r;
  }
  function slider(label, id, key, max, unit) {
    const o = MO(id), set = o && o[key] >= 0, gen = (state.mybg && state.mybg[key]) || 0, val = set ? o[key] : gen;
    const f = el('label', 'ex-field mon-sl'), s1 = el('span'), v = el('span', 'mon-v'), r = el('input', 'tw-range'), rs = el('button', 'mini-btn mon-rs', L('Як у загальних', 'As general')); rs.type = 'button';
    s1.append(label + ' · ', v); r.type = 'range'; r.min = 0; r.max = max; r.step = 1; r.value = val; v.textContent = set ? val + unit : L('як у загальних (', 'as general (') + val + unit + ')';
    r.oninput = () => { const x = own(id); x[key] = +r.value; v.textContent = r.value + unit; rs.style.display = ''; save(); apply(); };
    rs.style.display = set ? '' : 'none'; rs.onclick = () => CHG(() => { own(id)[key] = -1; tidy(id); });
    f.append(s1, r, rs); return f;
  }
  function row(id) {
    const o = MO(id), isP = id === 0, paused = !!(o && o.p), snd = (state.mons ? state.mons.snd | 0 : 0) === id;
    const isOpen = openMonId === id;
    const c = el('div', 'mon-row' + (paused ? ' paused' : '') + (isOpen ? ' open' : ''));

    /* clickable header: slides out / expands monitor settings on click */
    const head = el('button', 'mon-head-btn');
    head.type = 'button';
    head.title = L('Натисни, щоб висунути / сховати налаштування', 'Click to slide out / collapse settings');
    const nameBox = el('div', 'mon-name', '<b>' + L('МОНІТОР ', 'MONITOR ') + (id + 1) + '</b><small>' + (isP ? L('головний (тут редагуєш)', 'main (you edit here)') : L('додатковий', 'extra')) + '</small>');
    const badgeText = paused ? L('ПАУЗА', 'PAUSED') : (snd ? L('ЗВУК ШПАЛЕР', 'WP AUDIO') : L('АКТИВНИЙ', 'ACTIVE'));
    const badge = el('span', 'mon-badge' + (paused ? ' mon-st-paused' : (snd ? ' mon-st-snd' : '')), badgeText);
    const chev = el('span', 'mon-chev', '▾');
    head.append(nameBox, badge, chev);
    head.onclick = e => {
      e.stopPropagation();
      openMonId = (openMonId === id ? null : id);
      render();
    };
    c.append(head);

    /* collapsible settings body */
    const body = el('div', 'mon-body-collapse' + (isOpen ? ' open' : ''));
    body.append(sw(paused, L('Пауза', 'Pause'), L('Шпалери на цьому моніторі завмирають: відео стоїть, анімації спинено, процесор не вантажиться. Інші монітори працюють далі', 'The wallpaper on this monitor freezes: the video stops, animations stop, no CPU is used. The other monitors keep going'), () => CHG(() => { const x = own(id); x.p = x.p ? 0 : 1; tidy(id); })));
    if (!isP) body.append(sw(o && o.own, L('Незалежні налаштування на цьому екрані', 'Own settings on this screen'), L('Увімкнено: свої шпалери, віджети, розкладка й стиль (налаштовуються на тому екрані). Вимкнено: усе як тут.', 'On: its own wallpaper, widgets, layout and style (set on that screen). Off: the same as here.'), () => CHG(() => { const x = own(id); x.own = x.own ? 0 : 1; tidy(id); })));
    const sd = el('div', 'ex-field mon-snd'); sd.append(el('span', '', L('Звук шпалер', 'Wallpaper sound')));
    const sb = el('button', 'mini-btn' + (snd ? ' active' : ''), snd ? L('ГРАЄ ТУТ', 'PLAYS HERE') : L('ГРАТИ ТУТ', 'PLAY HERE')); sb.type = 'button';
    sb.onclick = () => { if (snd) return; CHG(() => { if (!state.mons) state.mons = {snd: 0, m: {}}; state.mons.snd = id; }); };
    sd.append(sb); body.append(sd);
    const ff = el('div', 'ex-field'); ff.append(el('span', '', L('Як вписати', 'Fit')));
    const sg = el('div', 'seg tw-seg'), cur = o && o.fit >= 0 ? o.fit : -1;
    [L('ЯК ВСІ', 'GENERAL'), L('ЗАПОВНИТИ', 'FILL'), L('ЦІЛКОМ', 'WHOLE'), L('РОЗТЯГНУТИ', 'STRETCH')].forEach((n, i) => {
      const b = el('button', 'mini-btn' + (cur === i - 1 ? ' active' : ''), n); b.type = 'button';
      b.onclick = () => CHG(() => { own(id).fit = i - 1; tidy(id); }); sg.append(b);
    });
    ff.append(sg); body.append(ff);
    body.append(slider(L('Затемнення', 'Darkening'), id, 'dim', 90, '%'), slider(L('Розмиття', 'Blur'), id, 'bl', 30, ' px'));
    c.append(body);
    return c;
  }
  function fillRows(box) {
    box.innerHTML = ''; list.forEach(id => box.append(row(id)));
    state.mons && Object.keys(state.mons.m || {}).forEach(k => { k = +k; if (!list.includes(k) && state.mons.m[k] && state.mons.m[k].p) { /* a paused monitor that is not on the list now (unplugged): still can be resumed */ box.append(row(k)); } });
  }
  function syncRow() {
    const r = sw(!(state.mons && state.mons.sync === 0), L('Однакові шпалери рухаються синхронно', 'The same wallpaper moves in step'), L('Відео або жива сцена йде однаково на всіх екранах. Вимкнено: кожен екран сам по собі.', 'A video or a living scene runs in step on all screens. Off: every screen on its own.'), () => CHG(() => { if (!state.mons) state.mons = {snd: 0, m: {}}; state.mons.sync = state.mons.sync === 0 ? 1 : 0; const n = syncRow(); r.replaceWith(n); }));
    return r;
  }
  function render() {
    if (!card) return;
    fillRows(rowsBox);
    hint.textContent = hostList ? L('Знайдено моніторів: ', 'Monitors found: ') + list.length + '.' : L('Хост не повідомив про монітори, тому показано два. Для 3+ моніторів онови програму.', 'The host did not report the monitors, so two are shown. For 3+ monitors update the program.');
  }
  function build() {
    const sp = document.querySelector('[data-subpage="mybg"]'); if (!sp || sp.querySelector('.mon-card')) return;
    card = el('div', 'layout-card mon-card');
    card.append(el('div', 'card-title', L('МОНІТОРИ: ПАУЗА Й НАЛАШТУВАННЯ', 'MONITORS: PAUSE AND SETTINGS')));
    card.append(el('p', 'mb-lead', L('Натисни на монітор, щоб висунути його параметри. Кожен монітор можна налаштувати окремо. Звук шпалер грає лише з одного монітора.', 'Click on a monitor to slide out its settings. Each monitor can be customized individually. Wallpaper sound plays from ONE monitor only.')));
    card.append(syncRow()); rowsBox = el('div', 'mon-rows'); hint = el('div', 'mb-hint');
    card.append(rowsBox, hint); sp.append(card); render(); fetchList(render);
  }

  build();
  /* the list is refreshed while the card is on screen (a monitor plugged in / out) */
  setInterval(() => { if (card && card.offsetParent && Date.now() - lastFetch > 4000) { lastFetch = Date.now(); const k = list.join(); fetchList(() => { if (list.join() !== k) render(); }); } }, 2000);
  document.addEventListener('click', e => { if (e.target.closest && e.target.closest('[data-sub="mybg"]')) { lastFetch = Date.now(); fetchList(render); } });
  window.ydMonsSync = () => { render(); };
})();
