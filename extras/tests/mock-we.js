/* mock-we.js - Release 1.4 part 5: a mock of the Wallpaper Engine part of YamatoHost (WeLib) for browser tests.
   It repeats what the C# does: /__we/* needs X-YD, ids and paths are checked, only listed file types are copied / served, /we/<id>/<file> sends
   "Content-Security-Policy: sandbox allow-scripts" + Access-Control-Allow-Origin: * for the wallpaper's own files and puts /weshim.js into every html page.
   The C# itself is NOT run here (no compiler in the test machine): this checks the page, the shim and the contract, not the exe. */
'use strict';
const http = require('http'), fs = require('fs'), path = require('path'), crypto = require('crypto');
const APP = path.join(__dirname, '..', '..', 'app');
const MIME = {'.html': 'text/html; charset=utf-8', '.htm': 'text/html; charset=utf-8', '.js': 'application/javascript; charset=utf-8', '.mjs': 'application/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.json': 'application/json; charset=utf-8', '.txt': 'text/plain; charset=utf-8', '.svg': 'image/svg+xml', '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.gif': 'image/gif', '.webp': 'image/webp', '.bmp': 'image/bmp', '.ico': 'image/x-icon', '.mp4': 'video/mp4', '.m4v': 'video/mp4', '.webm': 'video/webm', '.ogv': 'video/ogg', '.mov': 'video/quicktime', '.mp3': 'audio/mpeg', '.wav': 'audio/wav', '.woff2': 'font/woff2'};
const wmime = f => MIME[path.extname(f).toLowerCase()] || null;
const idOk = s => typeof s === 'string' && /^w[0-9a-f]{12}$/.test(s);
function relOk(rel) {
  if (!rel || rel.length > 200) return false; const seg = rel.split('/'); if (seg.length > 12) return false;
  return seg.every(s => s && s.length <= 100 && s !== '.' && s !== '..' && !/[\\:*?"<>|\u0000-\u001f]/.test(s) && !/[. ]$/.test(s) && !/^(con|prn|aux|nul|com\d|lpt\d)$/i.test(s.split('.')[0]));
}
const keyOf = dir => 'w' + crypto.createHash('sha1').update(dir.toLowerCase()).digest('hex').slice(0, 12);
function walkAll(root, rel, out, depth) {
  if (depth > 8 || out.length > 6000) return; const cur = rel ? path.join(root, rel) : root;
  for (const e of fs.readdirSync(cur, {withFileTypes: true})) { const r = rel ? rel + '/' + e.name : e.name; if (e.isDirectory()) walkAll(root, r, out, depth + 1); else out.push(r); }
}
function start(opt) {
  opt = opt || {}; const lib = opt.lib, dataDir = fs.mkdtempSync(path.join(require('os').tmpdir(), 'yd-we-')), weDir = path.join(dataDir, 'we');
  const S = {known: {}, job: {st: 'idle', n: 0, of: 0, bytes: 0, id: '', msg: ''}, log: [], bad: [], dataDir, weDir, up: {}, state: opt.state || null};
  const send = (res, code, mime, buf, h) => { res.writeHead(code, Object.assign({'Content-Type': mime, 'Cache-Control': 'no-store', 'Content-Length': Buffer.byteLength(buf)}, h || {})); res.end(buf); };
  const srv = http.createServer((req, res) => {
    const u = new URL(req.url, 'http://127.0.0.1'), p = u.pathname, host = req.headers.host || '';
    const local = host.startsWith('127.0.0.1:') || host.startsWith('localhost:');
    if (p.startsWith('/__')) {
      if (!local || req.headers['x-yd'] !== '1') { S.bad.push(p); return send(res, 403, 'text/plain', 'forbidden'); }
      if (p === '/__state') { if (req.method === 'POST') { const c = []; req.on('data', d => c.push(d)); req.on('end', () => { S.state = Buffer.concat(c).toString(); send(res, 200, 'text/plain', 'ok'); }); return; } return S.state ? send(res, 200, 'application/json', S.state) : send(res, 404, 'text/plain', 'no'); }
      if (p === '/__media') return send(res, 200, 'application/json', JSON.stringify({ok: false}));
      if (!p.startsWith('/__we/')) return send(res, 404, 'text/plain', 'no');
      if (p === '/__we/scan') {
        const items = []; S.known = {};
        if (lib && fs.existsSync(lib)) for (const d of fs.readdirSync(lib)) { const dir = path.join(lib, d), pj = path.join(dir, 'project.json'); if (!fs.existsSync(pj) || fs.statSync(pj).size > 65536) continue; const k = keyOf(dir); S.known[k] = dir; items.push({k, s: 'workshop', d, j: fs.readFileSync(pj, 'utf8').trim()}); }
        return send(res, 200, 'application/json', JSON.stringify({ok: true, libs: 1, items}));
      }
      if (p === '/__we/list') {
        const items = []; if (fs.existsSync(weDir)) for (const d of fs.readdirSync(weDir)) { if (!idOk(d)) continue; const pj = path.join(weDir, d, 'project.json'); if (fs.existsSync(pj)) items.push({id: d, j: fs.readFileSync(pj, 'utf8').trim()}); }
        return send(res, 200, 'application/json', JSON.stringify({ok: true, items}));
      }
      if (p === '/__we/job') return send(res, 200, 'application/json', JSON.stringify(S.job));
      if (p === '/__we/thumb') {
        const k = u.searchParams.get('k'), id = u.searchParams.get('id'), name = u.searchParams.get('p'); let dir = null;
        if (k && idOk(k)) dir = S.known[k]; else if (id && idOk(id)) dir = path.join(weDir, id);
        const m = name && relOk(name) ? wmime(name) : null; const f = dir && m && m.startsWith('image/') ? path.join(dir, name) : null;
        if (!f || !fs.existsSync(f) || fs.statSync(f).size > 12582912) return send(res, 404, 'text/plain', 'none'); return send(res, 200, m, fs.readFileSync(f));
      }
      if (req.method !== 'POST') return send(res, 405, 'text/plain', 'post only');
      if (p === '/__we/import') {
        const k = u.searchParams.get('k') || '', t = u.searchParams.get('t') || '', f = u.searchParams.get('f') || '', pv = u.searchParams.get('p') || '';
        if (!/^(video|web|scene|application|other)$/.test(t)) return send(res, 400, 'text/plain', 'bad type');
        if (!idOk(k) || !S.known[k]) return send(res, 200, 'application/json', '{"ok":false,"err":"unknown"}');
        if (S.job.st === 'run') return send(res, 200, 'application/json', '{"ok":false,"err":"busy"}');
        if ((f && !relOk(f)) || (pv && !relOk(pv))) return send(res, 200, 'application/json', '{"ok":false,"err":"file"}');
        const src = S.known[k], dest = path.join(weDir, k); S.job = {st: 'run', n: 0, of: 0, bytes: 0, id: k, msg: ''};
        setTimeout(() => {   // the real host copies on a thread: the page has to poll /__we/job
          try {
            let want = ['project.json']; if (pv) want.push(pv); if (t === 'web') walkAll(src, '', want, 0); else if (t === 'video' && f) want.push(f);
            const files = []; const seen = new Set(); let total = 0;
            for (const r of want) { if (seen.has(r.toLowerCase()) || !relOk(r) || !wmime(r)) continue; seen.add(r.toLowerCase()); const sp = path.join(src, r); if (!fs.existsSync(sp)) continue; total += fs.statSync(sp).size; files.push(r); }
            S.job.of = files.length; fs.rmSync(dest, {recursive: true, force: true}); fs.mkdirSync(dest, {recursive: true});
            for (const r of files) { const dp = path.join(dest, r); fs.mkdirSync(path.dirname(dp), {recursive: true}); fs.copyFileSync(path.join(src, r), dp); S.job.n++; S.job.bytes += fs.statSync(dp).size; }
            S.job.st = 'done';
          } catch (e) { S.job.st = 'err'; S.job.msg = e.message; }
        }, 150);
        return send(res, 200, 'application/json', '{"ok":true}');
      }
      if (p === '/__we/up') {
        const id = u.searchParams.get('id'), rel = u.searchParams.get('p'); const chunks = [];
        req.on('data', d => chunks.push(d)); req.on('end', () => {
          if (!idOk(id) || !relOk(rel) || !wmime(rel)) { S.bad.push('up:' + rel); return send(res, 400, 'text/plain', 'bad'); }
          const dp = path.join(weDir, id, rel); if (!path.resolve(dp).startsWith(path.resolve(path.join(weDir, id)) + path.sep)) return send(res, 400, 'text/plain', 'bad');
          fs.mkdirSync(path.dirname(dp), {recursive: true}); fs.writeFileSync(dp, Buffer.concat(chunks)); S.up[id] = (S.up[id] || 0) + 1; send(res, 200, 'text/plain', 'ok');
        }); return;
      }
      if (p === '/__we/del') { const id = u.searchParams.get('id'); if (!idOk(id)) return send(res, 400, 'text/plain', 'ok'); fs.rmSync(path.join(weDir, id), {recursive: true, force: true}); return send(res, 200, 'text/plain', 'ok'); }
      return send(res, 404, 'text/plain', 'no');
    }
    if (p.startsWith('/we/')) {
      const raw = p.slice(4), sl = raw.indexOf('/'); if (sl < 0 || !local) return send(res, 404, 'text/plain', 'not found');
      const id = raw.slice(0, sl); let rel; try { rel = decodeURIComponent(raw.slice(sl + 1)); } catch (_) { return send(res, 404, 'text/plain', 'nf'); }
      const m = relOk(rel) ? wmime(rel) : null; if (!idOk(id) || !m) { S.bad.push('serve:' + p); return send(res, 404, 'text/plain', 'not found'); }
      const f = path.join(weDir, id, rel); if (!fs.existsSync(f) || !fs.statSync(f).isFile()) return send(res, 404, 'text/plain', 'not found');
      const h = {'Access-Control-Allow-Origin': '*', 'X-Content-Type-Options': 'nosniff'};
      if (m.startsWith('text/html')) { let t = fs.readFileSync(f, 'utf8'); const tag = '<script src="/weshim.js"></script>'; const mm = /<head[^>]*>/i.exec(t); t = mm ? t.slice(0, mm.index + mm[0].length) + tag + t.slice(mm.index + mm[0].length) : tag + t; h['Content-Security-Policy'] = 'sandbox allow-scripts'; return send(res, 200, m, t, h); }
      const size = fs.statSync(f).size, rg = req.headers.range; let from = 0, to = size - 1, code = 200;
      if (rg) { const mt = /^bytes=(\d*)-(\d*)$/.exec(rg); if (mt) { if (mt[1]) { from = +mt[1]; if (mt[2]) to = Math.min(size - 1, +mt[2]); } else if (mt[2]) from = Math.max(0, size - +mt[2]); if (from > to || from >= size) { res.writeHead(416, {'Content-Range': 'bytes */' + size}); return res.end(); } code = 206; h['Content-Range'] = 'bytes ' + from + '-' + to + '/' + size; } }
      res.writeHead(code, Object.assign({'Content-Type': m, 'Accept-Ranges': 'bytes', 'Content-Length': to - from + 1}, h)); return fs.createReadStream(f, {start: from, end: to}).pipe(res);
    }
    const f = path.join(APP, p === '/' ? 'index.html' : decodeURIComponent(p));
    if (!f.startsWith(APP) || !fs.existsSync(f) || fs.statSync(f).isDirectory()) { res.writeHead(404); return res.end('nf'); }
    res.writeHead(200, {'Content-Type': MIME[path.extname(f)] || 'application/octet-stream', 'Cache-Control': 'no-store'}); fs.createReadStream(f).pipe(res);
  });
  return new Promise(r => srv.listen(0, '127.0.0.1', () => r({srv, S, url: 'http://127.0.0.1:' + srv.address().port + '/', close: () => { srv.close(); try { fs.rmSync(dataDir, {recursive: true, force: true}); } catch (_) {} }})));
}
module.exports = {start};
