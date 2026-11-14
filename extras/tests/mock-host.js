/* Mock of YamatoHost for browser tests: static files of app/ on 127.0.0.1 + a few /__ endpoints.
   Real-host checks (X-YD header, local Host) are repeated here, so a test fails if the page forgets the header. */
'use strict';
const http = require('http'), fs = require('fs'), path = require('path');
const APP = path.join(__dirname, '..', '..', 'app');
const MIME = {'.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.png': 'image/png', '.svg': 'image/svg+xml', '.json': 'application/json'};
function start(opt) {
  opt = opt || {};
  const S = {state: opt.state || null, mixer: opt.mixer || {master: {v: 40, m: 0, pk: 12}, apps: [{n: 'chrome', v: 80, m: 0, pk: 30, c: 3}, {n: 'Spotify', v: 55, m: 0, pk: 0, c: 1}, {n: 'discord', v: 100, m: 1, pk: 0, c: 1}]},
    media: opt.media || {ok: true, t: 'Test Song', a: 'Test Artist', al: '', st: 4, app: 'SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify', pos: 10, len: 200, n: 1, an: 0, vol: 55, mute: 0, vp: 'spotify', sc: 'app'},
    posts: [], bad: []};
  const srv = http.createServer((req, res) => {
    const u = new URL(req.url, 'http://127.0.0.1'), p = u.pathname;
    if (p.startsWith('/__')) {
      const host = req.headers.host || '';
      if (!(host.startsWith('127.0.0.1:') || host.startsWith('localhost:')) || req.headers['x-yd'] !== '1') { S.bad.push(p); res.writeHead(403); return res.end('forbidden'); }
      let body = ''; req.on('data', d => body += d); req.on('end', () => {
        if (p === '/__state') { if (req.method === 'POST') { S.state = body; res.writeHead(200); return res.end('ok'); } if (S.state) { res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(S.state); } res.writeHead(404); return res.end('none'); }
        if (p === '/__mixer') {
          if (req.method === 'GET') { res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(JSON.stringify(Object.assign({ok: true}, S.mixer))); }
          const n = u.searchParams.get('n'), v = u.searchParams.get('v'), m = u.searchParams.get('m'); S.posts.push({n, v, m});
          const row = n === '*' ? S.mixer.master : S.mixer.apps.find(a => a.n === n); if (row) { if (v != null) { row.v = +v; if (m == null) row.m = 0; } if (m != null) row.m = m === '2' ? (row.m ? 0 : 1) : +m; }
          res.writeHead(200); return res.end('1');
        }
        if (p === '/__music/open') {   // Release 1.4 part 19: same rules as YamatoHost.cs (post only, https, allowed music services); the call is recorded in S.opened
          if (req.method !== 'POST') { res.writeHead(405); return res.end('post only'); }
          let u = ''; try { u = JSON.parse(body).url; } catch (_) {}
          const h = (() => { try { const x = new URL(u); return x.protocol === 'https:' ? x.hostname.toLowerCase() : ''; } catch (_) { return ''; } })();
          if (!h || String(u).length > 2000 || !(opt.musicHosts || []).some(d => h === d || h.endsWith('.' + d))) { res.writeHead(400); return res.end('bad url'); }
          S.opened = (S.opened || []).concat(u); res.writeHead(200); return res.end('ok');
        }
        if (p === '/__yt/find' && S.find) {   // part 22: a name -> a YouTube video id (S.find = 'ok' | 'noytdlp' | 'none'; unset = an old host without the route)
          if (req.method !== 'POST') { res.writeHead(405); return res.end('post only'); }
          let q = ''; try { q = JSON.parse(body).q; } catch (_) {}
          S.finds = (S.finds || []).concat(q); res.writeHead(200, {'Content-Type': 'application/json'});
          if (S.find === 'noytdlp') return res.end(JSON.stringify({ok: false, err: 'no-ytdlp'}));
          if (S.find === 'none') return res.end(JSON.stringify({ok: false, err: 'not-found'}));
          const ids = ['abcdefghijk', 'zyxwvutsrqp', 'ABCDEFGHIJK'], out = JSON.stringify({ok: true, id: ids[(S.finds.length - 1) % 3], dur: 187, author: 'Some Artist', title: 'x'});
          return S.findDelay ? setTimeout(() => res.end(out), S.findDelay) : res.end(out);   // findDelay: a slow search, to see the loading line
        }
        if (p === '/__yt/status') { res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(JSON.stringify(S.yt || {st: 'idle', pct: 0, msg: '', f: '', title: '', note: ''})); }
        if (p === '/__yt/start' && req.method === 'POST') { S.ytStarts = (S.ytStarts || []).concat(body); if (!S.yt || S.yt.st !== 'run') S.yt = {st: 'run', pct: 42, msg: '', f: '', title: '', note: ''}; res.writeHead(200, {'Content-Type': 'application/json'}); return res.end('{"ok":true}'); }
        if (p === '/__yt/cancel' && req.method === 'POST') { S.yt = {st: 'err', pct: 0, msg: 'cancelled', f: '', title: '', note: ''}; res.writeHead(200); return res.end('ok'); }
        if (p === '/__sysinfo') { S.sysCalls = (S.sysCalls || 0) + 1; res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(JSON.stringify({ok: true, cpu: 37, gpu: 12, ram: {pct: 55, usedGb: 8.8, totalGb: 16}, disk: {pct: 70, usedGb: 350, totalGb: 500, drive: 'C:'}, net: {down: 2048, up: 512}})); }
        if (p === '/__hwinfo') { res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(JSON.stringify({cpu: 'Test CPU 9000', gpu: 'Test GPU'})); }
        if (p === '/__sys/mouse' || p === '/__sys/brightness') {   // part 28: Workshop widgets (S.noSys = an old host without the routes)
          if (S.noSys) { res.writeHead(404); return res.end('no'); }
          const k = p === '/__sys/mouse' ? 'mouse' : 'bri'; S[k + 'Calls'] = (S[k + 'Calls'] || 0) + 1;
          if (req.method === 'POST') { let v = NaN; try { v = JSON.parse(body).v; } catch (_) {} const lim = k === 'mouse' ? [1, 20] : [0, 100]; if (!(v >= lim[0] && v <= lim[1])) { res.writeHead(200, {'Content-Type': 'application/json'}); return res.end('{"ok":false,"err":"range"}'); } S[k] = v; S[k + 'Sets'] = (S[k + 'Sets'] || []).concat(v); }
          res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(JSON.stringify({ok: true, v: S[k] == null ? (k === 'mouse' ? 10 : 60) : S[k]}));
        }
        if (p === '/__mediakey') { S.keys = (S.keys || []).concat(u.searchParams.get('k')); res.writeHead(200); return res.end('ok'); }
        if (p === '/__mediacmd') { S.cmds = (S.cmds || []).concat(u.searchParams.get('c') + ':' + u.searchParams.get('v')); res.writeHead(200); return res.end('ok'); }
        if (p === '/__media') { res.writeHead(200, {'Content-Type': 'application/json'}); return res.end(JSON.stringify(S.media)); }
        if (p === '/__mediaart') { res.writeHead(200); return res.end(''); }
        res.writeHead(404); res.end('no');
      }); return;
    }
    const f = path.join(APP, p === '/' ? 'index.html' : decodeURIComponent(p));
    if (!f.startsWith(APP) || !fs.existsSync(f) || fs.statSync(f).isDirectory()) { res.writeHead(404); return res.end('nf'); }
    res.writeHead(200, {'Content-Type': MIME[path.extname(f)] || 'application/octet-stream'}); fs.createReadStream(f).pipe(res);
  });
  return new Promise(r => srv.listen(0, '127.0.0.1', () => r({srv, S, url: 'http://127.0.0.1:' + srv.address().port + '/'})));
}
module.exports = {start};
