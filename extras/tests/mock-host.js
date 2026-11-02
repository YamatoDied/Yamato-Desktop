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
