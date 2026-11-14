// Run: node extras/tests/run-ytpresets-test.js  (Release 1.4 part 31: ready YouTube videos in OWN WALLPAPERS)
const fs = require('fs'); const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer']), CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
(async () => {
  const m = await mock.start({}), br = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const pg = await br.newPage(); await pg.setViewport({width: 1400, height: 1000}); const errs = []; pg.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  await pg.goto(m.url); await sleep(2000);
  const r = await pg.evaluate(async () => { document.querySelector('[data-tab="wallpapers"], .editor-tab[data-tab="scenes"]'); const t = document.querySelector('.subtab[data-sub="mybg"]'); if (t) t.click(); await new Promise(r => setTimeout(r, 400));
    const bs = [...document.querySelectorAll('.mb-yc')]; const ids = bs.map(b => b.dataset.id).filter(Boolean); const b = bs.find(x => x.dataset.id === 'LDU_Txk06tM'); b.querySelector('.mb-yc-main').click(); return {n: bs.length, ids: new Set(ids).size, val: document.getElementById('ytIn').value, rnd: [...document.querySelectorAll('.mb-gh .mini-btn')].length === 2, inl: state.videoPlaylist.items.length}; });
  ok(r.n >= 12 && r.ids === r.n && r.rnd, 'the ready videos are shown, unique, with a random button (' + r.n + ')');
  ok(r.val === 'https://www.youtube.com/watch?v=LDU_Txk06tM', 'a click puts the link into the field');
  ok(r.inl === 1, 'a click also puts the video into the Media Hub list (part 33)');
  // part 33: cards (.mb-yc), random + add-all buttons in the header, a click also adds the video to the Media Hub list
  // the progress panel: it appears at once, it moves, it ends clearly
  const st1 = await pg.evaluate(() => { const pn = document.querySelector('.mb-pg'), vis = e => e && e.offsetParent !== null; return {show: pn.style.display !== 'none', run: pn.classList.contains('run'), spin: (() => { const e = pn.querySelector('.mb-spin'), r = e.getBoundingClientRect(); return getComputedStyle(e).display !== 'none'; })(), ind: pn.querySelector('.mb-pg-bar').classList.contains('ind'), t: pn.querySelector('.mb-pg-t').textContent, lock: document.querySelector('.mb-yg').classList.contains('lock'), busy: document.querySelectorAll('.mb-yc.busy').length, btn: document.getElementById('ytGo').textContent}; });
  ok(st1.show && st1.run && st1.spin && /Crab Rave/.test(st1.t), 'the panel shows at once with a spinner and the video name (' + st1.t + ')');
  ok(st1.ind && st1.lock && st1.busy === 1 && /…$/.test(st1.btn), 'unknown percent = a running stripe; the list is locked, the chosen video is marked, the button says it works');
  await sleep(3200); const st2 = await pg.evaluate(() => ({p: document.querySelector('.mb-pg-p').textContent, n: document.querySelector('.mb-pg-n').textContent}));
  ok(/\d+%/.test(st2.p) && /⏱ 0:0\d/.test(st2.n), 'the percent and the passed time update (' + st2.p + ' ' + st2.n.slice(0, 12) + ')');
  m.S.yt = {st: 'done', pct: 100, msg: '', f: 'bg_1.mp4', title: 'Fake video', note: ''}; await sleep(1800); const st3 = await pg.evaluate(() => { const pn = document.querySelector('.mb-pg'); return {cls: pn.className, lock: document.querySelector('.mb-yg').classList.contains('lock'), t: pn.querySelector('.mb-pg-t').textContent}; });
  ok(/ok/.test(st3.cls) && !st3.lock && /Готово|Done/.test(st3.t), 'it ends with a clear Done and the list is unlocked (' + st3.t + ')');
  ok(errs.length === 0, 'no page errors ' + errs.join(' | ')); await br.close(); m.close && m.close(); process.exit(fail ? 1 : 0);
})();
