// Run: node extras/tests/run-host-routes-test.js   (no browser; Release 1.4 part 35)
// Why: in part 28 the handler for /__sys/mouse and /__sys/brightness was written INSIDE the block `if (path.StartsWith("/__yt/"))`, so on the real host it was unreachable (404)
// while the mock host in the browser tests answered it. This reads YamatoHost.cs and checks that every route is only inside blocks whose prefix really matches it.
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..'), cs = fs.readFileSync(path.join(root, 'YamatoHost.cs'), 'utf8');
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
// the stack of "if (path.StartsWith(\"X\"))" prefixes that enclose a position (strings / comments skipped when counting braces)
function enclosing(pos) {
  const st = []; let i = 0, line = '';
  while (i < pos) {
    const c = cs[i];
    if (cs.startsWith('//', i)) { while (i < pos && cs[i] !== '\n') i++; continue; }
    if (cs.startsWith('/*', i)) { i = cs.indexOf('*/', i + 2) + 2; continue; }
    if (cs.startsWith('@"', i)) { i += 2; while (i < cs.length) { if (cs[i] === '"') { if (cs[i + 1] === '"') { i += 2; continue; } break; } i++; } i++; continue; }
    if (c === '"') { i++; while (i < cs.length && cs[i] !== '"') { if (cs[i] === '\\') i++; i++; } i++; continue; }
    if (c === "'") { i++; while (i < cs.length && cs[i] !== "'") { if (cs[i] === '\\') i++; i++; } i++; continue; }
    if (c === '\n') line = ''; else line += c;
    if (c === '{') { const prev = cs.slice(Math.max(0, i - 400), i), m = prev.match(/if \(path\.StartsWith\("([^"]+)"\)[^\n{]*\s*$/); st.push(m ? m[1] : null); }
    if (c === '}') st.pop();
    i++;
  }
  return st.filter(Boolean);
}
const routes = new Set(); for (const f of fs.readdirSync(path.join(root, 'app'))) if (f.endsWith('.js')) { const t = fs.readFileSync(path.join(root, 'app', f), 'utf8'); for (const m of t.matchAll(/['"`](\/__[a-z0-9]+\/[a-z0-9_\/]+)(?:[?'"`])/gi)) routes.add(m[1]); }
ok(routes.size > 10, 'found the host routes the page calls (' + routes.size + ')');
let checked = 0;
for (const r of [...routes].sort()) {
  const re = new RegExp('path == "' + r.replace(/\//g, '\\/') + '"'), m = re.exec(cs);
  if (!m) { if (/^\/__sys\//.test(r)) ok(false, r + ' has a handler in YamatoHost.cs'); continue; }
  checked++; const enc = enclosing(m.index), bad = enc.filter(p => !r.startsWith(p));
  ok(!bad.length, r + ' is reachable (inside: ' + (enc.join(' > ') || 'top level') + ')');
}
ok(checked > 8, 'checked ' + checked + ' handlers');
ok(/path == "\/__sys\/mouse"/.test(cs) && /path == "\/__sys\/brightness"/.test(cs), 'the Workshop routes /__sys/mouse and /__sys/brightness exist');
process.exit(fail ? 1 : 0);
