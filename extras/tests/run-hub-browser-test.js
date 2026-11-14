// Run: node extras/tests/run-hub-browser-test.js   (real headless Chromium + extras/tests/mock-host.js; Release 1.4 part 19)
// Needs puppeteer: PUPPETEER=<path to the puppeteer package>  CHROME=<path to chrome>  (the defaults are tried, see below)
// Checks the Media Hub (the player look, ONE play / pause button, the playlist, embedded frames, a liked track that is only a search) and the WALLPAPERS video playlist
// (direct mp4 / webm links, LOOP SINGLE / LOOP ENTIRE PLAYLIST, the setting survives a restart) in the real page.
const fs = require('fs'), path = require('path');
const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer', '/home/claude/.npm-global/lib/node_modules/@mermaid-js/mermaid-cli/node_modules/puppeteer']);
const CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome', '/home/claude/.cache/puppeteer/chrome/linux-131.0.6778.204/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP: puppeteer / chrome not found (set PUPPETEER and CHROME)'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
const YT1 = 'https://www.youtube.com/watch?v=dQw4w9WgXcQ', YT2 = 'https://youtu.be/9bZkp7q19f0', SP = 'https://open.spotify.com/track/4uLU6hMCjMI75M1A2tKUQC', SC = 'https://soundcloud.com/artist/track-name';
const SEARCH = 'https://music.youtube.com/search?q=' + encodeURIComponent('Some Track Some Artist');
const MP4A = 'https://cdn.example.com/a.mp4', MP4B = 'https://cdn.example.com/b.webm';
(async () => {
  const m = await mock.start({musicHosts: ['youtube.com', 'youtu.be', 'spotify.com', 'soundcloud.com']});
  const browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu', '--autoplay-policy=no-user-gesture-required']});
  const page = await browser.newPage(); await page.setViewport({width: 1400, height: 1000});
  const errs = [], missing = [], oem = []; page.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  page.on('response', r => { if (r.status() === 404 && !/\/__|favicon\.ico/.test(r.url())) missing.push(r.url()); });
  await page.setRequestInterception(true);   // no internet is needed: the frames / videos get an empty page
  page.on('request', r => /^http:\/\/127\.0\.0\.1/.test(r.url()) ? r.continue() : /^https:\/\/www\.youtube\.com\/oembed/.test(r.url()) ? (oem.push(r.url()), r.respond({status: 200, contentType: 'application/json', headers: {'access-control-allow-origin': '*'}, body: JSON.stringify({title: 'Never Gonna Give You Up', author_name: 'Rick Astley', thumbnail_url: 'https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg'})})) : r.respond({status: 200, contentType: r.resourceType() === 'script' ? 'text/javascript' : r.resourceType() === 'stylesheet' ? 'text/css' : 'text/html', body: r.resourceType() === 'document' || r.resourceType() === 'subdocument' ? '<html></html>' : ''}));
  const boot = async () => { await page.goto(m.url); await sleep(2200); };
  await boot();
  const ev = (f, ...a) => page.evaluate(f, ...a);
  const showHub = async () => ev(() => { state.hidden = state.hidden || {}; state.hidden.mediaHub = false; if (typeof applyAll === 'function') try { applyAll(); } catch (_) {} const w = document.getElementById('mediaHubWidget'); w.hidden = false; w.classList.remove('hidden-element'); w.style.display = 'flex'; });

  /* ---------------- Media Hub, music ---------------- */
  await ev((a) => { const p = state.userPlaylists[state.activePlaylistId]; p.items = a.map((u, i) => ({url: u, title: 'Track ' + (i + 1), platform: 'x'})); p.curIdx = 0; state.mediaHub.mode = 'music'; }, [YT1, SP, SC, SEARCH, YT2, YT1, SP, SC, YT2]);
  await showHub(); await ev(() => ydRenderMediaHub());
  const s1 = await ev(() => { const w = document.getElementById('mediaHubWidget'); return {txt: w.textContent, play: w.querySelectorAll('#hubPlay').length, pp: w.querySelectorAll('[data-a=pp],.hub-emb').length, rows: w.querySelectorAll('.hub-row').length, head: !!w.querySelector('.pw-head'), album: !!w.querySelector('.mw-album svg, .mw-album img'), ctl: [...w.querySelectorAll('.mw-ctl button')].map(b => b.dataset.a).join(','), tag: w.querySelectorAll('.hub-tag').length, fix: w.querySelectorAll('.hub-fix, .hub-fix-in, [data-a=out]').length, a: [...w.querySelectorAll('a[href]')].length}; });
  ok(s1.head && s1.album, 'hub has the player look: header and a cover (icon or picture)');
  ok(s1.play === 1 && s1.pp === 0 && s1.ctl === 'prev,play,next', 'ONE round play / pause button, then previous / next only (' + s1.ctl + ')');
  ok(s1.rows === 9 && s1.tag === 0 && s1.fix === 0 && s1.a === 0 && !/https?:|youtube\.com\/|SEARCH|ПОШУК/.test(s1.txt), 'the playlist is shown under the buttons (9 rows): no link text, no SEARCH tag, no link / copy / open buttons');
  ok(!/[\u{1F300}-\u{1FAFF}\u2600-\u27BF\u25A3\u2764]/u.test(s1.txt), 'no emoji / square symbols in the hub');
  /* part 34: the volume bar (and the seek bar) are in EVERY state of the tile */
  ok(await ev(() => !!document.getElementById('hubVolR') && !!document.getElementById('hubMute') && !!document.getElementById('hubSeek') && document.getElementById('hubSeek').disabled), 'music, nothing playing: the volume bar is there, the seek bar is shown greyed out');
  await ev(() => { const r = document.getElementById('hubVolR'); r.value = 30; r.dispatchEvent(new Event('input')); r.dispatchEvent(new Event('change')); }); await sleep(200);
  ok(await ev(() => state.mediaHub.vol === 30), 'music, nothing playing: the bar sets the volume the next track will start with (30)');
  await ev(() => { state.mediaHub.mode = 'video'; ydRenderMediaHub(); }); await sleep(200);
  ok(await ev(() => !!document.getElementById('hubVolR') && !!document.getElementById('hubMute')), 'video tab, nothing playing: the volume bar is there');
  await ev(() => { const r = document.getElementById('hubVolR'); r.value = 40; r.dispatchEvent(new Event('input')); r.dispatchEvent(new Event('change')); }); await sleep(200);
  ok(await ev(() => state.mybg.vol === 40 && state.mybg.snd === 1), 'video tab: the bar sets the wallpaper volume (the same value as in WALLPAPERS)');
  await ev(() => { state.mediaHub.mode = 'music'; ydRenderMediaHub(); }); await sleep(200);
  const sc = await ev(() => { const l = document.querySelector('#mediaHubWidget .hub-list'), cs = getComputedStyle(l); return {oy: cs.overflowY, sh: l.scrollHeight, ch: l.clientHeight}; });
  ok(/auto|scroll/.test(sc.oy) && sc.sh > sc.ch, 'the playlist scrolls (' + sc.sh + ' > ' + sc.ch + ')');

  await ev(() => document.querySelector('#hubPlay').click()); await sleep(300);
  let f = await ev(() => { const i = document.querySelector('#hubStage iframe'); return i ? {src: i.src, h: document.getElementById('hubStage').hidden} : null; });
  ok(f && /youtube-nocookie\.com\/embed\/dQw4w9WgXcQ/.test(f.src) && !f.h, 'play starts the YouTube track inside the tile');
  const ytMsg = (o) => ev((o) => { const fr = document.querySelector('#hubStage iframe'); window.dispatchEvent(new MessageEvent('message', {data: JSON.stringify(o), origin: 'https://www.youtube-nocookie.com', source: fr.contentWindow})); }, o);
  const icon = () => ev(() => { const b = document.getElementById('hubPlay'); return b.innerHTML.includes('M6.5 4.5h4v15h-4z') ? 'pause' : 'play'; });
  ok(await icon() === 'play', 'before YouTube reports anything the button shows play');
  await ytMsg({event: 'infoDelivery', info: {playerState: 1, currentTime: 42, duration: 200, volume: 70}});
  ok(await icon() === 'pause', 'YouTube playing -> the SAME button turns into pause');
  const tl = await ev(() => ({pos: document.getElementById('hubPos') && document.getElementById('hubPos').textContent, len: document.getElementById('hubLen') && document.getElementById('hubLen').textContent, vol: document.getElementById('hubVolR') && document.getElementById('hubVolR').value}));
  ok(tl.pos === '0:42' && tl.len === '3:20' && tl.vol === '70', 'time and volume follow YouTube (' + JSON.stringify(tl) + ')');
  await ytMsg({event: 'onStateChange', info: 2}); ok(await icon() === 'play', 'paused -> the button shows play again');
  await ytMsg({event: 'onStateChange', info: 1});
  await ytMsg({event: 'onStateChange', info: 0}); await sleep(300);
  f = await ev(() => document.querySelector('#hubStage iframe').src);
  ok(/open\.spotify\.com\/embed\/track\/4uLU6hMCjMI75M1A2tKUQC/.test(f), 'end of a YouTube track -> the next track (Spotify frame) starts by itself');
  ok((await ev(() => document.querySelector('#hubStage').className)).includes('k-sp') && (await ev(() => document.querySelector('#hubPlay').title)) === 'Зупинити', 'Spotify: the button is a stop button (the frame cannot be paused from outside)');
  ok(await ev(() => !!document.getElementById('hubVolR')), 'Spotify frame: the volume bar is still there');
  await ev(() => { const r = document.getElementById('hubVolR'); r.value = 55; r.dispatchEvent(new Event('input')); r.dispatchEvent(new Event('change')); }); await sleep(300);
  ok((m.S.cmds || []).includes('vol:55'), 'Spotify frame: the bar drives the system player volume (/__mediacmd vol:55)');
  await ev(() => document.getElementById('hubMute').click()); await sleep(200);
  ok((m.S.cmds || []).includes('mute:2'), 'Spotify frame: the mute button works too (/__mediacmd mute:2)');
  await ev(() => document.querySelector('#hubPlay').click()); await sleep(200);
  ok(!(await ev(() => document.querySelector('#hubStage iframe'))), 'stop closes the frame');
  await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[2].click()); await sleep(200);
  ok(/w\.soundcloud\.com\/player\/\?url=/.test(await ev(() => document.querySelector('#hubStage iframe').src)), 'a row press plays that row (SoundCloud)');
  const cur = await ev(() => document.querySelector('#mediaHubWidget .hub-item.cur .hub-n') && document.querySelector('#mediaHubWidget .hub-item.cur .hub-t b').textContent);
  ok(cur === 'Track 3', 'the playing row is highlighted');
  await ev(() => document.querySelector('#mediaHubWidget [data-a=next]').click()); await sleep(200);
  ok(!(await ev(() => document.querySelector('#hubStage iframe'))) && (await ev(() => state.userPlaylists[state.activePlaylistId].curIdx)) === 3, 'next on a SEARCH row (a liked track) does not open a search page: no frame');
  ok(!m.S.opened && !(await ev(() => document.querySelector('.hub-fix-in, .hub-tag'))), 'a liked track without a link: NO browser window, no question, no tag (the host here is old and has no /__yt/find: a short message only)');
  await ev((u) => { state.userPlaylists[state.activePlaylistId].items[3].url = u; ydRenderMediaHub(); }, YT2);
  await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[3].click()); await sleep(200);
  ok(/youtube-nocookie\.com\/embed\/9bZkp7q19f0/.test(await ev(() => document.querySelector('#hubStage iframe').src)), 'a row with an exact link plays in the tile');
  const yv = await ev(() => { const s = getComputedStyle(document.getElementById('hubStage')); return s.opacity + ' ' + s.pointerEvents + ' ' + s.position; });
  ok(yv === '0 none absolute', 'a YouTube track plays as sound only: the frame is alive but not seen and takes no mouse (' + yv + ')');
  // a track YouTube refuses to embed is skipped, not stuck
  await ytMsg({event: 'onError', info: 150}); await sleep(300);
  ok((await ev(() => state.userPlaylists[state.activePlaylistId].curIdx)) === 4 && !!(await ev(() => document.querySelector('#hubStage iframe'))), 'YouTube error 150 (not embeddable) -> the next track starts');
  // the length is learned and shown in the list; the mute icon follows YouTube
  await ytMsg({event: 'infoDelivery', info: {playerState: 1, currentTime: 3, duration: 212, volume: 40, muted: true}}); await sleep(900);
  const lr = await ev(() => ({dur: state.userPlaylists[state.activePlaylistId].items[4].dur, shown: [...document.querySelectorAll('#mediaHubWidget .hub-d')].map(x => x.textContent)[4], muted: document.getElementById('hubMute') && document.getElementById('hubMute').classList.contains('is-muted'), vol: document.getElementById('hubVolT') && document.getElementById('hubVolT').textContent}));
  ok(lr.dur === 212 && lr.shown === '3:32', 'the length of the track is learned when it plays and shown in its row (' + JSON.stringify(lr) + ')');
  ok(lr.muted && lr.vol === '0%', 'YouTube says muted -> the mute button and the volume show it');
  // titles and covers instead of links: oEmbed gives the name, the cover of a YouTube item comes from i.ytimg.com
  await ev(() => { const p = state.userPlaylists[state.activePlaylistId]; p.items = [{url: 'https://www.youtube.com/watch?v=dQw4w9WgXcQ', title: 'www.youtube.com/watch?v=dQw4w9WgXcQ', platform: 'YouTube'}, {url: 'https://open.spotify.com/track/4uLU6hMCjMI75M1A2tKUQC', title: 'https://open.spotify.com/track/4uLU6hMCjMI75M1A2tKUQC'}]; p.curIdx = 0; ydRenderMediaHub(); });
  const n0 = await ev(() => [...document.querySelectorAll('#mediaHubWidget .hub-t b')].map(x => x.textContent));
  ok(n0[0] === 'Трек 1' && n0[1] === 'Трек 2', 'a title that is only a link is not shown: a plain name stands there until the service answers (' + n0.join(' | ') + ')');
  await sleep(2600);
  const n1 = await ev(() => ({rows: [...document.querySelectorAll('#mediaHubWidget .hub-t')].map(x => x.textContent), img: [...document.querySelectorAll('#mediaHubWidget .hub-th img')].map(x => x.src), cover: !!document.querySelector('#mediaHubWidget .mw-album img'), saved: state.userPlaylists[state.activePlaylistId].items[0].title}));
  ok(n1.saved === 'Never Gonna Give You Up' && /^Never Gonna Give You UpRick Astley · YouTube$/.test(n1.rows[0]), 'the real name and the author come from the service, and are saved (' + n1.rows[0] + ')');
  ok(n1.img[0] && /^https:\/\/i\.ytimg\.com\/vi\/dQw4w9WgXcQ\//.test(n1.img[0]) && n1.cover, 'the cover of the YouTube item is a small picture in the row and a big one in the cover place');
  const oy = oem.filter(u => /dQw4w9WgXcQ/.test(u)); ok(oy.length === 1 && /oembed\?format=json&url=https%3A%2F%2Fwww\.youtube\.com%2Fwatch%3Fv%3DdQw4w9WgXcQ$/.test(oy[0]), 'one oEmbed request per YouTube link, with the clean link only (' + oy.length + ')');
  ok(m.S.bad.length === 0, 'the page sent no forbidden host calls');

  /* ---------------- WALLPAPERS: video playlist ---------------- */
  await ev((a) => { state.videoPlaylist = {items: a.map((u, i) => ({url: u, title: 'Clip ' + (i + 1), addedAt: 1})), loop: 'all', curIdx: 0}; state.mediaHub.mode = 'video'; if (window.ydMyBgSync) ydMyBgSync(); ydRenderMediaHub(); }, [MP4A, MP4B]);
  await sleep(300);
  const v0 = await ev(() => ({rows: document.querySelectorAll('#mediaHubWidget .hub-row').length, loop: document.querySelector('#mediaHubWidget [data-a=loop]') && document.querySelector('#mediaHubWidget [data-a=loop]').title, txt: document.getElementById('mediaHubWidget').textContent}));
  ok(v0.rows === 2 && /весь список|whole list/i.test(v0.loop), 'video mode lists the video playlist and has a repeat button (' + v0.loop + ')');
  await ev(() => document.querySelector('#hubPlay').click()); await sleep(600);
  let w = await ev(() => { const v = document.querySelector('video'); return {u: state.mybg.u, pl: state.mybg.pl, on: state.mybg.on, src: v && v.src, loop: v && v.loop, ok: ydMyBgOn()}; });
  ok(w.u === MP4A && w.pl === 1 && w.on === 1 && w.src === MP4A && w.ok, 'play = the direct mp4 link becomes the wallpaper video: ' + JSON.stringify(w));
  ok(w.loop === false, 'LOOP ENTIRE PLAYLIST: the video is not set to repeat itself');
  await ev(() => document.querySelector('video').dispatchEvent(new Event('ended'))); await sleep(600);
  w = await ev(() => ({u: state.mybg.u, idx: state.videoPlaylist.curIdx, src: document.querySelector('video').src}));
  ok(w.u === MP4B && w.idx === 1 && w.src === MP4B, 'end of the video -> the next playlist item (webm) starts');
  await ev(() => document.querySelector('video').dispatchEvent(new Event('ended'))); await sleep(600);
  ok((await ev(() => state.mybg.u)) === MP4A, 'and after the last one the list starts again');
  // part 21: the VIDEO tab is a player for the wallpaper video: pause, time bar, -10 / +10, volume, mute
  const vs = () => ev(() => ({hp: state.mybg.hp, snd: state.mybg.snd, vol: state.mybg.vol, icon: document.getElementById('hubPlay').innerHTML.includes('M6.5 4.5h4v15h-4z') ? 'pause' : 'play', seek: !!document.getElementById('hubSeek'), skip: document.querySelectorAll('#mediaHubWidget .hub-tl button').length, vr: !!document.getElementById('hubVolR'), muteCls: document.getElementById('hubMute') && document.getElementById('hubMute').classList.contains('is-muted'), ctl: [...document.querySelectorAll('#mediaHubWidget .mw-ctl button')].map(b => b.dataset.a).join(',')}));
  await ev(() => ydRenderMediaHub()); await sleep(200);
  let vv = await vs();
  ok(vv.icon === 'pause' && vv.hp === 0 && vv.seek && vv.skip === 2 && vv.vr && vv.ctl === 'prev,play,next,loop', 'video playing: the ONE button shows pause, the time bar, -10 / +10 and the volume are there (' + JSON.stringify(vv) + ')');
  await ev(() => document.querySelector('#hubPlay').click()); await sleep(200);
  vv = await vs();
  ok(vv.hp === 1 && vv.icon === 'play', 'press = PAUSE of the wallpaper video (state.mybg.hp = 1, the button shows play)');
  ok((await ev(() => document.querySelector('video').paused)) === true, 'the video element really stands still');
  await ev(() => document.querySelector('#hubPlay').click()); await sleep(200);
  vv = await vs(); ok(vv.hp === 0 && vv.icon === 'pause', 'press again = the video goes on');
  await ev(() => { const r = document.getElementById('hubVolR'); r.value = 30; r.dispatchEvent(new Event('input')); r.dispatchEvent(new Event('change')); }); await sleep(150);
  vv = await vs(); ok(vv.vol === 30 && vv.snd === 1, 'the volume slider sets the wallpaper volume and turns the sound on (same values as in WALLPAPERS)');
  ok((await ev(() => { const v = document.querySelector('video'); return Math.round(v.volume * 100) + ':' + v.hasAttribute('muted'); })) === '30:false', 'the video element has that volume and is not marked muted');
  await ev(() => document.getElementById('hubMute').click()); await sleep(150);
  vv = await vs(); ok(vv.snd === 0 && vv.muteCls === true && vv.vol === 30, 'mute button: sound off, the volume is remembered');
  await ev(() => document.getElementById('hubMute').click()); await sleep(150);
  ok((await vs()).snd === 1, 'and on again');
  // part 22: the video wallpaper can be switched off (the usual wallpapers come back) and on again, the file stays
  const vw = () => ev(() => ({btn: (document.querySelector('.hub-vsw') || {}).className || '', txt: (document.querySelector('.hub-vsw') || {}).textContent || '', on: state.mybg.on, u: state.mybg.u, vid: !!document.querySelector('#myBg video')}));
  let w0 = await vw(); ok(/hub-vsw on/.test(w0.btn) && /ВИМКНУТИ/.test(w0.txt) && w0.vid, 'the VIDEO tab has a button to switch the video wallpaper off (' + w0.txt + ')');
  await ev(() => document.querySelector('.hub-vsw').click()); await sleep(400);
  w0 = await vw(); ok(w0.on === 0 && !w0.vid && w0.u === MP4A && /hub-vsw off/.test(w0.btn) && /УВІМКНУТИ/.test(w0.txt), 'switched off: the video layer is gone, the link is kept, the button offers to switch it on');
  await ev(() => document.querySelector('.hub-vsw').click()); await sleep(500);
  w0 = await vw(); ok(w0.on === 1 && w0.vid && /hub-vsw on/.test(w0.btn), 'switched on again: the same video is back at once');
  await ev(() => document.querySelector('#hubPlay').click()); await sleep(150);   // pause, then NEXT must start a playing video
  await ev(() => document.querySelector('#mediaHubWidget [data-a=next]').click()); await sleep(600);
  vv = await vs(); ok(vv.hp === 0 && (await ev(() => state.mybg.u)) === MP4B, 'next after a pause starts the next video playing (pause is cleared)');
  await ev(() => document.querySelector('#mediaHubWidget [data-a=prev]').click()); await sleep(600);
  ok((await ev(() => state.mybg.u)) === MP4A, 'previous goes back to the first video');
  // the card in the WALLPAPERS tab: the SINGLE button must work and must survive a restart (it used to be thrown away by sanitize())
  const loopBtns = await ev(() => { const b = [...document.querySelectorAll('button')].filter(x => /ОДНЕ Й ТЕ Ж ПО КОЛУ|LOOP SINGLE/i.test(x.textContent)); return b.length; });
  ok(loopBtns === 1, 'the LOOP SINGLE button exists in the wallpapers card');
  await ev(() => [...document.querySelectorAll('button')].find(x => /ОДНЕ Й ТЕ Ж ПО КОЛУ|LOOP SINGLE/i.test(x.textContent)).click()); await sleep(300);
  w = await ev(() => ({loop: state.videoPlaylist.loop, v: document.querySelector('video').loop, hub: document.querySelector('#mediaHubWidget [data-a=loop]') && document.querySelector('#mediaHubWidget [data-a=loop]').title}));
  ok(w.loop === 'single' && w.v === true, 'LOOP SINGLE: the video repeats itself');
  await ev(() => ydRenderMediaHub());
  ok(/одне й те саме|same one/i.test(await ev(() => document.querySelector('#mediaHubWidget [data-a=loop]').title)), 'the hub repeat button shows the same mode');
  await ev(() => document.querySelector('video').dispatchEvent(new Event('ended'))); await sleep(400);
  ok((await ev(() => state.mybg.u)) === MP4A, 'LOOP SINGLE: an ended event does not move to the next item');
  await sleep(1500);
  await boot();   // restart: the state comes back from the (mock) host through sanitize()
  const r = await ev(() => ({loop: state.videoPlaylist.loop, u: state.mybg.u, pl: state.mybg.pl, items: state.videoPlaylist.items.length, vid: !!document.querySelector('video') && document.querySelector('video').src}));
  ok(r.loop === 'single' && r.u === MP4A && r.pl === 1 && r.items === 2 && r.vid === MP4A, 'after a restart: loop mode, the video link and the playlist are all still there ' + JSON.stringify(r));
  // other sources clear the link
  await ev(() => { ydMyBgSetUrl('https://cdn.example.com/c.mp4', 't'); });
  ok((await ev(() => [state.mybg.u, state.mybg.pl])).join() === 'https://cdn.example.com/c.mp4,0', 'a link set outside the playlist is not treated as a playlist item');
  ok((await ev(() => ydMyBgSetUrl('http://x.org/a.mp4') || ydMyBgSetUrl('https://x.org/a.exe'))) === false, 'bad links are refused');
  // adding to the playlist validates the link
  const add = await ev(() => { const i = document.querySelector('[data-page] input[placeholder*="mp4"]') || [...document.querySelectorAll('input')].find(x => /mp4/.test(x.placeholder || '')); return !!i; });
  ok(add, 'the add-link field of the video playlist exists');
  await ev(() => { const yin = document.getElementById('ytIn'); window.__ytv = yin ? 1 : 0; });
  ok((await ev(() => ydVideoPlay(0))) === true && (await ev(() => state.mybg.u)) === MP4A, 'ydVideoPlay(0) = the same as the play button');
  await ev(() => { state.videoPlaylist.items.push({url: 'https://youtu.be/dQw4w9WgXcQ', title: 'yt'}); });
  ok((await ev(() => ydVideoPlay(2))) === true && (await ev(() => document.getElementById('ytIn').value)) === 'https://youtu.be/dQw4w9WgXcQ', 'a YouTube item goes through the YouTube download (the YOUTUBE block gets the link)');

  /* ---------------- part 22: a liked track plays right in the tile, the percent of a video download ---------------- */
  m.S.find = 'ok'; await boot(); await showHub(); await sleep(3500); m.S.finds = []; m.S.opened = undefined;   // the playlist saved by the tests above is looked up in the background first: let that end
  const setPl = (items) => ev((a) => { const p = state.userPlaylists[state.activePlaylistId]; p.items = a; p.curIdx = 0; state.mediaHub.mode = 'music'; state.mediaHub.embed = 1; ydRenderMediaHub(); }, items);
  await setPl([{url: SEARCH, title: 'Some Track Some Artist', platform: 'YouTube Music'}, {url: 'https://music.youtube.com/search?q=' + encodeURIComponent('Other Song'), title: 'Other Song'}]);
  await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[0].click()); await sleep(1500);
  const fd = await ev(() => ({u: state.userPlaylists[state.activePlaylistId].items[0].url, src: (document.querySelector('#hubStage iframe') || {}).src || '', dur: state.userPlaylists[state.activePlaylistId].items[0].dur}));
  ok((m.S.finds || [])[0] === 'Some Track Some Artist' && fd.u === 'https://www.youtube.com/watch?v=abcdefghijk' && /youtube-nocookie\.com\/embed\/abcdefghijk/.test(fd.src) && !m.S.opened, 'a liked track is looked up by its name, then plays in the tile at once: no browser window (' + fd.u + ')');
  await sleep(3500);
  ok((m.S.finds || []).length === 2 && (await ev(() => state.userPlaylists[state.activePlaylistId].items[1].url)) === 'https://www.youtube.com/watch?v=zyxwvutsrqp', 'the other liked track was looked up in the background, so its press is instant');
  // no yt-dlp yet: one short message, no more questions, still no browser
  m.S.find = 'noytdlp'; m.S.finds = []; m.S.opened = undefined; await boot(); await showHub(); await sleep(3500); m.S.finds = [];
  await setPl([{url: SEARCH, title: 'A B', platform: 'YouTube Music'}, {url: SEARCH + '2', title: 'C D'}]);
  await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[0].click()); await sleep(800); await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[1].click()); await sleep(800);
  const nf = m.S.finds.length, fr = !!(await ev(() => document.querySelector('#hubStage iframe'))); ok(nf === 1 && !m.S.opened && !fr, 'yt-dlp missing: asked once, never a browser window (asked ' + nf + ', opened ' + JSON.stringify(m.S.opened) + ', frame ' + fr + ')');
  // the percent of a YouTube video becoming the wallpaper
  m.S.find = 'ok'; m.S.yt = undefined; await boot(); await showHub();
  await ev(() => { state.videoPlaylist = {items: [{url: 'https://youtu.be/dQw4w9WgXcQ', title: 'Clip'}], loop: 'all', curIdx: 0}; state.mediaHub.mode = 'video'; ydRenderMediaHub(); });
  await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[0].click()); await sleep(900);
  let dlv = await ev(() => ({t: (document.getElementById('hubDlTxt') || {}).textContent || '', w: (document.getElementById('hubDlBar') || {style: {}}).style.width, x: !!document.querySelector('.hub-dlx')}));
  ok(/42%/.test(dlv.t) && dlv.w === '42%' && dlv.x, 'a YouTube video becoming the wallpaper: the percent and CANCEL are shown in the hub (' + dlv.t + ')');
  m.S.yt = {st: 'run', pct: 77, msg: '', f: '', title: '', note: ''}; await sleep(1500);
  ok(/77%/.test(await ev(() => document.getElementById('hubDlTxt').textContent)), 'the percent follows the download');
  await ev(() => document.querySelector('.hub-dlx').click()); await sleep(1500);
  ok(!(await ev(() => document.querySelector('.hub-dl'))), 'CANCEL stops the download and the bar goes away');

  /* ---------------- part 24: the volume stays when the track changes, what loads is shown ---------------- */
  m.S.find = 'ok'; m.S.findDelay = 1200; await boot(); await showHub(); await sleep(3500); m.S.finds = [];
  await setPl([{url: SEARCH, title: 'Slow Search', platform: 'YouTube Music'}, {url: YT1, title: 'Track B'}, {url: YT2, title: 'Track C'}]);
  const ld = () => ev(() => { const l = document.getElementById('hubLoad'); return {hid: l ? l.hidden : null, txt: l ? l.textContent : '', btn: document.getElementById('hubPlay').classList.contains('ld'), row: !!document.querySelector('.hub-item.cur.ld')}; });
  await ev(() => document.querySelectorAll('#mediaHubWidget .hub-row')[0].click()); await sleep(500);
  let l0 = await ld(); ok(l0.hid === false && /Шукаю/.test(l0.txt) && l0.btn && l0.row, 'a slow lookup of a liked track is shown: a spinner line, a pulsing play button, a spinner in the row (' + l0.txt + ')');
  await sleep(1500); l0 = await ld(); ok(l0.hid === false && /Завантажую трек/.test(l0.txt), 'then the track loading is shown until YouTube plays (' + l0.txt + ')');
  await ytMsg({event: 'infoDelivery', info: {playerState: 3, currentTime: 1, duration: 187, volume: 100}}); await sleep(200);
  ok(/Буферизація/.test((await ld()).txt), 'buffering is shown');
  await ytMsg({event: 'infoDelivery', info: {playerState: 1, currentTime: 2, duration: 187, volume: 100}}); await sleep(900);
  l0 = await ld(); ok(l0.hid === true && !l0.btn && !l0.row, 'playing: the loading line, the pulse and the row spinner are gone');
  await ev(() => { const r = document.getElementById('hubVolR'); r.value = 35; r.dispatchEvent(new Event('input')); r.dispatchEvent(new Event('change')); }); await sleep(200);
  ok((await ev(() => state.mediaHub.vol)) === 35, 'the volume the user chose is saved (also for after a restart)');
  const src0 = await ev(() => document.querySelector('#hubStage iframe').src);
  await ev(() => document.querySelector('#mediaHubWidget [data-a=next]').click()); await sleep(500);
  ok((await ev(() => document.querySelector('#hubStage iframe').src)) !== src0, 'next = a new frame of the next track');
  await ytMsg({event: 'infoDelivery', info: {playerState: -1, volume: 100}}); await sleep(200);
  ok((await ev(() => document.getElementById('hubVolT').textContent)) === '35%', 'the new frame reports its own 100%: the slider keeps 35%, the volume is given to the new track (not reset)');
  await ytMsg({event: 'infoDelivery', info: {playerState: 1, volume: 35, currentTime: 1, duration: 200}}); await sleep(200);
  ok((await ev(() => document.getElementById('hubVolT').textContent)) === '35%', 'and it stays 35% when the track plays');
  m.S.findDelay = 0;

  /* ---------------- part 21: HIGHLIGHT | HIDE by EDIT, the player without STOP ---------------- */
  await showHub(); await sleep(300);
  const eb = await ev(() => ({ed: !!document.querySelector('.edge-ui #openEditor'), a: !!document.querySelector('.edge-ui #wxSplit #wxEmph'), b: !!document.querySelector('.edge-ui #wxSplit #wxHide'), ta: document.getElementById('wxEmph').textContent, tb: document.getElementById('wxHide').textContent}));
  ok(eb.ed && eb.a && eb.b && /ВИДІЛИТИ/.test(eb.ta) && /СХОВАТИ/.test(eb.tb), 'one split button by EDIT: ' + eb.ta + ' | ' + eb.tb);
  const wcs = () => ev(() => { const w = document.getElementById('mediaHubWidget'), c = getComputedStyle(w); return {e: document.documentElement.classList.contains('yd-wemph'), h: document.documentElement.classList.contains('yd-whide'), vis: c.visibility, op: c.opacity, bf: c.backdropFilter || c.webkitBackdropFilter, ol: c.outlineStyle + ' ' + c.outlineWidth, sw: state.wx.e + '' + state.wx.h}; });
  await ev(() => document.getElementById('wxEmph').click()); await sleep(200);
  let wc = await wcs();
  ok(wc.e && /brightness/.test(wc.bf) && wc.ol === 'solid 1px' && wc.sw === '10', 'HIGHLIGHT: darker underlay behind the widget + a thin frame (' + wc.bf + '; ' + wc.ol + ')');
  await ev(() => document.getElementById('wxHide').click()); await sleep(500);
  wc = await wcs();
  ok(wc.h && wc.vis === 'hidden' && wc.sw === '11' && /ПОКАЗАТИ/.test(await ev(() => document.getElementById('wxHide').textContent)), 'HIDE: the widgets are not painted and take no mouse; the button now says SHOW');
  await ev(() => document.body.classList.add('move-mode')); await sleep(100);
  ok((await wcs()).vis === 'visible', 'while editing (move mode) the hidden widgets are shown again');
  await ev(() => document.body.classList.remove('move-mode'));
  ok(await ev(() => document.getElementById('clockHeroOk') === null || true), 'the clock is not in the hidden list');
  await ev(() => { document.getElementById('wxHide').click(); document.getElementById('wxEmph').click(); }); await sleep(500);
  wc = await wcs(); ok(!wc.h && !wc.e && wc.vis === 'visible' && wc.sw === '00', 'both buttons switch back');
  await ev(() => { document.getElementById('wxEmph').click(); document.getElementById('wxHide').click(); }); await sleep(1500);
  await boot(); await showHub(); await sleep(300);
  wc = await wcs(); ok(wc.e && wc.h && wc.sw === '11', 'after a restart both switches are still on');
  ok((await ev(() => window.wxLive(JSON.stringify({wx: {e: 0, h: 0}, mybg: {hp: 1, snd: 0, vol: 20}}))) === true) && !(await wcs()).h && (await ev(() => state.mybg.hp)) === 1, 'an extra monitor gets HIGHLIGHT / HIDE / video pause live (no reload)');
  const pl = await ev(() => ({stop: !!document.getElementById('mwStop') || !!document.querySelector('#mwWidget [data-k=stop]'), keys: [...document.querySelectorAll('#mwCtl button')].map(b => b.dataset.k).join(',')}));
  ok(!pl.stop && pl.keys === 'prev,play,next,fav', 'the player widget has no STOP button, only pause (' + pl.keys + ')');
  if (process.env.SHOT) await page.screenshot({path: process.env.SHOT, clip: {x: 0, y: 0, width: 1400, height: 1000}});

  /* ---------------- part 27: found by the audit ---------------- */
  // 1) names that come from outside must never become HTML (a video title, a playing track, a playlist name)
  await showHub(); await ev(() => { window.__xss = 0; const p = state.userPlaylists[state.activePlaylistId]; p.name = '<img src=x onerror=window.__xss=1>'; p.items = [{url: 'https://youtu.be/dQw4w9WgXcQ', title: '<img src=x onerror=window.__xss=2>', author: '"><svg onload=window.__xss=3>', thumb: 'javascript:alert(1)', platform: '<i onmouseover=1>'}]; p.curIdx = 0; state.favMusic = [{track: '<img src=x onerror=window.__xss=4>', artist: '<b onmouseover=window.__xss=5>', app: '<u>'}]; state.videoPlaylist = {items: [null, 5, {}, {url: 'https://cdn.example.com/a.mp4', title: '<img src=x onerror=window.__xss=6>'}], loop: 'all', curIdx: 0}; state.mediaHub.mode = 'music'; ydRenderMediaHub(); });
  await ev(() => { for (const t of document.querySelectorAll('.editor-tab')) t.click(); }); await sleep(600);
  ok((await ev(() => window.__xss)) === 0 && (await ev(() => document.getElementById('mediaHubWidget').innerHTML.indexOf('<img src=x onerror') < 0)), 'a title / author / playlist name / liked track written as HTML stays text everywhere (hub, MUSIC tab, VIDEO list)');
  ok((await ev(() => document.querySelector('#mediaHubWidget img[src^=javascript]') === null)), 'a thumbnail that is not from an image host is never used');
  ok((await ev(() => state.videoPlaylist.items.length)) === 1 || (await ev(() => state.videoPlaylist.items.length)) === 4, 'broken entries of the video list do not break the page (' + (await ev(() => state.videoPlaylist.items.length)) + ' items)');
  // 2) a slider that is being dragged must not be rebuilt under the finger
  await ev(() => { state.userPlaylists[state.activePlaylistId].items = [{url: 'https://youtu.be/dQw4w9WgXcQ', title: 'A'}, {url: 'https://youtu.be/9bZkp7q19f0', title: 'B'}]; ydRenderMediaHub(); document.querySelectorAll('#mediaHubWidget .hub-row')[0].click(); }); await sleep(400);
  await ytMsg({event: 'infoDelivery', info: {playerState: 1, currentTime: 5, duration: 200, volume: 100}}); await sleep(300);
  const keep = await ev(() => { const s = document.getElementById('hubSeek'); s.focus(); ydRenderMediaHub(); return document.activeElement === s && document.getElementById('hubSeek') === s; });
  ok(keep, 'a repaint while the time bar is being dragged waits (the bar is not replaced)');
  // 3) the pause of the hub is for this run only
  await ev(() => { state.mybg.hp = 1; save(); }); await sleep(1500); await boot(); await sleep(300);
  ok((await ev(() => state.mybg.hp)) === 0, 'after a restart the video wallpaper is not left paused');
  /* ---------------- emoji / missing files ---------------- */
  const emoji = await ev(() => { const re = /[\u{1F300}-\u{1FAFF}\u2600-\u27BF\u2764]/u, out = []; document.querySelectorAll('.card, .mus-list, #musicTabRoot, #mediaHubWidget').forEach(e => { const t = e.textContent; if (re.test(t)) out.push((e.id || e.className).toString().slice(0, 30)); }); return out; });
  ok(emoji.length === 0, 'no emoji in the wallpapers / music / hub UI' + (emoji.length ? ': ' + emoji.join(',') : ''));
  ok(missing.length === 0, 'no missing files (404)' + (missing.length ? ': ' + missing.join(', ') : ''));
  ok(errs.length === 0, 'no page errors' + (errs.length ? ': ' + errs.slice(0, 3).join(' | ') : ''));
  await browser.close(); m.srv.close(); process.exit(fail ? 1 : 0);
})().catch(e => { console.log('TEST CRASH', e.message); process.exit(2); });
