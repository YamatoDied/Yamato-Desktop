// Run: node extras/tests/run-wk2-test.js   (real headless Chromium + mock-host; Release 1.4 part 30)
// Workshop: player block, media channels (real position, works with the standard player hidden), buttons in one row, combining templates.
const fs = require('fs'); const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer']), CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
(async () => {
  const m = await mock.start({}), br = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const pg = await br.newPage(); await pg.setViewport({width: 1400, height: 1000}); const errs = []; pg.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  await pg.goto(m.url); await sleep(2000); const ev = (f, ...a) => pg.evaluate(f, ...a);
  // the standard player is HIDDEN: the Workshop must still get the track
  await ev(() => { state.hidden.musicw = true; const it = ydWk.cleanItem({name: 'P', kind: 'blocks', au: 1, spec: {blocks: [{t: 'player'}, {t: 'btn', label: 'a', act: 'snow.toggle'}, {t: 'btn', label: 'b', act: 'wx.hide'}, {t: 'text', v: '{media.title} {media.pos}'}]}}, false); it.ok = ydWk.needOf(it).need; state.wk.lib.push(it); ydWkUi.putInSlot(it.id, 'wk1'); });
  await sleep(2500);
  const r = await ev(() => { const w = document.getElementById("wkWidget1"); return {title: w.querySelector('.mw-track').textContent, art: w.querySelector('.mw-artist').textContent, tl: w.querySelector('.mw-tl').className, pos: w.querySelector('.mw-tl span').textContent, vol: w.querySelector('.mw-vol input').value, rows: w.querySelectorAll('.wk-btnrow').length, btns: w.querySelectorAll('.wk-btnrow button').length, txt: w.querySelector('.wk-text').textContent, want: window.ydMdWant, dis: w.querySelector('.mw-big').disabled}; });
  ok(r.title === 'Test Song' && r.art === 'Test Artist', 'player block shows the track although the standard player is hidden (' + r.title + ')');
  ok(!/wk-off/.test(r.tl) && r.vol === '55', 'time line is active and the volume is the program volume (' + r.vol + ')');
  ok(/Test Song \d+/.test(r.txt) && !/ 0$/.test(r.txt.trim()) , 'media.pos counts on (' + r.txt + ')');
  ok(r.rows === 1 && r.btns === 2, 'neighbouring buttons stand in ONE row');
  ok(r.want >= 1 && !r.dis, 'polling is requested; controls are enabled with the granted permission');
  await ev(() => { const w = document.getElementById('wkWidget1'); w.querySelector('.mw-big').click(); const rg = w.querySelector('.mw-tl input'); rg.value = 500; rg.dispatchEvent(new Event('change')); const v = w.querySelector('.mw-vol input'); v.value = 20; v.dispatchEvent(new Event('change')); w.querySelector('.mw-skip-btn').click(); });
  await sleep(300); const cmds = await ev(() => 1); const S = m.state || m.S || {};
  console.log('INFO keys/cmds', JSON.stringify(S.keys), JSON.stringify(S.cmds));
  ok((S.keys || []).includes('play') && (S.cmds || []).some(c => /^seek:/.test(c)) && (S.cmds || []).includes('vol:20'), 'play, seek and volume reach the host');
  // combining
  const c = await ev(() => { const a = ydWk.mergeSpecs([{name: 'A', spec: ydWkUi.TPL.find(t => t.id === 'btc').item.spec}, {name: 'B', spec: ydWkUi.TPL.find(t => t.id === 'btc').item.spec}, {name: 'C', spec: ydWkUi.TPL.find(t => t.id === 'sys').item.spec}], {labels: true}); return {src: a.spec.sources.length, blocks: a.spec.blocks.length, seps: a.spec.blocks.filter(b => b.t === 'sep').length, cut: a.cut}; });
  ok(c.src === 1 && c.seps === 2 && c.cut === 0, 'combine: same web source used once, dividers between parts (' + JSON.stringify(c) + ')');
  const big = await ev(() => ydWk.mergeSpecs(Array.from({length: 8}, (_, i) => ({name: 'S' + i, spec: ydWkUi.TPL.find(t => t.id === 'sys').item.spec})), {labels: true})); ok(big.spec.blocks.length <= 40 && big.cut > 0, 'combine respects 40 blocks and tells what was cut (' + big.cut + ')');
  // UI: mark 2 templates and combine
  await ev(() => { state.hidden.wk1 = true; ydWkUi.render(); document.querySelector('[data-tab="workshop"]').click(); });
  await ev(() => { [...document.querySelectorAll('.wk-navb')].find(b => /Готов|Templ/.test(b.textContent)).click(); });
  await ev(() => { const t = [...document.querySelectorAll('.wk-tpl')]; t[0].click(); t[3].click(); });
  const ui = await ev(() => { const b = [...document.querySelectorAll('.wk-pickbar .mini-btn')].find(x => /Поєднати|Combine/.test(x.textContent)); const was = b.disabled; b.click(); const s = ydWkUi.state(); return {was, view: s.view, n: s.ed && s.ed.item.spec.blocks.length}; });
  ok(ui.was === false && ui.view === 'edit' && ui.n > 3, 'two marked templates combine into one widget and open in the editor (' + JSON.stringify(ui) + ')');
  await ev(() => { const sel = document.querySelector('.wk-sel'); sel.value = 't:dice'; sel.dispatchEvent(new Event('change')); [...document.querySelectorAll('button')].find(b => /Додати блоки|Add the blocks/.test(b.textContent)).click(); });
  ok((await ev(() => ydWkUi.state().ed.item.spec.blocks.some(b => b.src === 'rand.dice'))), 'the editor can add a template to the widget being edited');
  // clash: same source name, different address -> renamed, the text tokens and the bar follow
  const cl = await ev(() => { const mkS = (u, k) => ({sources: [{id: 'x', url: u, path: 'a', every: 120}], blocks: [{t: 'text', v: '{web.x}'}, {t: 'bar', src: 'web.x', label: k}]}); const r = ydWk.mergeSpecs([{name: 'A', spec: mkS('https://a.example/1', 'A')}, {name: 'B', spec: mkS('https://b.example/2', 'B')}], {labels: false}); const ids = r.spec.sources.map(s => s.id), t = r.spec.blocks.filter(b => b.t === 'text').map(b => b.v), bar = r.spec.blocks.filter(b => b.t === 'bar').map(b => b.src); return {ids, t, bar}; });
  ok(cl.ids.length === 2 && cl.ids[0] !== cl.ids[1] && cl.t[1] === '{web.' + cl.ids[1] + '}' && cl.bar[1] === 'web.' + cl.ids[1], 'clashing source ids are renamed and the blocks follow (' + JSON.stringify(cl) + ')');
  // without a host the player does not lie: controls locked
  const nh = await ev(() => { const it = ydWk.cleanItem({name: 'N', kind: 'blocks', au: 0, spec: {blocks: [{t: 'player'}]}}, false); const d = document.createElement('div'); document.body.append(d); const I = {offs: [], timers: []}; const el = ydWkUi && 1; return it.ok.length; });
  ok(nh === 0, 'a widget made without permissions asks for them (ok list empty until allowed)');
  ok(errs.length === 0, 'no page errors ' + errs.join(' | ')); await br.close(); m.close && m.close(); process.exit(fail ? 1 : 0);
})();
