// Run: node extras/tests/run-ui10-test.js   (Release 1.4 part 34) - settings window layouts, clock highlight frame, Workshop slots not piled up
const fs = require('fs');
const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer', '/home/claude/.npm-global/lib/node_modules/@mermaid-js/mermaid-cli/node_modules/puppeteer']);
const CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome', '/home/claude/.cache/puppeteer/chrome/linux-131.0.6778.204/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP: puppeteer / chrome not found'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
(async () => {
  const m = await mock.start({}), browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const page = await browser.newPage(); await page.setViewport({width: 1400, height: 900});
  const errs = []; page.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  await page.setRequestInterception(true); page.on('request', r => /^http:\/\/127\.0\.0\.1/.test(r.url()) ? r.continue() : r.respond({status: 200, contentType: 'text/html', body: ''}));
  await page.goto(m.url); await sleep(2200);
  await page.evaluate(() => { for (const b of [...document.querySelectorAll('button')]) if (/ЗРОЗУМІЛО/.test(b.textContent)) b.click(); }); await sleep(400);
  await page.evaluate(() => { for (const b of [...document.querySelectorAll('a,button,span')]) if (/^Пропустити/.test(b.textContent.trim())) b.click(); }); await sleep(400);
  const ev = (f, ...a) => page.evaluate(f, ...a);
  /* 1. layouts */
  await ev(() => document.getElementById('openEditor').click()); await sleep(800);
  await ev(() => document.querySelector('.editor-tab[data-tab="edwin"]').click()); await sleep(400);
  ok(await ev(() => document.querySelectorAll('.ed-ly').length === 9 && document.querySelector('.editor-shell').dataset.edlay === '0'), 'nine layouts are offered, the classic one (0) is the start');
  for (let i = 0; i < 9; i++) {
    await ev(i => document.querySelectorAll('.ed-ly')[i].click(), i); await sleep(250);
    const r = await ev(() => { const sh = document.querySelector('.editor-shell'), sr = sh.getBoundingClientRect(), pg = document.querySelector('.editor-pages').getBoundingClientRect(), vis = [...document.querySelectorAll('.editor-tab')].filter(b => getComputedStyle(b).display !== 'none');
      return {ly: state.ed.ly, attr: sh.dataset.edlay, pageW: Math.round(pg.width), pageH: Math.round(pg.height), inside: pg.left >= sr.left - 1 && pg.right <= sr.right + 1 && pg.bottom <= sr.bottom + 1, tabs: vis.length}; });
    ok(r.ly === i && r.attr === String(i) && r.pageW > 400 && r.pageH > 250 && r.inside, 'layout ' + i + ': stored, applied, the page is big enough and inside the window (' + r.pageW + 'x' + r.pageH + ')');
  }
  /* every layout still switches tabs */
  for (const i of [0, 1, 2, 3, 4, 5, 6, 7, 8]) {
    await ev(i => { state.ed.ly = i; edLayApply(); document.querySelector('.editor-tab[data-tab="edwin"]').click(); }, i); await sleep(150);
    if (i === 7) await ev(() => document.querySelector('.ed-cur').click());
    if (i !== 8) { await page.evaluate(() => document.querySelector('.editor-tab[data-tab="clock"]').click()); } else { await ev(() => document.querySelectorAll('.ed-np')[1].click()); }
    await sleep(150);
    ok(await ev(() => document.querySelector('.editor-page.active') && document.querySelector('.editor-page.active').dataset.page !== 'edwin'), 'layout ' + i + ': another tab can be opened' + (i === 8 ? ' with the arrow' : ''));
  }
  await ev(() => { state.ed.ly = 7; edLayApply(); }); await sleep(100);
  await ev(() => document.querySelector('.ed-cur').click()); await sleep(250);
  ok(await ev(() => document.querySelector('.editor-shell').classList.contains('ed-menu-open') && getComputedStyle(document.querySelector('.editor-tabs')).visibility === 'visible'), 'MENU: the button opens the grid of tabs');
  await ev(() => document.querySelector('.editor-tab[data-tab="music"]').click()); await sleep(250);
  ok(await ev(() => !document.querySelector('.editor-shell').classList.contains('ed-menu-open') && document.querySelector('.editor-page.active').dataset.page === 'music'), 'MENU: choosing a tab opens it and closes the grid');
  await ev(() => { state.ed.ly = 8; edLayApply(); }); await sleep(100);
  const before = await ev(() => document.querySelector('.editor-page.active').dataset.page);
  await ev(() => document.querySelectorAll('.ed-np')[1].click()); await sleep(200);
  ok((await ev(() => document.querySelector('.editor-page.active').dataset.page)) !== before && (await ev(() => document.querySelector('.ed-cur span').textContent.length > 0)), 'PAGER: the arrow goes to the next tab and the name follows');
  /* a bad stored value falls back to the classic layout */
  await ev(() => { state.ed.ly = 99; edLayApply(); }); ok((await ev(() => document.querySelector('.editor-shell').dataset.edlay)) === '0', 'a wrong stored layout number falls back to 0');
  await ev(() => { state.ed.ly = 0; edLayApply(); document.getElementById('closeEditor').click(); }); await sleep(600);
  /* 2. clock highlight: ONE frame that sits on the clock box */
  const hl = await ev(() => { document.documentElement.classList.add('yd-wemph'); const h = document.getElementById('heroCopy'), hr = h.getBoundingClientRect(), b = getComputedStyle(h, '::before'); return {pos: b.position, inset: [b.top, b.left, b.right, b.bottom].join(','), rad: b.borderTopLeftRadius, own: getComputedStyle(h).borderTopLeftRadius, w: b.width, hw: Math.round(hr.width)}; });
  ok(hl.rad === hl.own && /^-?1px,-?1px,-?1px,-?1px$/.test(hl.inset), 'HIGHLIGHT: the frame sits exactly on the clock box with its own corner radius (' + hl.inset + ', ' + hl.rad + ')');
  /* 3. the four Workshop slots start in different places */
  const sp = await ev(() => { state.hidden.wk1 = state.hidden.wk2 = state.hidden.wk3 = state.hidden.wk4 = false; return ['wk1', 'wk2', 'wk3', 'wk4'].map(k => state.offsets[k].join(',')); });
  ok(new Set(sp).size === 4 && !sp.includes('0,0'), 'the four Workshop slots do not pile up on one spot (' + sp.join(' | ') + ')');
  /* 4. Workshop (part 35): templates with a live picture, one press to the desktop, nothing runs while the page is not shown */
  ok((await ev(() => document.querySelectorAll('.wk-tpl-pv .wk-pvw').length)) === 0, 'Workshop pictures do not run while the Workshop page is not on screen');
  await ev(() => document.getElementById('openEditor').click()); await sleep(600);
  await ev(() => document.querySelector('.editor-tab[data-tab="workshop"]').click()); await sleep(500);
  await ev(() => [...document.querySelectorAll('.wk-navb')][1].click()); await sleep(900);
  ok((await ev(() => document.querySelectorAll('.wk-tpl-pv .wk-pvw').length)) >= 8 && (await ev(() => document.querySelector('.wk-tpl-pv').inert === true)), 'template tiles show a live picture, and the picture is inert');
  await ev(() => document.querySelector('.wk-tpl[data-tpl="bright"] .wk-tpl-go').click()); await sleep(600);
  const q = await ev(() => ({s: state.wk.slots.wk1, n: (state.wk.lib.find(x => x.id === state.wk.slots.wk1) || {}).name, h: state.hidden.wk1}));
  ok(q.s && q.n === 'Яскравість і миша' && q.h === false, 'one press on "To desktop" adds the widget AND puts it into the first free slot (' + q.n + ')');
  await ev(() => document.querySelector('.editor-tab[data-tab="edwin"]').click()); await sleep(300);
  ok(!(await ev(() => Object.keys(ydWk.instances).some(k => k.startsWith('tp')))), 'leaving the Workshop page stops the pictures (no running instance)');
  await ev(() => document.getElementById('closeEditor').click()); await sleep(300);
  ok(!errs.length, 'no page errors' + (errs.length ? ': ' + errs.join(' / ') : ''));
  await browser.close(); m.close && m.close(); process.exit(fail ? 1 : 0);
})().catch(e => { console.log('TEST CRASH ' + e.stack); process.exit(1); });
