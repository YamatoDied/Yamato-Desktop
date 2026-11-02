// Run: node extras/tests/run-tests.js   (from the project root)
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..');
const rd = p => fs.readFileSync(path.join(root, p), 'utf8');
let fail = 0;
const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };

// 1. version compare (extracted from app/update.js)
const u = rd('app/update.js');
const code = u.slice(u.indexOf('const updPreRank'), u.indexOf('/* which file of the release'));
const updCmp = new Function(code + '; return updCmp;')();
[['Release 1.3','Release 1.2',1],['YD Release 1.2','Release 1.2',0],['Release 1.10','Release 1.9',1],
 ['Release 1.3-beta1','Release 1.3',-1],['Release 1.3-beta2','Release 1.3-beta1',1],
 ['Release 1.3-rc1','Release 1.3-beta2',1],['Release 1.3-beta2','Release 1.3-alpha9',1],
 ['v1.3','Release 1.2',1],['YD 3.78','Release 1.2',-1],['Release 1.2','Release 1.2.0',0],
 ['Release 2.0','Release 1.9',1],['Release 1.3','Release 1.3-rc1',1],['garbage','Release 1.2',-1],
 ['Release 1.2.1','Release 1.2',1]
].forEach(([a,b,e]) => ok(updCmp(a,b) === e, `updCmp("${a}","${b}") = ${e}`));

// 2. host security
const y = rd('YamatoHost.cs');
ok(!/StartsWith\("\/__mining\/"\)\s*&&\s*c\.Request\.Headers\["X-YD"\]/.test(y), 'no X-YD exemption for /__mining');
ok(/ydHostHdr\.StartsWith\("127\.0\.0\.1:"\)/.test(y), 'Host header is checked');
ok(!/ydtoken123/.test(y) && /Guid\.NewGuid\(\)\.ToString\("N"\)/.test(y), 'XMRig token is random');
ok(/sha256:/.test(y), 'update SHA-256 check present');
let d = 0; for (const ch of y.replace(/"(\\.|[^"\\])*"|@"(""|[^"])*"|'(\\.|[^'\\])'|\/\/[^\n]*/g, '')) { if (ch === '{') d++; if (ch === '}') d--; }
ok(d === 0, 'braces balanced in YamatoHost.cs (rough check, strings/comments stripped)');

// 3. every page fetch to /__mining sends X-YD
for (const f of fs.readdirSync(path.join(root, 'app')).filter(f => f.endsWith('.js'))) {
  const t = rd('app/' + f);
  for (const m of t.matchAll(/fetch\(\s*['"`][^'"`]*__mining[^;]{0,200}/g))
    if (!/X-YD|hdr|HDR|Hdr/.test(m[0])) ok(false, `${f}: fetch to __mining without X-YD: ${m[0].slice(0,60)}`);
}

// 4. versions in sync
const ver = [
  [y.match(/APP_VERSION = "Release ([\d.]+)"/), 'YamatoHost.cs'],
  [u.match(/UPD_VER = 'Release ([\d.]+)'/), 'update.js'],
  [rd('extras/Build-Installer.iss').match(/AppVersionNum "([\d.]+)"/), 'Build-Installer.iss']
].map(([m, n]) => [m && m[1], n]);
ok(new Set(ver.map(v => v[0])).size === 1 && ver.every(v => v[0]), 'versions in sync: ' + ver.map(v => v.join('=')).join(', '));
// 5. notes markup (script.js) and mining log classes (mining.js)
const sj = rd('app/script.js');
const noteMd = new Function('NOTE_FONTS', sj.slice(sj.indexOf('function noteMarkdown'), sj.indexOf('function setNoteText')) + '; return noteMarkdown;')({serif: 'serif'});
ok(noteMd('my_file_name.txt') === 'my_file_name.txt', 'notes: underscores inside words stay');
ok(noteMd('2 * 3 * 4') === '2 * 3 * 4', 'notes: stars around spaces stay');
ok(noteMd('a _b_ c') === 'a <em>b</em> c' && noteMd('*x*') === '<em>x</em>' && noteMd('**x**') === '<strong>x</strong>' && noteMd('__x__') === '<strong>x</strong>', 'notes: real italic / bold still work');
const mj = rd('app/mining.js');
const logCls = new Function(mj.slice(mj.indexOf('function colorizeLogLine'), mj.indexOf("return '<div class=\"' + cls")) + "return cls;}; return colorizeLogLine;")();
ok(/mn-log-err/.test(logCls('net     rejected (1/5) diff 1000 "Low difficulty share"')), 'mining log: rejected share = ERR');
ok(/mn-log-err/.test(logCls('cpu      error: not enough memory for RandomX dataset')), 'mining log: error with "memory" = ERR');
ok(/mn-log-accept/.test(logCls('cpu      accepted (3/3) diff 100000 (45 ms)')), 'mining log: accepted share still green');
ok(/mn-log-hash/.test(logCls('miner   speed 10s/60s/15m 2500.1 2480.0 n/a H/s max 2600 H/s')), 'mining log: speed line = H/s');

// 6. host: media watchdog, temp file cleanup, update needs a digest
ok(/medWdPr\.Kill\(\)/.test(y), 'host: media watchdog present');
ok(/File\.Delete\(medPs1\)/.test(y), 'host: media .ps1 removed at the end of the loop');
ok(/if \(wantSha == null\) throw/.test(y), 'host: update without SHA-256 digest is refused');

// 7. settings must survive start: sanitize() in script.js may only call sanitizers that exist when it runs (script.js is loaded before weather.js etc.)
const sanBody = sj.slice(sj.indexOf('function sanitize(s)'), sj.indexOf('function ydKeepDesk'));
for (const m of sanBody.matchAll(/(?<![\w$.])(sanitize[A-Za-z0-9]*)\(s\)/g)) {
  const n = m[1], own = new RegExp('function ' + n + '\\(').test(sj), guarded = new RegExp("typeof " + n + " === 'function'\\) " + n).test(sanBody);
  ok(own || guarded, 'script.js sanitize(): ' + n + ' is defined in script.js or guarded with typeof');
}
ok(/sanitizeWeather\(state\)/.test(rd('app/weather.js')), 'weather.js cleans state.weather after it is loaded');
ok(/--wg-dh:240px/.test(rd('app/style.css')) && /DEF = \[400, 240\]/.test(rd('app/wresize.js')) && /DEF\[1\] = 240/.test(rd('app/wresize.js')), 'default widget size = 10 cells wide, 240 high (style.css and wresize.js agree)');
for (const k of ['chaos', 'mining']) ok(new RegExp(k + ': \'#' + k + 'Widget\'').test(rd('app/wresize.js')) && /'chaos', 'mining', /.test(rd('app/script.js')), 'resizable widget: ' + k);

// 8. part 24: pool stats switch only in the widget settings; currency rate through the host; edges have their own tab
const ih = rd('app/index.html'), mjs = rd('app/mining.js');
ok(!/mnW2TglPoolStats|mnW2TglPsShow/.test(ih) && /id=\"mnPsShow\"|'mnPsShow'/.test(mjs) && /'mnPsLoad'/.test(mjs), 'mining: the pool stats / show-on-widget switches live in the MINING tab settings, not in the widget settings');
ok(/mwShowPs: false/.test(mjs) && /!!m\.mwShowPs/.test(mjs), 'mining: pool block on the widget is off by default (own switch)');
ok(/\/__mining\/price/.test(y) && /api\.coingecko\.com/.test(y) && /api\.coingecko\.com/.test(rd('app/consent.js')), 'host: currency rate endpoint exists and is named in the consent text');
ok(/data-page="edges"/.test(ih) && /data-tab="edges"/.test(ih) && /'sound', 'edges'/.test(rd('app/ui3.js')), 'edges of the screen have their own tab');
ok(/mw-sh-bad:empty\{display:none/.test(rd('app/mining.css')), 'mining widget: an empty pill is hidden (no brown dot)');

console.log(fail ? `\n${fail} FAILED` : '\nall passed'); process.exit(fail ? 1 : 0);
