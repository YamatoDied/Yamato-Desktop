// Run: node extras/tests/run-hub-test.js   (from the project root; plain Node, no browser)
// Release 1.4 part 19: Media Hub (embedded player, direct video links), the dead code that was removed, and the contract between the page and YamatoHost.cs.
// dotnet is not needed: the C# file is read as text (allowed music hosts, routes), and the host's /__music/open rules are replayed by extras/tests/mock-host.js.
const fs = require('fs'), path = require('path'), vm = require('vm'), http = require('http');
const root = path.join(__dirname, '..', '..'), rd = p => fs.readFileSync(path.join(root, p), 'utf8');
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };

// 1. embedFor(): which links get an embedded player (mediahub.js is run with a tiny fake page)
const ctx = {document: {readyState: 'complete', getElementById: () => null, addEventListener() {}, hidden: false}, setInterval() {}, setTimeout() {}, addEventListener() {}, location: {origin: 'http://127.0.0.1:5000'}, URL, console};
ctx.window = ctx; vm.createContext(ctx); vm.runInContext(rd('app/mediahub.js'), ctx);
const E = (u, o) => ctx.ydHubUtil.embedFor(u, o);
const yt = E('https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=RDx', 'http://127.0.0.1:5000');
ok(yt && yt.kind === 'yt' && /youtube-nocookie\.com\/embed\/dQw4w9WgXcQ\?/.test(yt.src) && /enablejsapi=1/.test(yt.src) && /origin=http%3A%2F%2F127\.0\.0\.1%3A5000/.test(yt.src), 'YouTube watch link -> embed with the video id, autoplay, JS API and origin');
ok(E('https://youtu.be/dQw4w9WgXcQ?t=5').src.includes('/embed/dQw4w9WgXcQ?'), 'youtu.be short link');
ok(E('https://music.youtube.com/watch?v=dQw4w9WgXcQ').kind === 'yt', 'YouTube Music link');
ok(E('https://www.youtube.com/shorts/dQw4w9WgXcQ').kind === 'yt', 'YouTube Shorts link');
ok(!/origin=/.test(E('https://youtu.be/dQw4w9WgXcQ', 'null').src), 'file:// page (origin "null") adds no origin parameter');
ok(E('https://www.youtube.com/watch?v=short') === null && E('https://www.youtube.com/results?search_query=x') === null, 'YouTube: bad id / search page -> no embed (opens in the browser instead)');
const sp = E('https://open.spotify.com/intl-uk/track/4uLU6hMCjMI75M1A2tKUQC?si=abc');
ok(sp && sp.kind === 'sp' && sp.src === 'https://open.spotify.com/embed/track/4uLU6hMCjMI75M1A2tKUQC?utm_source=generator' && sp.h === 152, 'Spotify track (with intl- prefix and ?si=) -> embed');
ok(E('https://open.spotify.com/playlist/37i9dQZF1DXcBWIGoYBM5M').kind === 'sp' && E('https://open.spotify.com/album/1DFixLWuPkv3KT3TnV35m3').kind === 'sp', 'Spotify playlist / album');
ok(E('https://open.spotify.com/track/short') === null && E('https://open.spotify.com/user/abc') === null, 'Spotify: bad id / unsupported type -> no embed');
const sc = E('https://soundcloud.com/artist/track-name');
ok(sc && sc.kind === 'sc' && sc.src.startsWith('https://w.soundcloud.com/player/?url=https%3A%2F%2Fsoundcloud.com%2Fartist%2Ftrack-name&auto_play=true'), 'SoundCloud -> widget player');
['http://www.youtube.com/watch?v=dQw4w9WgXcQ', 'https://evil.com/watch?v=dQw4w9WgXcQ', 'https://youtube.com.evil.com/watch?v=dQw4w9WgXcQ', 'https://user:pw@www.youtube.com/watch?v=dQw4w9WgXcQ',
 'javascript:alert(1)', 'https://deezer.com/track/1', 'not a url', ''].forEach(u => ok(E(u) === null, 'no embed for: ' + (u || '(empty)')));

// 2. direct video links (mybg.js ydVideoUrl) and the same rule inside sanitize() in script.js must stay identical
const my = rd('app/mybg.js'), sj = rd('app/script.js');
const vl = my.match(/window\.ydVideoUrl = u => \{.*\};/)[0];
const vctx = {window: {}}; vm.createContext(vctx); vm.runInContext(vl, vctx); const V = vctx.window.ydVideoUrl;
const rx = src => src.match(/\/\^https:[^\n]*?\(mp4\|m4v\|webm\|ogv\)[^\n]*?\/i/)[0];
ok(rx(vl) === rx(sj), 'mybg.js ydVideoUrl and script.js sanitize() use the same link rule');
ok(V('https://cdn.example.com/a/b.mp4') && V(' https://x.org/clip.webm?token=1&x=2 ') === 'https://x.org/clip.webm?token=1&x=2' && V('https://x.org/v.M4V') && V('https://x.org/v.ogv'), 'direct links: mp4 / webm (with query) / m4v / ogv accepted');
['http://x.org/a.mp4', 'https://x.org/a.mp4.exe', 'https://x.org/a.mkv', 'https://x.org/', 'https://x.org/a.mp4#evil', 'https://u:p@x.org/a.mp4', 'https://x.org/a b.mp4', 'file:///C:/a.mp4', 'https://youtu.be/dQw4w9WgXcQ', 'https://x.org/' + 'a'.repeat(2000) + '.mp4']
  .forEach(u => ok(V(u) === '', 'rejected as a video link: ' + u.slice(0, 50)));
const okU = sj.match(/const okU = (.*?);   \/\/ Release/)[1];
const sanU = u => new Function('m', 'return ' + okU)({u});
ok(sanU('https://x.org/a.mp4') && !sanU('http://x.org/a.mp4') && !sanU(42), 'sanitize(): state.mybg.u survives a restart only when it is a valid https video link');
ok(/\bu: \(okU && !okW\) \? m\.u : ''/.test(sj) && /f: \(ok && !okW && !okU\) \? m\.f : ''/.test(sj), 'sanitize(): a link and a stored file / Wallpaper Engine wallpaper never both stay active');
['f: j.f, u: \'\'', 'on: 0, pl: 0, f: \'\', u: \'\''].forEach(k => ok(my.includes(k), 'mybg.js clears the link when another source is chosen: ' + k));
ok(rd('app/weimport.js').includes("f: '', u: '', pl: 0, w: it.id"), 'weimport.js clears the link when a Wallpaper Engine wallpaper is chosen');

// 3. dead code is really gone, and every script of index.html exists (and every app/*.js is used)
ok(!/mwLayEditor/.test(rd('app/widgets2.js')), 'widgets2.js: mwLayEditor removed');
ok(!/linkPlaylist/.test(my), 'mybg.js: old linkPlaylist key removed');
ok(!fs.existsSync(path.join(root, 'app/kid-fx.js')), 'kid-fx.js removed');
const html = rd('app/index.html'), used = [...html.matchAll(/<script[^>]*\ssrc="([^"?]+)/g)].map(m => m[1]);
used.forEach(f => { if (!fs.existsSync(path.join(root, 'app', f))) ok(false, 'index.html loads a missing file: ' + f); });
const orphans = fs.readdirSync(path.join(root, 'app')).filter(f => f.endsWith('.js') && !used.includes(f) && !new RegExp(f.replace('.', '\\.')).test(html + rd('YamatoHost.cs')));
ok(orphans.length === 0, 'every app/*.js is loaded by index.html' + (orphans.length ? ' (not loaded: ' + orphans.join(', ') + ')' : ''));
ok(used.indexOf('mybg.js') < used.indexOf('mediahub.js'), 'mybg.js loads before mediahub.js');

// 3b. icons: every ydIco('name') used in the app exists in icons.js; no emoji in the wallpaper / music / hub code; the loop value the card writes is allowed by sanitize()
const icoSrc = rd('app/icons.js'), icoNames = [...icoSrc.matchAll(/^\s{4}(\w+): '/gm)].map(x => x[1]);
const usedIco = new Set(); fs.readdirSync(path.join(root, 'app')).filter(f => f.endsWith('.js')).forEach(f => [...rd('app/' + f).matchAll(/ydIco\('(\w+)'\)/g)].forEach(x => usedIco.add(x[1])));
[...usedIco].forEach(n => { if (!icoNames.includes(n)) ok(false, "ydIco('" + n + "') is used but icons.js has no such icon"); });
ok(![...usedIco].some(n => !icoNames.includes(n)) && usedIco.size >= 10, 'every ydIco() name used in the app exists in icons.js (' + usedIco.size + ' used)');
ok(used.indexOf('icons.js') >= 0 && used.indexOf('icons.js') < used.indexOf('mybg.js') && used.indexOf('icons.js') < used.indexOf('musictab.js'), 'icons.js loads before mybg.js and musictab.js');
const EMO = /[\u{1F300}-\u{1FAFF}\u2600-\u27BF\u2764\uFE0F]/u;
['app/mybg.js', 'app/musictab.js', 'app/mediahub.js'].forEach(f => ok(!rd(f).split('\n').some((l, i) => EMO.test(l) && !/^\s*(\*|\/\*|\/\/)/.test(l) && i > 5), 'no emoji in ' + f));
ok(/s\.videoPlaylist\.loop === 'one'\) s\.videoPlaylist\.loop = 'single'/.test(sj) && /\['all', 'single'\]\.includes\(s\.videoPlaylist\.loop\)/.test(sj) && /state\.videoPlaylist\.loop = 'single'/.test(my), "sanitize() accepts the 'single' loop value that the card writes (it used to throw it away)");
ok(/yin\.id = 'ytIn'/.test(my) && /ygo\.id = 'ytGo'/.test(my), 'the YouTube block has the ids ydVideoPlay() looks for');

// 4. YamatoHost.cs as text: the routes the Media Hub calls and the music-host allowlist
const cs = rd('YamatoHost.cs'), hostList = (cs.match(/static bool MusicAllowedUrl[\s\S]*?string\[\] ok = new string\[\] \{([^}]*)\}/) || [, ''])[1].match(/"[^"]+"/g) || [];
const hosts = hostList.map(x => x.slice(1, -1));
ok(['youtube.com', 'youtu.be', 'spotify.com', 'soundcloud.com'].every(d => hosts.includes(d)), 'host: YouTube, Spotify and SoundCloud are in the allowed music hosts (' + hosts.join(', ') + ')');
const route = cs.slice(cs.indexOf('path == "/__music/open"'), cs.indexOf('path == "/__update/open"'));
ok(/if \(!post\) \{ SendText\(r, 405/.test(route) && /MusicAllowedUrl\(mu\)\) \{ SendText\(r, 400/.test(route), 'host: /__music/open is POST only and checks the allowlist');
ok(/path == "\/__yt\/start"/.test(cs) && /path == "\/__yt\/status"/.test(cs), 'host: /__yt/start and /__yt/status exist');
ok(/Uri\.UriSchemeHttps/.test(cs.slice(cs.indexOf('static bool MusicAllowedUrl'), cs.indexOf('static bool UpdAllowedUrl'))), 'host: only https music links');

// 5. the page <-> host contract against the mock host (real HTTP; the mock repeats the rules of YamatoHost.cs and reads the allowlist from it)
(async () => {
  const mock = require('./mock-host'), m = await mock.start({musicHosts: hosts});
  const call = (p, method, hdr, body) => new Promise(r => { const u = new URL(p, m.url), q = http.request({host: u.hostname, port: u.port, path: u.pathname, method, headers: Object.assign({}, hdr, body ? {'Content-Length': Buffer.byteLength(body)} : {})}, res => { res.resume(); res.on('end', () => r(res.statusCode)); }); q.end(body); });
  const X = {'X-YD': '1'}, J = u => JSON.stringify({url: u});
  ok(await call('/__music/open', 'POST', {}, J('https://youtu.be/dQw4w9WgXcQ')) === 403, 'mock host: no X-YD header -> 403 (the page must always send it)');
  ok(await call('/__music/open', 'GET', X) === 405, 'mock host: GET -> 405');
  ok(await call('/__music/open', 'POST', X, J('http://youtu.be/dQw4w9WgXcQ')) === 400, 'mock host: http link -> 400');
  ok(await call('/__music/open', 'POST', X, J('https://evil.com/x')) === 400 && await call('/__music/open', 'POST', X, J('https://notyoutube.com/x')) === 400, 'mock host: other sites -> 400');
  ok(await call('/__music/open', 'POST', X, J('https://open.spotify.com/track/4uLU6hMCjMI75M1A2tKUQC')) === 200 && await call('/__music/open', 'POST', X, J('https://soundcloud.com/a/b')) === 200, 'mock host: Spotify / SoundCloud links -> 200');
  ok(m.S.opened.length === 2 && m.S.bad.length === 1, 'mock host: only the two good links were opened, one forbidden call recorded');
  m.srv.close(); process.exit(fail ? 1 : 0);
})();
