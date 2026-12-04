/* ===========================================================================================================================================
   musictab.js - Release 1.4: Dedicated MUSIC tab (data-page="music").
   - 1) "Плейлисти музики" (Multiple custom playlists: create, switch, delete, add tracks by URL)
   - 2) "Улюблена музика (сердечко)" (Tracks favorited from desktop player + button to add into custom playlists)
   =========================================================================================================================================== */
(function () {
  'use strict';
  if (typeof window === 'undefined') return;

  const L = (u, e) => (typeof state !== 'undefined' && state.uiLang === 'EN') ? e : u;
  const $ = id => document.getElementById(id);
  const esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));   // part 27: names / titles / artists come from outside (a video title, a playing track) and must never become HTML
  const el = (tag, cls, html) => { const e = document.createElement(tag); if (cls) e.className = cls; if (html != null) e.innerHTML = html; return e; };

  function ensureState() {
    if (typeof state === 'undefined') return false;
    if (!state.favMusic) state.favMusic = [];
    if (!state.userPlaylists || typeof state.userPlaylists !== 'object' || Array.isArray(state.userPlaylists)) {
      state.userPlaylists = {
        'pl_default': {
          id: 'pl_default',
          name: state.uiLang === 'EN' ? 'My Playlist' : 'Мій плейлист',
          items: Array.isArray(state.musicUrls) ? state.musicUrls.slice() : []
        }
      };
    }
    const plKeys = Object.keys(state.userPlaylists);
    if (!plKeys.length) {
      state.userPlaylists['pl_default'] = { id: 'pl_default', name: state.uiLang === 'EN' ? 'My Playlist' : 'Мій плейлист', items: [] };
    }
    if (!state.activePlaylistId || !state.userPlaylists[state.activePlaylistId]) {
      state.activePlaylistId = Object.keys(state.userPlaylists)[0];
    }
    return true;
  }

  const esc0 = v => String(v == null ? '' : v).replace(/[&<>"']/g, c => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[c]));
  function detectPlatform(url) {
    url = String(url || '').toLowerCase();
    if (url.includes('music.youtube.com')) return {name: 'YouTube Music', cls: 'plat-ytm', ico: 'film'};
    if (url.includes('youtube.com') || url.includes('youtu.be')) return {name: 'YouTube', cls: 'plat-yt', ico: 'film'};
    if (url.includes('spotify.com')) return {name: 'Spotify', cls: 'plat-sp', ico: 'sp'};
    if (url.includes('soundcloud.com')) return {name: 'SoundCloud', cls: 'plat-sc', ico: 'sc'};
    return {name: 'Web / Audio', cls: 'plat-web', ico: 'link'};
  }

  function renderMusicTab() {
    const root = $('musicTabRoot');
    if (!root) return;
    if (!ensureState()) return;
    root.innerHTML = '';

    /* ===== Heading ===== */
    const head = el('div', 'page-heading');
    head.innerHTML = `<div><h2>${L('МУЗИКА', 'MUSIC')}</h2><p>${L('Керування плейлистами, створення власних списків та збережена музика з сердечком.', 'Manage music playlists, create custom lists, and browse favorited tracks.')}</p></div>`;
    root.append(head);

    /* =========================================================================
       Card 1: Плейлисти музики (Створення та керування плейлистами)
       ========================================================================= */
    const cPlaylists = el('div', 'layout-card move-card mus-card');
    cPlaylists.append(el('div', 'card-title', L('ПЛЕЙЛИСТИ МУЗИКИ', 'MUSIC PLAYLISTS')));
    cPlaylists.append(el('p', 'mb-lead', L('Створюй різні плейлисти (для роботи, чілу, тренувань), перемикай їх та додавай посилання на YouTube Music, Spotify або SoundCloud.', 'Create custom playlists, switch between them, and add tracks from YouTube Music, Spotify or SoundCloud.')));

    /* Playlist Tabs Selector + Create Playlist Button */
    const plTabsRow = el('div', 'mus-pl-tabs-row');
    const plTabs = el('div', 'mus-pl-tabs');
    const plEntries = Object.entries(state.userPlaylists);

    plEntries.forEach(([id, pl]) => {
      const isCur = id === state.activePlaylistId;
      const tab = el('button', 'mini-btn mus-pl-tab' + (isCur ? ' active' : ''), (isCur ? '▶ ' : '') + esc(pl.name) + ` (${(pl.items || []).length})`);
      tab.title = isCur ? L('Зараз вибраний: його грає плеєр на столі', 'Selected now: the desktop player plays it') : L('Вибрати цей плейлист для плеєра', 'Select this playlist for the player');
      tab.type = 'button';
      tab.onclick = () => {
        state.activePlaylistId = id;
        save();
        renderMusicTab();
      };
      plTabs.append(tab);
    });

    const newPlBtn = el('button', 'mini-btn mus-pl-new-btn', L('+ НОВИЙ ПЛЕЙЛИСТ', '+ NEW PLAYLIST'));
    newPlBtn.type = 'button';
    newPlBtn.onclick = () => {
      const name = L('Плейлист ', 'Playlist ') + (Object.keys(state.userPlaylists).length + 1);
      const newId = 'pl_' + Date.now();
      state.userPlaylists[newId] = { id: newId, name, items: [] };
      state.activePlaylistId = newId;
      save();
      renderMusicTab();
      setTimeout(() => { const n = document.querySelector('#musicTabRoot .mus-name'); if (n) { n.focus(); n.select(); } }, 30);   // the name can be typed at once
    };

    plTabsRow.append(plTabs, newPlBtn);
    cPlaylists.append(plTabsRow);

    /* Active Playlist Details */
    const curPl = state.userPlaylists[state.activePlaylistId] || plEntries[0][1];
    const plMetaRow = el('div', 'mus-pl-meta-row');
    const plTitle = el('div', 'mus-pl-title');
    const nameIn = el('input', 'ex-input mus-name'); nameIn.type = 'text'; nameIn.maxLength = 40; nameIn.value = curPl.name;
    nameIn.title = L('Назва плейлиста: зміни її й натисни Enter', 'Playlist name: change it and press Enter'); nameIn.setAttribute('aria-label', nameIn.title);
    const commitName = () => {
      const v = nameIn.value.trim().slice(0, 40);
      if (!v) { nameIn.value = curPl.name; return; }
      if (v !== curPl.name) { curPl.name = v; save(); renderMusicTab(); if (typeof toast === 'function') toast(L('Плейлист названо: ', 'Playlist renamed: ') + v); }
    };
    nameIn.onkeydown = e => { if (e.key === 'Enter') nameIn.blur(); else if (e.key === 'Escape') { nameIn.value = curPl.name; nameIn.blur(); } };
    nameIn.onblur = commitName;
    plTitle.append(nameIn, el('small', 'mus-pl-count', `${(curPl.items || []).length} ${L('треків', 'tracks')}`), el('span', 'mus-pl-now', '▶ ' + L('грає плеєр на столі', 'used by the desktop player')));
    plMetaRow.append(plTitle);

    if (plEntries.length > 1) {
      const delPlBtn = el('button', 'mini-btn mus-btn-del', ydIco('trash') + L('Видалити цей плейлист', 'Delete playlist'));
      delPlBtn.type = 'button';
      delPlBtn.onclick = () => {
        if (confirm(L(`Видалити плейлист "${curPl.name}"?`, `Delete playlist "${curPl.name}"?`))) {
          delete state.userPlaylists[curPl.id];
          state.activePlaylistId = Object.keys(state.userPlaylists)[0];
          save();
          renderMusicTab();
        }
      };
      plMetaRow.append(delPlBtn);
    }
    cPlaylists.append(plMetaRow);

    /* Input row to add tracks into active playlist */
    const inRow = el('div', 'mus-in-row');
    const inp = el('input', 'ex-input mus-in');
    inp.type = 'url';
    inp.placeholder = L(`Додати посилання в "${curPl.name}" (YouTube Music, Spotify, SoundCloud)...`, `Add link to "${curPl.name}" (YouTube Music, Spotify, SoundCloud)...`);
    const addBtn = el('button', 'mus-add-btn', L('+ ДОДАТИ В ПЛЕЙЛИСТ', '+ ADD TO PLAYLIST'));
    addBtn.type = 'button';
    const doAddTrack = () => {
      const v = (inp.value || '').trim();
      if (!v) return;
      const plat = detectPlatform(v);
      if (!curPl.items) curPl.items = [];
      curPl.items.push({
        url: v,
        title: v.replace(/^https?:\/\//i, ''),
        platform: plat.name,
        addedAt: Date.now()
      });
      save();
      inp.value = '';
      renderMusicTab();
      if (typeof toast === 'function') toast(L('Трек додано в плейлист: ', 'Track added to playlist: ') + curPl.name);
    };
    addBtn.onclick = doAddTrack;
    inp.onkeydown = e => { if (e.key === 'Enter') doAddTrack(); };
    inRow.append(inp, addBtn);
    cPlaylists.append(inRow);

    /* Tracks List */
    const list = el('div', 'mus-list');
    const items = curPl.items || [];
    if (!items.length) {
      list.append(el('div', 'mus-empty', L(`У плейлисті "${esc(curPl.name)}" поки немає треків. Вставте посилання або додайте з улюблених (сердечко)!`, `Playlist "${esc(curPl.name)}" is empty. Paste a link or add from favorites (hearts)!`)));
    } else {
      items.forEach((it, idx) => {
        const row = el('div', 'mus-item-row');
        const plat = detectPlatform(it.url);
        const num = el('span', 'mus-num', '#' + (idx + 1));
        const isSearch = /\/search\?q=/.test(it.url || '');
        const badge = el('span', 'mus-plat-badge ' + plat.cls, ydIco(plat.ico) + (isSearch ? L('Пошук', 'Search') : plat.name));
        const info = el('div', 'mus-item-info', `<b>${esc(it.title || it.url)}</b><small>${esc(it.url || it.artist || '')}</small>`);
        
        const actions = el('div', 'mus-item-acts');
        const playBtn = el('button', 'mini-btn mus-btn-play', ydIco('out') + L('ВІДКРИТИ', 'OPEN'));
        playBtn.type = 'button';
        playBtn.onclick = () => { if (window.ydOpenMusicUrl) ydOpenMusicUrl(it.url); };

        const delBtn = el('button', 'mini-btn mus-btn-del', ydIco('x')); delBtn.setAttribute('aria-label', L('Видалити', 'Delete'));
        delBtn.type = 'button';
        delBtn.title = L('Видалити з плейлиста', 'Remove from playlist');
        delBtn.onclick = () => {
          curPl.items.splice(idx, 1);
          save();
          renderMusicTab();
        };

        actions.append(playBtn, delBtn);
        row.append(num, badge, info, actions);
        list.append(row);
      });
    }
    cPlaylists.append(list);
    root.append(cPlaylists);

    /* =========================================================================
       Card 2: Улюблена музика (сердечко) + Додавання у будь-який плейлист
       ========================================================================= */
    const cFav = el('div', 'layout-card move-card mus-card');
    cFav.append(el('div', 'card-title', L('УЛЮБЛЕНА МУЗИКА (СЕРДЕЧКО)', 'FAVORITE MUSIC (HEART)')));
    cFav.append(el('p', 'mb-lead', L('Треки, збережені натисканням сердечка у плеєрі робочого столу. Ти можеш шукати їх або в 1 клік додати у будь-який створений плейлист.', 'Tracks favorited via the desktop player heart button. Search them or add to any custom playlist in 1 click.')));

    const favList = el('div', 'mus-list');
    const favs = state.favMusic;
    if (!favs.length) {
      favList.append(el('div', 'mus-empty', L('У тебе поки немає улюблених треків. Слухай музику (Spotify, браузер, YouTube) і тисни сердечко у плеєрі на робочому столі!', 'No favorites yet. Listen to music and click the heart button in the desktop player!')));
    } else {
      favs.forEach((fv, idx) => {
        const row = el('div', 'mus-item-row');
        const heartIco = el('span', 'mus-heart-ico', ydIco('heartFill'));
        const info = el('div', 'mus-item-info', `<b>${esc(fv.track || fv.title || L('Невідомий трек', 'Unknown track'))}</b><small>${esc(fv.artist ? fv.artist + (fv.app ? ' · ' + fv.app : '') : (fv.app || ''))}</small>`);
        const actions = el('div', 'mus-item-acts');

        /* Search on YouTube Music */
        const searchBtn = el('button', 'mini-btn mus-btn-search', ydIco('search') + L('ШУКАТИ', 'SEARCH'));
        searchBtn.type = 'button';
        searchBtn.title = L('Шукати в YouTube Music', 'Search on YouTube Music');
        searchBtn.onclick = () => {
          const q = encodeURIComponent((fv.track || fv.title || '') + ' ' + (fv.artist || ''));
          if (window.ydOpenMusicUrl) ydOpenMusicUrl('https://music.youtube.com/search?q=' + q);
        };

        /* Add to Playlist Dropdown/Selector Button */
        const addPlBox = el('div', 'mus-add-pl-box');
        const addPlBtn = el('button', 'mini-btn mus-btn-addpl', ydIco('plus') + L('В ПЛЕЙЛИСТ', 'TO PLAYLIST') + ydIco('chevron'));
        addPlBtn.type = 'button';
        
        const plMenu = el('div', 'mus-pl-menu', '');
        plMenu.style.display = 'none';
        plEntries.forEach(([id, pl]) => {
          const itemBtn = el('button', 'mus-pl-menu-item', ydIco('note') + esc0(pl.name));
          itemBtn.type = 'button';
          itemBtn.onclick = (e) => {
            e.stopPropagation();
            plMenu.style.display = 'none';
            if (!pl.items) pl.items = [];
            const trackName = (fv.track || fv.title || '').trim();
            const artistName = (fv.artist || '').trim();
            const ytmUrl = 'https://music.youtube.com/search?q=' + encodeURIComponent(trackName + ' ' + artistName);
            pl.items.push({
              url: fv.url || ytmUrl,
              title: trackName ? (trackName + (artistName ? ' - ' + artistName : '')) : (fv.app || 'Track'),
              platform: 'YouTube Music',
              addedAt: Date.now()
            });
            save();
            renderMusicTab();
            if (typeof toast === 'function') toast(L(`Додано "${trackName || 'Трек'}" у плейлист "${pl.name}"!`, `Added to "${pl.name}"!`));
          };
          plMenu.append(itemBtn);
        });

        addPlBtn.onclick = (e) => {
          e.stopPropagation();
          const isOpen = plMenu.style.display === 'block';
          document.querySelectorAll('.mus-pl-menu').forEach(m => m.style.display = 'none');
          plMenu.style.display = isOpen ? 'none' : 'block';
        };

        addPlBox.append(addPlBtn, plMenu);

        /* Remove favorite */
        const delBtn = el('button', 'mini-btn mus-btn-del', ydIco('x')); delBtn.setAttribute('aria-label', L('Видалити', 'Delete'));
        delBtn.type = 'button';
        delBtn.title = L('Видалити з улюблених', 'Remove from favorites');
        delBtn.onclick = () => {
          state.favMusic.splice(idx, 1);
          save();
          renderMusicTab();
          if (typeof mwText === 'function') mwText();
        };

        actions.append(searchBtn, addPlBox, delBtn);
        row.append(heartIco, info, actions);
        favList.append(row);
      });
    }
    cFav.append(favList);
    root.append(cFav);
  }

  window.ydRenderMusicTab = renderMusicTab;
  { const pt = window.aiOnTranslate; window.aiOnTranslate = function () { const r = pt && pt.apply(this, arguments); renderMusicTab(); return r; }; }   // the language changed

  /* Global click to close playlist menus */
  document.addEventListener('click', () => {
    document.querySelectorAll('.mus-pl-menu').forEach(m => m.style.display = 'none');
  });

  /* Redraw when music tab is opened or on state change */
  document.addEventListener('click', e => {
    if (e.target.closest && e.target.closest('.editor-tab[data-tab="music"]')) {
      setTimeout(() => { try { renderMusicTab(); } catch (_) {} }, 40);
    }
  });

  document.addEventListener('DOMContentLoaded', () => {
    setTimeout(() => { try { renderMusicTab(); } catch (_) {} }, 800);
  });
})();
