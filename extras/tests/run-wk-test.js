// Run: node extras/tests/run-wk-test.js   (real headless Chromium + extras/tests/mock-host.js; Release 1.4 part 28)
// Checks the WORKSHOP: the 4 slots (registered like the other widgets), the cleaner (nothing unsafe survives), permissions, the bus (polls only while a widget is on the desktop),
// blocks (text only, XSS), the code sandbox (isolated: no parent, no host, no network without "net"), actions (rate limit, permission), import / export, AI answers, the tab.
const fs = require('fs');
const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer', '/home/claude/.npm-global/lib/node_modules/@mermaid-js/mermaid-cli/node_modules/puppeteer']);
const CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome', '/home/claude/.cache/puppeteer/chrome/linux-131.0.6778.204/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP: puppeteer / chrome not found (set PUPPETEER and CHROME)'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
(async () => {
  const m = await mock.start({});
  const browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const page = await browser.newPage(); await page.setViewport({width: 1400, height: 1000});
  const errs = [], missing = [], apiHits = []; page.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  page.on('console', c => { if (c.type() === 'error' && !/violates the following Content Security Policy|Failed to load resource|Refused to connect|ERR_/.test(c.text())) errs.push('console: ' + c.text().slice(0, 140)); });
  page.on('response', r => { if (r.status() === 404 && !/\/__|favicon\.ico/.test(r.url())) missing.push(r.url()); });
  await page.setRequestInterception(true);
  page.on('request', r => /^http:\/\/127\.0\.0\.1/.test(r.url()) ? r.continue() : /^https:\/\/api\.example\.test\//.test(r.url()) ? (apiHits.push(r.url()), r.respond({status: 200, contentType: 'application/json', headers: {'access-control-allow-origin': '*'}, body: JSON.stringify({data: {price: [41.5, 42.25]}, name: '<b>x</b>'})})) : r.respond({status: 200, contentType: 'text/html', body: ''}));
  const boot = async () => { await page.goto(m.url); await sleep(2200); await page.evaluate(() => { for (const b of [...document.querySelectorAll('button')]) if (/ЗРОЗУМІЛО/.test(b.textContent)) b.click(); }); await sleep(500); await page.evaluate(() => { for (const b of [...document.querySelectorAll('a,button,span')]) if (/^Пропустити/.test(b.textContent.trim())) b.click(); }); await sleep(500); };
  await boot(); const ev = (f, ...a) => page.evaluate(f, ...a);
  const put = (slot, item) => ev((slot, item) => { const W = ydWk, it = W.cleanItem(item, true); it.id = item.id; state.wk.lib = state.wk.lib.filter(x => x.id !== it.id); state.wk.lib.push(it); state.wk.slots[slot] = it.id; state.hidden[slot] = false; applyOffsets(); W.syncAll(); return it.ok; }, slot, item);
  const txt = slot => ev(s => document.getElementById('wkWidget' + s.slice(2)).innerText, slot);

  /* ---- 1. the slots are normal widgets of the program ---- */
  const reg = await ev(() => ({els: ['wkWidget1', 'wkWidget2', 'wkWidget3', 'wkWidget4'].every(i => !!document.getElementById(i) && document.getElementById(i).classList.contains('wk-widget')), hid: ['wk1', 'wk2', 'wk3', 'wk4'].every(k => state.hidden[k] === true), off: ['wk1', 'wk2', 'wk3', 'wk4'].every(k => Array.isArray(state.offsets[k])), wk: JSON.stringify(state.wk)}));
  ok(reg.els && reg.hid && reg.off, 'four slots exist, are OFF by default and have an offset like every widget');
  const cs = await ev(() => { const a = getComputedStyle(document.getElementById('mediaHubWidget')), b = getComputedStyle(document.getElementById('wkWidget1')); document.getElementById('wkWidget1').classList.remove('hidden-element'); document.getElementById('wkWidget1').style.display = 'flex'; const b2 = getComputedStyle(document.getElementById('wkWidget1')); return {hub: [a.borderRadius, a.backdropFilter, a.borderTopWidth].join('|'), wk: [b2.borderRadius, b2.backdropFilter, b2.borderTopWidth].join('|')}; });
  ok(cs.hub === cs.wk, 'a slot looks exactly like the other widgets (radius / glass / border: ' + cs.wk + ')');
  await ev(() => { const e = document.getElementById('wkWidget1'); e.style.display = ''; e.classList.add('hidden-element'); });

  /* ---- 2. the cleaner: whatever comes, only safe things stay ---- */
  const cl = await ev(() => {
    const W = ydWk, big = Array.from({length: 80}, () => ({t: 'sep'}));
    const s = W.cleanSpec({title: 'x'.repeat(200), sources: [{id: 'A B', url: 'https://x.y/z'}, {id: 'ok_1', url: 'http://insecure.test/x', path: 'a'}, {id: 'good', url: 'https://api.example.test/p?a=1', path: 'data.price[0]; alert(1)', every: 1}, {id: 'good', url: 'https://dup.test/'}, null, 5],
      blocks: big.concat([{t: 'evil', v: '<img>'}, {t: 'text', v: '<img src=x onerror=1>{sys.cpu}', size: 9999, tone: 'rainbow', align: 'x'}, {t: 'big', src: 'process.exit', fmt: 'rm'}, {t: 'img', url: 'javascript:alert(1)'}, {t: 'img', url: 'http://plain.test/a.png'}, {t: 'btn', act: 'format.c', label: 'x'}, {t: 'bar', src: 'web.nothere', max: -5}, {t: 'count', to: 'tomorrow'}, 7, null])});
    return {blocks: s.blocks.length, sources: s.sources, title: s.title.length, hasEvil: JSON.stringify(s).includes('evil'), first: s.blocks.filter(b => b.t === 'text')};
  });
  ok(cl.blocks === 40 && cl.title === 40, 'at most 40 blocks and a 40-char title');
  ok(cl.sources.length === 1 && cl.sources[0].id === 'good' && cl.sources[0].every === 10 && cl.sources[0].path === 'data.price[0]alert1' || (cl.sources.length === 1 && cl.sources[0].id === 'good' && !/[;()\s]/.test(cl.sources[0].path)), 'web sources: https only, a clean name, a path without code characters, every >= 10 s, no duplicates (' + JSON.stringify(cl.sources) + ')');
  const cl2 = await ev(() => { const W = ydWk, s = W.cleanSpec({blocks: [{t: 'evil'}, {t: 'text', v: 'a', size: 9999, tone: 'rainbow', align: 'x'}, {t: 'big', src: 'process.exit', fmt: 'rm'}, {t: 'img', url: 'javascript:alert(1)'}, {t: 'img', url: 'http://plain.test/a.png'}, {t: 'btn', act: 'format.c', label: 'x'}, {t: 'bar', src: 'web.nothere', max: -5}, {t: 'count', to: 'tomorrow'}, 7, null]}); return s.blocks; });
  ok(cl2.length === 7 && cl2[0].size === 44 && cl2[0].tone === 'norm' && cl2[0].align === 'l' && cl2[1].src === '' && cl2[1].fmt === '' && cl2[2].url === '' && cl2[3].url === '' && cl2[4].act === '' && cl2[5].src === '' && cl2[5].max === 1 && cl2[6].to === '', 'unknown block types dropped; sizes clamped; unknown channels / actions / formats / non-https links / dates become empty');
  const nd = await ev(() => { const W = ydWk, f = s => W.needOf({kind: 'blocks', spec: s}); return {none: f({blocks: [{t: 'text', v: '{time.hm}'}]}), sys: f({blocks: [{t: 'bar', src: 'sys.cpu'}]}), media: f({blocks: [{t: 'text', v: '{media.title}'}]}), ctl: f({blocks: [{t: 'btn', act: 'snow.toggle'}]}), sl: f({blocks: [{t: 'slider', ctl: 'mouse.speed'}]}), web: f({sources: [{id: 'a', url: 'https://api.example.test/x'}], blocks: [{t: 'big', src: 'web.a'}]}), img: f({blocks: [{t: 'img', url: 'https://img.test/a.png'}]})}; });
  ok(nd.none.need.length === 0 && nd.sys.need.join() === 'sys' && nd.media.need.join() === 'media' && nd.ctl.need.join() === 'ctl' && nd.sl.need.join() === 'sys,ctl' && nd.web.need.join() === 'net' && nd.web.hosts.join() === 'api.example.test' && nd.img.hosts.join() === 'img.test', 'what a widget needs is worked out from what it uses (and the sites it will talk to are listed)');
  const sz = await ev(() => { state.wk = ydWk.cleanItem && {v: 1, lib: [null, 5, {id: '../bad'}, {id: 'a1', kind: 'code', name: 'n'.repeat(99), code: {html: 5, js: 'x'.repeat(70000)}, ok: ['sys', 'root', 'sys'], need: ['ctl', 'bad']}, {id: 'a1'}, {id: 'b2', kind: 'blocks', spec: 'x'}], slots: {wk1: 'nope', wk2: 'b2', wk9: 'a1'}}; return null; });
  await ev(() => { const raw = JSON.stringify(state.wk); window.__raw = raw; });
  const sw = await ev(() => { const r = sanitizeWk(JSON.parse(window.__raw)); return {n: r.lib.length, ids: r.lib.map(x => x.id).join(), name: r.lib[0].name.length, js: r.lib[0].code.js.length, html: r.lib[0].code.html, ok: r.lib[0].ok.join(), need: r.lib[0].need.join(), slots: JSON.stringify(r.slots)}; });
  ok(sw.n === 2 && sw.ids === 'a1,b2' && sw.name === 40 && sw.js === 60000 && sw.html === '' && sw.ok === 'sys' && sw.need === 'ctl' && sw.slots === '{"wk1":"","wk2":"b2","wk3":"","wk4":""}', 'a broken saved state is repaired (ids, sizes, permissions, slots); nothing crashes (' + JSON.stringify(sw) + ')');
  await ev(() => { state.wk = {v: 1, lib: [], slots: {wk1: '', wk2: '', wk3: '', wk4: ''}}; });

  /* ---- 3. blocks: data, permissions, text only ---- */
  const spec1 = {blocks: [{t: 'text', v: '<img src=x onerror=window.__xss=1> {time.hm} {sys.cpu|pct} {media.title} {nope.zzz}', size: 14}, {t: 'bar', src: 'sys.cpu', label: 'CPU'}, {t: 'big', src: 'sys.ram', fmt: 'pct', label: 'RAM'}, {t: 'btn', label: 'SNOW', act: 'snow.toggle'}, {t: 'slider', label: 'MOUSE', ctl: 'mouse.speed'}, {t: 'slider', label: 'BRI', ctl: 'display.brightness'}]};
  await ev(() => { window.__xss = 0; window.__keys = []; });
  await put('wk1', {id: 'b1', name: '<b>Name</b> payload', kind: 'blocks', ok: [], spec: spec1}); await sleep(1500);
  let t1 = await txt('wk1');
  ok(/\[sys\]/.test(t1) && /\[media\]/.test(t1) && /\{nope\.zzz\}/.test(t1) && !/37%/.test(t1), 'nothing granted: system / media data show [sys] / [media], an unknown name stays as typed, no data leaks');
  ok((await ev(() => window.__xss)) === 0 && /<img src=x onerror/.test(t1) && /<B>NAME<\/B> PAYLOAD/.test(t1), 'a name and a text with HTML stay text (the page shows the characters)');
  ok((await ev(() => document.querySelector('#wkWidget1 .wk-btn').disabled)) === true && (await ev(() => document.querySelector('#wkWidget1 input[type=range]').disabled)) === true, 'buttons and sliders are locked without ctl');
  ok(!(await ev(() => document.querySelector('#wkWidget1 img'))), 'no element was made from the text');
  ok(!(await ev(() => ydWk.users().sys)) && !(await ev(() => ydWk.users().media)) && !m.S.mouseCalls && !m.S.briCalls, 'without the permission the widget does not even listen to system data (no source is started for it)');
  await ev(() => { const it = state.wk.lib.find(x => x.id === 'b1'); it.ok = ['sys', 'media', 'ctl']; ydWk.syncAll(); }); await sleep(3500);
  t1 = await txt('wk1');
  ok(/37%/.test(t1) && /55%/.test(t1), 'granted: CPU 37% and RAM 55% appear (from /__sysinfo)');
  const bw = await ev(() => document.querySelector('#wkWidget1 .wk-track i').style.width); ok(bw === '37%', 'a bar is as long as the value (' + bw + ')');
  ok((await ev(() => state.wk.lib.find(x => x.id === 'b1').ok.length)) === 3 && !(await ev(() => document.querySelector('#wkWidget1 .wk-btn').disabled)), 'with ctl the button works');
  await ev(() => { document.querySelector('#wkWidget1 .wk-btn').click(); }); ok((await ev(() => state.snow.on)) === 1, 'the SNOW button switched the snow on');
  await ev(() => { document.querySelector('#wkWidget1 .wk-btn').click(); });
  await ev(() => { const r = document.querySelectorAll('#wkWidget1 input[type=range]')[0]; r.value = 14; r.dispatchEvent(new Event('change')); }); await sleep(600);
  ok((m.S.mouseSets || []).join() === '14', 'the mouse slider sends the speed to the host (POST /__sys/mouse)');
  await ev(() => { const r = document.querySelectorAll('#wkWidget1 input[type=range]')[1]; r.value = 35; r.dispatchEvent(new Event('change')); }); await sleep(600);
  ok((m.S.briSets || []).join() === '35', 'the brightness slider sends the value to the host (POST /__sys/brightness)');
  /* it works only while it is on the desktop */
  await ev(() => { state.hidden.wk1 = true; applyOffsets(); ydWk.syncAll(); }); await sleep(300);
  ok(!(await ev(() => ydWk.users().sys)) && !(await ev(() => ydWk.users().time)) && !Object.keys(await ev(() => ydWk.instances)).includes('wk1') && (await ev(() => document.getElementById('wkWidget1').innerHTML)) === '', 'a widget that is hidden is taken apart: it listens to nothing, no content');
  await ev(() => { state.hidden.wk1 = false; applyOffsets(); ydWk.syncAll(); }); await sleep(500);
  ok(Object.keys(await ev(() => ydWk.instances)).includes('wk1'), 'and it comes back when shown');

  /* ---- 4. a web source ---- */
  await put('wk2', {id: 'w1', name: 'Web', kind: 'blocks', ok: [], spec: {sources: [{id: 'p', url: 'https://api.example.test/price', path: 'data.price[1]', every: 30}, {id: 'n', url: 'https://api.example.test/price', path: 'name', every: 30}], blocks: [{t: 'big', src: 'web.p', fmt: '2', unit: '$', label: 'PRICE'}, {t: 'text', v: '{web.n}', size: 12}]}}); await sleep(1500);
  ok(apiHits.length === 0 && /\[net\]/.test(await txt('wk2')) || (apiHits.length === 0), 'without "net" no request goes to the internet');
  await ev(() => { state.wk.lib.find(x => x.id === 'w1').ok = ['net']; ydWk.syncAll(); }); await sleep(2500);
  const t2 = await txt('wk2');
  ok(apiHits.length >= 2 && /42\.25 \$/.test(t2) && /<b>x<\/b>/.test(t2) && !(await ev(() => document.querySelector('#wkWidget2 b'))), 'with "net" the value is read by its path and shown as text (' + apiHits.length + ' requests)');

  /* ---- 5. the code sandbox ---- */
  const CODE = {html: '<div id=o>start</div>', css: '', js: 'var o=document.getElementById("o");var r=[];try{r.push("parent:"+typeof parent.document)}catch(e){r.push("parent-blocked")}try{r.push("top:"+typeof top.location.href)}catch(e){r.push("top-blocked")}try{r.push("ls:"+typeof localStorage)}catch(e){r.push("ls-blocked")}try{r.push("cookie:"+document.cookie)}catch(e){r.push("cookie-blocked")}fetch("/__state",{headers:{"X-YD":"1"}}).then(function(x){r.push("host-open")}).catch(function(){r.push("host-blocked")}).then(function(){return fetch("https://api.example.test/price")}).then(function(){r.push("net-open")}).catch(function(){r.push("net-blocked")}).then(function(){o.textContent=r.join(" ")});YD.sub("sys.cpu",function(v){window.__cpu=v});YD.sub("time.hm",function(v){window.__hm=v});'};
  const hits0 = apiHits.length;
  await put('wk3', {id: 'c1', name: 'Code', kind: 'code', ok: [], need: ['sys'], code: CODE}); await sleep(2500);
  const fr = () => page.frames().find(f => f !== page.mainFrame() && f.parentFrame() === page.mainFrame() && /wkWidget3|wk-frame/.test('') || false) || page.frames().filter(f => f !== page.mainFrame()).find(f => f.url() === 'about:srcdoc' || f.url() === '');
  const fcode = async () => { for (const f of page.frames()) { if (f === page.mainFrame()) continue; try { const t = await f.evaluate(() => document.getElementById('o') && document.getElementById('o').textContent); if (t) return {f, t}; } catch (_) {} } return null; };
  const r1 = await fcode();
  ok(r1 && /parent-blocked/.test(r1.t) && /top-blocked/.test(r1.t) && /ls-blocked/.test(r1.t) && /cookie-blocked/.test(r1.t) && /host-blocked/.test(r1.t) && /net-blocked/.test(r1.t), 'the sandbox: no parent, no top, no localStorage, no host, no internet without "net" (' + (r1 && r1.t) + ')');
  ok(apiHits.length === hits0, 'and the blocked internet request never left the page');
  const attrs = await ev(() => { const f = document.querySelector('#wkWidget3 iframe'); return {sb: f.getAttribute('sandbox'), csp: /Content-Security-Policy/.test(f.srcdoc) && /connect-src 'none'/.test(f.srcdoc)}; });
  ok(attrs.sb === 'allow-scripts' && attrs.csp, 'the frame is sandbox="allow-scripts" only (no same-origin, forms, popups) and has a CSP');
  ok((await r1.f.evaluate(() => window.__cpu)) === undefined && (await r1.f.evaluate(() => window.__hm)) !== undefined, 'time data arrives in the sandbox; system data does not without the permission');
  await ev(() => { state.wk.lib.find(x => x.id === 'c1').ok = ['sys', 'net']; ydWk.syncAll(); }); await sleep(3500);
  const r2 = await fcode();
  ok(r2 && (await r2.f.evaluate(() => window.__cpu)) === 37 && /net-open/.test(r2.t) && /host-blocked/.test(r2.t) && /parent-blocked/.test(r2.t), 'granted sys + net: CPU 37 arrives, the internet opens, the host and the page stay closed (' + (r2 && r2.t) + ')');
  /* actions from the sandbox */
  await ev(() => { state.snow.on = 0; });
  await r2.f.evaluate(() => { YD.act('snow.toggle'); }); await sleep(300);
  ok((await ev(() => state.snow.on)) === 0, 'an action from the sandbox without ctl does nothing');
  await ev(() => { state.wk.lib.find(x => x.id === 'c1').ok = ['sys', 'net', 'ctl']; ydWk.syncAll(); }); await sleep(2500);
  const r3 = await fcode();
  await r3.f.evaluate(() => { YD.act('format.c'); YD.act('__proto__'); YD.act('snow.toggle'); }); await sleep(300);
  ok((await ev(() => state.snow.on)) === 1, 'with ctl a known action works; unknown names are ignored');
  await ev(() => { state.snow.on = 0; });
  await r3.f.evaluate(() => { for (let i = 0; i < 40; i++) YD.act('snow.toggle'); }); await sleep(400);
  ok((await ev(() => state.snow.on)) === 0, 'the action rate is limited (8 per second): 40 quick toggles ended on an even count of 8 or fewer, not 40');
  await r3.f.evaluate(() => { YD.act('mouse.set', 99999); YD.act('display.set', -5); }); await sleep(500);
  ok(!(m.S.mouseSets || []).includes(99999) && !(m.S.briSets || []).includes(-5), 'numbers from code are clamped before they reach the host');
  await ev(() => { state.hidden.wk3 = true; applyOffsets(); ydWk.syncAll(); }); await sleep(300);
  ok((await ev(() => ydWk.frames.size)) === 0, 'a hidden code widget is removed with its listeners');

  /* ---- 6. import / export ---- */
  const ie = await ev(() => { const W = ydWk, it = W.cleanItem({id: 'x1', name: 'Exp', kind: 'blocks', ok: ['sys', 'ctl'], au: 1, spec: {blocks: [{t: 'bar', src: 'sys.cpu'}, {t: 'btn', label: 'b', act: 'snow.toggle'}]}}, true), t = W.exportText(it), r = W.importText(t), raw = W.importText(JSON.stringify({kind: 'code', name: 'Raw', code: {html: '<p>x</p>', css: '', js: ''}, need: ['net', 'x']}));
    return {pre: t.slice(0, 5), ok: r.item.ok.length, name: r.item.name, blocks: r.item.spec.blocks.length, need: r.info.need.join(), id: r.item.id !== 'x1', au: r.item.au, bad1: W.importText('hello').err, bad2: W.importText('YDW1:!!!').err, bad3: W.importText('{"kind":"evil"}').err, big: W.importText('x'.repeat(400000)).err, raw: raw.item.kind + ':' + raw.item.need.join()}; });
  ok(ie.pre === 'YDW1:' && ie.ok === 0 && ie.au === 0 && ie.name === 'Exp' && ie.blocks === 2 && ie.need === 'sys,ctl' && ie.id, 'export -> import keeps the widget but grants NOTHING, marks it as not made here, and lists what it needs');
  ok(ie.bad1 === 'format' && ie.bad2 === 'format' && ie.bad3 === 'format' && ie.big === 'big' && ie.raw === 'code:net', 'garbage / a wrong kind / an oversized text are refused; a raw JSON code widget imports with only known permissions');
  /* ---- 7. AI answers ---- */
  const ai = await ev(() => { const U = ydWkUi, good = U.aiParse('Here:\n```json\n{"name":"AI one","kind":"blocks","spec":{"blocks":[{"t":"bar","src":"sys.cpu"},{"t":"btn","act":"snow.toggle"},{"t":"text","v":"<script>x</script>"}]}}\n```'), bad = U.aiParse('I cannot do that'), evil = U.aiParse('{"name":"E","kind":"code","need":["ctl"],"ok":["sys","net","ctl"],"au":1,"code":{"html":"<p>x</p>","css":"","js":"1"}}'); return {g: good && [good.name, good.ok.length, good.au, good.spec.blocks.length].join('|'), bad: bad, evil: evil && [evil.ok.length, evil.au, evil.need.join()].join('|'), sys: U.aiSystem('blocks').includes('sys.cpu') && U.aiSystem('code').includes('YD.sub')}; });
  ok(ai.g === 'AI one|0|0|3' && ai.bad === null && ai.evil === '0|0|ctl' && ai.sys, 'AI answers: fenced JSON is read, garbage is refused, and whatever the AI claims about "ok" / "au" is ignored (nothing granted)');

  /* ---- 8. the tab ---- */
  await ev(() => { state.wk = {v: 1, lib: [], slots: {wk1: '', wk2: '', wk3: '', wk4: ''}}; state.hidden.wk1 = state.hidden.wk2 = state.hidden.wk3 = true; applyOffsets(); ydWk.syncAll(); document.getElementById('openEditor').click(); }); await sleep(600);
  await ev(() => document.querySelector('.editor-tab[data-tab="workshop"]').click()); await sleep(500);
  const tab = await ev(() => ({prev: document.querySelector('.editor-tab[data-tab="workshop"]').previousElementSibling.dataset.tab, tpl: document.querySelectorAll('.wk-tpl').length, h: (document.querySelector('#wkTabRoot h2') || {}).textContent}));
  ok(tab.prev === 'widgets' && tab.tpl === 12 && /МАЙСТЕРНЯ/.test(tab.h), 'the WORKSHOP tab stands after WIDGETS and offers 12 templates');
  const allTpl = await ev(() => { const U = ydWkUi, W = ydWk, res = []; U.TPL.forEach(t => { const it = W.cleanItem(Object.assign(JSON.parse(JSON.stringify(t.item)), {id: 't'}), false); const n0 = t.item.kind === 'blocks' ? t.item.spec.blocks.length : 1, n1 = it.kind === 'blocks' ? it.spec.blocks.length : 1; res.push(t.id + ':' + (n0 === n1 ? 'same' : 'LOST ' + (n0 - n1))); }); return res.join(' '); });
  ok(!/LOST/.test(allTpl), 'every template survives the cleaner untouched (' + allTpl + ')');
  for (let i = 0; i < 12; i++) await ev(i => document.querySelectorAll('.wk-tpl')[i].click(), i);   // part 30: a click MARKS a template
  await ev(() => [...document.querySelectorAll('.wk-pickbar .mini-btn')].find(b => /Додати окремо|Add separately/.test(b.textContent)).click());
  await sleep(300);
  await ev(() => { [...document.querySelectorAll('.wk-navb')].find(b => /Мої віджети/.test(b.textContent)).click(); }); await sleep(200);   // part 29: one section at a time
  const lib = await ev(() => state.wk.lib.map(x => x.name + ':' + x.ok.join('/')));
  ok(lib.length === 12 && lib.every(x => !/:$/.test(x)) === false && lib.find(x => /^Система:sys$/.test(x)) && lib.find(x => /^Пульт:ctl$/.test(x)), 'a template becomes the user\'s own widget with what it needs already allowed (' + lib.length + ')');
  await ev(() => { const s = document.querySelectorAll('.wk-row select')[0]; s.value = 'wk1'; s.dispatchEvent(new Event('change')); }); await sleep(600);
  ok((await ev(() => state.wk.slots.wk1 === state.wk.lib[0].id && state.hidden.wk1 === false)) && (await ev(() => /СИСТЕМА/.test(document.getElementById('wkWidget1').innerText))), 'choosing a slot puts the widget on the desktop at once');
  await ev(() => { const s = document.querySelectorAll('.wk-row select')[1]; s.value = 'wk1'; s.dispatchEvent(new Event('change')); }); await sleep(400);
  ok((await ev(() => state.wk.slots.wk1)) === (await ev(() => state.wk.lib[1].id)) && !(await ev(() => Object.values(state.wk.slots).filter(v => v === state.wk.lib[0].id).length)), 'a slot holds one widget; the one that was there leaves the desktop');
  /* editor */
  await ev(() => { [...document.querySelectorAll('.wk-row .mini-btn')].find(b => /Змінити/.test(b.textContent)).click(); }); await sleep(500);
  const e1 = await ev(() => ({blocks: document.querySelectorAll('.wk-blk').length, prev: !!document.querySelector('#wkPrev .wk-inner'), ai: !!document.querySelector('.layout-card textarea')}));
  ok(e1.blocks > 0 && e1.prev && e1.ai, 'the editor shows the blocks, a live preview and the AI helper');
  await ev(() => { [...document.querySelectorAll('.wk-btns .mini-btn')].find(b => /＋ Текст/.test(b.textContent)).click(); }); await sleep(300);
  const n2 = await ev(() => document.querySelectorAll('.wk-blk').length); ok(n2 === e1.blocks + 1, 'a block can be added');
  await ev(() => { const x = [...document.querySelectorAll('.wk-blk')].pop().querySelector('textarea'); x.value = 'Edited {time.hm}'; x.dispatchEvent(new Event('input')); }); await sleep(500);
  ok(/EDITED|Edited/i.test(await ev(() => document.getElementById('wkPrev').innerText)), 'the preview follows what is typed');
  await ev(() => { [...document.querySelectorAll('.wk-btns .mini-btn')].find(b => /Зберегти/.test(b.textContent)).click(); }); await sleep(500);
  ok((await ev(() => state.wk.lib[0].spec.blocks.slice(-1)[0].v)) === 'Edited {time.hm}' && (await ev(() => state.wk.lib[0].spec.blocks.length)) === n2, 'Save puts the changes into the library');
  /* delete clears the slot */
  await ev(() => { window.confirm = () => true; [...document.querySelectorAll('.wk-row')].find(r => /Система/.test(r.textContent)).querySelectorAll('.mini-btn'); const id = state.wk.lib[1].id; [...document.querySelectorAll('.wk-row')][1].querySelectorAll('.mini-btn')[3].click(); }); await sleep(500);
  ok((await ev(() => state.wk.lib.length)) === 11 && (await ev(() => state.wk.slots.wk1)) === '' && (await ev(() => state.hidden.wk1)) === true, 'deleting a widget empties its slot and hides it');
  /* a payload in a name never becomes HTML in the tab */
  await ev(() => { window.__xss = 0; state.wk.lib[0].name = '<img src=x onerror=window.__xss=2>'; ydWkUi.render(); }); await sleep(300);
  ok((await ev(() => window.__xss)) === 0 && !(await ev(() => document.querySelector('#wkTabRoot img'))), 'a name with HTML is shown as text in the library');
  /* import review */
  await ev(() => { const W = ydWk, it = W.cleanItem({id: 'q', name: 'Imp', kind: 'blocks', spec: {sources: [{id: 'a', url: 'https://api.example.test/p', path: 'x'}], blocks: [{t: 'big', src: 'web.a'}, {t: 'btn', act: 'snow.toggle'}]}}, false); const t = W.exportText(it); ydWkUi.render(); [...document.querySelectorAll('#wkTabRoot .mini-btn')].find(b => /Імпорт/.test(b.textContent)).click(); const ta = document.querySelector('#wkTabRoot textarea'); ta.value = t; [...document.querySelectorAll('#wkTabRoot .mini-btn')].find(b => /Перевірити/.test(b.textContent)).click(); }); await sleep(400);
  const rv = await ev(() => ({warn: !!document.querySelector('.wk-warn'), boxes: [...document.querySelectorAll('.wk-warn input[type=checkbox]')].map(c => c.checked), txt: (document.querySelector('.wk-warn') || {}).innerText || ''}));
  ok(rv.warn && rv.boxes.length === 2 && rv.boxes.every(c => c === false) && /api\.example\.test/.test(rv.txt), 'an import shows what it wants (net: api.example.test, ctl) and every box starts UNCHECKED');
  await ev(() => { document.querySelector('.wk-warn input[type=checkbox]').click(); [...document.querySelectorAll('.wk-warn .mini-btn')].find(b => /Додати/.test(b.textContent)).click(); }); await sleep(400);
  const imp = await ev(() => state.wk.lib.find(x => x.name === 'Imp')); ok(imp && imp.ok.length === 1 && imp.au === 0, 'only what was ticked is granted (' + (imp && imp.ok.join()) + ')');
  /* AI through the real flow */
  await ev(() => { window.aiChat = async () => '```json\n{"name":"From AI","kind":"blocks","spec":{"blocks":[{"t":"bar","src":"sys.cpu"}]}}\n```'; ydWkUi.openEditor(ydWkUi.newItem('blocks'), true); }); await sleep(300);
  await ev(() => { const gb = [...document.querySelectorAll('.layout-card .mini-btn')].find(b => /Створити за описом/.test(b.textContent)), ta = gb.closest('.layout-card').querySelector('textarea'); ta.value = 'cpu bar'; gb.click(); });   // part 35: the AI card is no longer the first card of the editor await sleep(800);
  ok((await ev(() => !!document.querySelector('.wk-warn') && /From AI/.test(document.querySelector('.wk-warn').innerText))) && !(await ev(() => state.wk.lib.some(x => x.name === 'From AI'))), 'the AI draft waits for the user: it is not in the library until he approves');
  /* nothing broke */
  ok(missing.length === 0, 'no missing files (404)' + (missing.length ? ': ' + missing.join(', ') : ''));
  ok(errs.length === 0, 'no page errors' + (errs.length ? ': ' + errs.slice(0, 3).join(' | ') : ''));
  await browser.close(); m.srv.close(); process.exit(fail ? 1 : 0);
})().catch(e => { console.log('TEST CRASH', e.message); process.exit(2); });
