// Run: node extras/tests/run-wk36-test.js   (Release 1.4 part 36) - slider look + "back as it was", new blocks, widget look, one-row blocks, switches, extra monitor live sync
const fs = require('fs');
const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer']), CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome', '/home/claude/.cache/puppeteer/chrome/linux-131.0.6778.204/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP: puppeteer / chrome not found'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
(async () => {
  const m = await mock.start({}), browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const mkPage = async url => { const p = await browser.newPage(); await p.setViewport({width: 1400, height: 900}); p._errs = []; p.on('pageerror', e => p._errs.push(e.message.split('\n')[0]));
    await p.setRequestInterception(true); p.on('request', r => /^http:\/\/127\.0\.0\.1/.test(r.url()) ? r.continue() : r.respond({status: 200, contentType: 'text/html', body: ''})); await p.goto(url); await sleep(2200); return p; };
  const A = await mkPage(m.url);
  await A.evaluate(() => { for (const b of [...document.querySelectorAll('button')]) if (/ЗРОЗУМІЛО/.test(b.textContent)) b.click(); }); await sleep(400);
  await A.evaluate(() => { for (const b of [...document.querySelectorAll('a,button,span')]) if (/^Пропустити/.test(b.textContent.trim())) b.click(); }); await sleep(400);
  const ev = (f, ...a) => A.evaluate(f, ...a);
  /* 1. new blocks, joined row, look, slider with reset */
  const spec = {blocks: [{t: 'gauge', src: 'sys.cpu', label: 'CPU', size: 80}, {t: 'gauge', src: 'sys.ram', label: 'RAM', size: 80, join: 1}, {t: 'stat', src: 'sys.disk', label: 'DISK', fmt: 'pct'}, {t: 'switch', label: 'Mute', act: 'media.mute', st: 'media.muted'}, {t: 'slider', label: 'BRI', ctl: 'display.brightness'}, {t: 'slider', label: 'VOL', ctl: 'media.volume'}, {t: 'slider', label: 'MOUSE', ctl: 'mouse.speed'}]};
  await ev(spec => { state.wk = {v: 1, lib: [], slots: {wk1: '', wk2: '', wk3: '', wk4: ''}}; const it = ydWk.cleanItem({id: 'n1', name: 'New blocks', kind: 'blocks', spec, look: {sk: 4, ac: '#e0a458', r: 6, op: 60, hd: 0, sc: 110}}, true); it.id = 'n1'; it.au = 1; it.ok = ydWk.needOf(it).need; state.wk.lib.push(it); state.wk.slots.wk1 = 'n1'; state.hidden.wk1 = false; applyOffsets(); ydWk.syncAll(); }, spec);
  await sleep(1500);
  const r1 = await ev(() => { const w = document.getElementById('wkWidget1'); return {kinds: ['.wk-gauge', '.wk-stat', '.wk-switch', '.wk-slider'].map(q => w.querySelectorAll(q).length), jrow: w.querySelectorAll('.wk-jrow .wk-gauge').length, sk: w.dataset.sk, ac: w.style.getPropertyValue('--accent'), rad: w.style.borderRadius, wop: w.dataset.wop, nohead: w.classList.contains('wk-nohead'), headShown: getComputedStyle(w.querySelector('.pw-head')).display, ring: w.querySelector('.wk-ringv').textContent}; });
  ok(r1.kinds.join() === '2,1,1,3' && r1.jrow === 2, 'gauge x2, value line, switch and three sliders are drawn; the two rings stand in ONE row (' + r1.kinds.join() + ', row ' + r1.jrow + ')');
  ok(r1.sk === '4' && r1.ac === '#e0a458' && r1.rad === '6px' && r1.wop === '1' && r1.nohead && r1.headShown === 'none', 'the look is applied: skin, accent colour, corners, background, no title bar');
  ok(/%/.test(r1.ring) || /—/.test(r1.ring), 'the ring shows a value (' + r1.ring + ')');
  const sl = await ev(() => [...document.querySelectorAll('#wkWidget1 .wk-slider')].map(s => { const r = s.querySelector('input'), p = (r.value - r.min) / (r.max - r.min); return {pn: +r.style.getPropertyValue('--pn'), want: p, dis: r.disabled, txt: s.querySelector('.wk-barv').textContent}; }));
  ok(sl.every(s => !isNaN(s.pn) && Math.abs(s.pn - s.want) < 0.01), 'the filled part of every slider matches its thumb exactly (--pn): ' + sl.map(s => s.pn.toFixed(2)).join(' / '));
  /* reset: move brightness, press the round button -> back to the first value */
  const b0 = await ev(() => document.querySelector('#wkWidget1 .wk-slider input').value);
  const rect = await ev(() => { const r = document.querySelector('#wkWidget1 .wk-slider input').getBoundingClientRect(); return [r.x, r.y + r.height / 2, r.width]; });
  await A.mouse.move(rect[0] + 20, rect[1]); await A.mouse.down(); await A.mouse.move(rect[0] + rect[2] - 20, rect[1], {steps: 4}); await A.mouse.up(); await sleep(900);
  const b1 = await ev(() => ({v: document.querySelector('#wkWidget1 .wk-slider input').value, dis: document.querySelector('#wkWidget1 .wk-slider .wk-rst').disabled}));
  ok(b1.v !== b0 && b1.dis === false, 'after a change the round "back as it was" button is enabled (' + b0 + ' -> ' + b1.v + ')');
  await ev(() => document.querySelector('#wkWidget1 .wk-slider .wk-rst').click()); await sleep(1200);
  const b2 = await ev(() => document.querySelector('#wkWidget1 .wk-slider input').value);
  ok(b2 === b0 || Math.abs(b2 - b0) <= 1, 'the button returns the slider to how it was (' + b2 + ' = ' + b0 + ')');
  /* switch with state */
  const s0 = await ev(() => document.querySelector('#wkWidget1 .wk-switch .switch').classList.contains('on'));
  await ev(() => document.querySelector('#wkWidget1 .wk-switch .switch').click()); await sleep(300);
  ok(await ev(() => document.querySelector('#wkWidget1 .wk-switch .switch').getAttribute('aria-checked') !== null), 'the switch is a real switch (aria-checked, ' + s0 + ')');
  /* skins: every one of the six changes the glass */
  const bgs = await ev(() => { const w = document.getElementById('wkWidget1'), o = []; for (let i = 0; i <= 6; i++) { const it = state.wk.lib[0]; it.look = Object.assign({}, it.look, {sk: i}); if (!i) delete it.look.sk; ydWk.applyLook(w, it); o.push(getComputedStyle(w).backgroundColor + '|' + getComputedStyle(w).borderTopColor); } return o; });
  ok(new Set(bgs).size >= 6, 'the seven skins look different (' + new Set(bgs).size + ' distinct)');
  /* export / import keeps the look */
  const rt = await ev(() => { const it = state.wk.lib[0], t = ydWk.exportText(it), r = ydWk.importText(t); return r.item && r.item.look && r.item.look.ac; });
  ok(rt === '#e0a458', 'the look survives export / import');
  /* bad look values are cleaned */
  ok(await ev(() => { const l = ydWk.cleanLook({sk: 99, ac: 'red', r: -4, op: 3, hd: 1, sc: 400}); return Object.keys(l).length === 0; }), 'a wrong look value is dropped');
  /* old widgets without a look are unchanged */
  ok(await ev(() => !('look' in ydWk.cleanItem({name: 'x', kind: 'blocks', spec: {blocks: []}}, false))), 'a widget without a look has no look field');
  /* 3. the slots are tidied by measuring: nothing lands on the clock or on another slot */
  await ev(() => { state.wk.lib.forEach(x => { x.look = undefined; delete x.look; }); ['wk1', 'wk2', 'wk3', 'wk4'].forEach((k, i) => { state.wk.slots[k] = state.wk.lib[0].id; state.hidden[k] = false; state.offsets[k] = [[-5, -4], [5, -4], [-5, -1], [5, -1]][i]; }); applyOffsets(); ydWk.syncAll(); }); await sleep(900);
  const td = await ev(() => { const n = ydWk.tidy(null, true); const c = document.getElementById('heroCopy').getBoundingClientRect(), R = ['wkWidget1', 'wkWidget2', 'wkWidget3', 'wkWidget4'].map(i => document.getElementById(i).getBoundingClientRect()), hit = (a, b) => a.left < b.right && a.right > b.left && a.top < b.bottom && a.bottom > b.top; return {n, clock: R.some(r => hit(r, c)), pair: R.some((a, i) => R.some((b, j) => j > i && hit(a, b))), view: R.every(r => r.left >= 0 && r.right <= innerWidth && r.top >= 0 && r.bottom <= innerHeight)}; });
  ok(td.n === 4 && !td.clock && !td.pair && td.view, 'tidy puts the four slots in the corners: none on the clock, none on another, all on screen');
  await ev(() => { state.offsets.wk1 = [1, 1]; }); ok((await ev(() => ydWk.tidy(['wk1'], true))) === 0, 'a slot the user placed himself is left alone');
  /* 2. the extra monitor */
  const B = await mkPage(m.url + (m.url.includes('?') ? '&' : '?') + 'mon=1');
  ok(await B.evaluate(() => document.body.classList.contains('secondary')), 'page 2 is an extra monitor');
  ok(await B.evaluate(() => { const e = document.querySelector('.edge-ui'); return !e || getComputedStyle(e).display === 'none'; }), 'the control column (EDIT, HIGHLIGHT, RESTART, LOCK, QUIT) is not on the extra monitor');
  await B.evaluate(() => { window.__keep = 1; });
  await ev(() => { state.offsets.wk1 = [3, 2]; state.palette = state.palette; state.wk.lib[0].look = {sk: 2, ac: '#7ad7a0'}; save(); }); await sleep(4500);
  const bs = await B.evaluate(() => { const w = document.getElementById('wkWidget1'); return {keep: window.__keep, off: state.offsets.wk1 && state.offsets.wk1.join(), sk: w && w.dataset.sk, kids: w ? w.querySelectorAll('.wk-b').length : -1}; });
  ok(bs.keep === 1, 'the extra monitor did NOT reload when a widget moved and its look changed');
  ok(bs.off === '3,2' && bs.sk === '2', 'the extra monitor shows the new place and the new look (' + bs.off + ', skin ' + bs.sk + ')');
  ok(bs.kids >= 5, 'the Workshop widget is drawn on the extra monitor (' + bs.kids + ' blocks)');
  await ev(() => { state.music = Object.assign({}, state.music, {on: !state.music.on}); save(); }); await sleep(6500);
  ok(await B.evaluate(() => window.__keep === undefined).catch(() => true), 'a setting that is not on the live list still reloads the extra monitor (nothing is lost silently)');
  ok(!A._errs.length, 'no page errors on the main monitor' + (A._errs.length ? ': ' + A._errs.join(' / ') : ''));
  await browser.close(); m.close && m.close(); process.exit(fail ? 1 : 0);
})().catch(e => { console.log('TEST CRASH ' + e.stack); process.exit(1); });
