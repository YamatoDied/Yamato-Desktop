// Run: node extras/tests/run-widgets-test.js   (part 46: arena winner wired in + the two extra-widget groups; real headless Chromium)
const fs = require('fs'), path = require('path');
const PPT = process.env.PUPPETEER || '/home/claude/.npm-global/lib/node_modules/@mermaid-js/mermaid-cli/node_modules/puppeteer';
const CHROME = process.env.CHROME || '/home/claude/.cache/puppeteer/chrome/linux-131.0.6778.204/chrome-linux64/chrome';
const puppeteer = require(PPT), sleep = ms => new Promise(r => setTimeout(r, ms));
const APP = 'file://' + path.join(__dirname, '..', '..', 'app', 'index.html').split(path.sep).map(encodeURIComponent).join('/').replace('%3A', ':');
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
(async () => {
  const browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const page = await browser.newPage(); await page.setViewport({width: 1400, height: 900});
  const errs = []; page.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  await page.goto(APP); await sleep(2200);
  await page.evaluate(() => { [...document.querySelectorAll('button,a')].find(x => /^Пропустити$|^Skip$|ЗРОЗУМІЛО|Got it/i.test(x.textContent.trim()))?.click(); }); await sleep(300);
  await page.evaluate(() => { [...document.querySelectorAll('button,a')].find(x => /^Пропустити$|^Skip$/i.test(x.textContent.trim()))?.click(); }); await sleep(300);
  const w = await page.evaluate(() => window.ydWopt);
  ok(w && w.progress && w.notes && w.system && w.music, 'all 4 arena-winner widgets passed their self-test and are on: ' + JSON.stringify(w));
  const html = await page.evaluate(() => document.documentElement.className);
  ok(/wopt-bars-p/.test(html) && /wopt-bars-s/.test(html), 'bars switched to transform mode');
  // progress: the shown numbers equal the real time
  const pr = await page.evaluate(() => { const n = new Date(), s = new Date(n.getFullYear(), n.getMonth(), n.getDate()), e = new Date(n.getFullYear(), n.getMonth(), n.getDate() + 1), v = (n - s) / (e - s) * 100; return {shown: parseFloat(document.getElementById('dayPct').textContent), real: v, tf: document.getElementById('dayBar').style.transform, w: getComputedStyle(document.getElementById('dayBar')).width, bw: getComputedStyle(document.getElementById('dayBar').parentElement).width}; });
  ok(Math.abs(pr.shown - pr.real) < 0.05, 'day progress shows the real time (' + pr.shown + ' vs ' + pr.real.toFixed(2) + ')');
  ok(/scaleX/.test(pr.tf) && pr.w === pr.bw, 'day bar is full width + scaleX (' + pr.tf + ')');
  const h1 = await page.evaluate(() => document.getElementById('dayPct').textContent); await sleep(2100);
  const y = await page.evaluate(() => document.getElementById('dayCounter').textContent); ok(/^DAY \d+ \/ 36[56]$/.test(y), 'day counter ok: ' + y);
  // notes
  const nm = await page.evaluate(() => [noteMarkdown('**a** <b>'), noteMarkdown('{s20}x{/}')]); ok(nm[0] === '<strong>a</strong> &lt;b&gt;' && /^<span style="font-size:20px/.test(nm[1]), 'noteMarkdown works and escapes html');
  // language switch must still update the clock card texts
  await page.evaluate(() => document.getElementById('uiEN') && document.getElementById('uiEN').click()); await sleep(400);
  // widget tab groups
  await page.evaluate(() => document.querySelector('.open-editor, #editBtn')?.click()); await sleep(600);
  await page.evaluate(() => document.querySelector('.editor-tab[data-tab="widgets"]')?.click()); await sleep(700);
  const g = await page.evaluate(() => { const r = document.querySelector('.editor-page.active[data-page="widgets"]'); if (!r) return null; const it = [...r.querySelectorAll('.ed-group, .layout-card[data-wkey]')].filter(e => e.offsetParent !== null).map(e => ({k: e.dataset.wkey || e.className.replace(/.*ed-(g\w+).*/, '$1'), o: +getComputedStyle(e).order, tx: e.classList.contains('ed-group') ? e.textContent : ''})); return it; });
  ok(!!g, 'widgets tab opens'); const ks = (g || []).slice().sort((a, b) => a.o - b.o).map(x => x.k);   // visual order = CSS order
  console.log('     order:', ks.join(' '));
  const pos = k => ks.indexOf(k), inOrder = a => { const p = a.map(pos).filter(i => i >= 0); return p.length >= 2 && p.every((v, i) => !i || v > p[i - 1]); };   // sysPanel / aiPanel exist only with the Windows host
  ok(inOrder(['g1', 'notesPanel', 'progressPanel', 'sysPanel', 'mediaPanel', 'musicw', 'gx']), 'standard group in order, before the daily group');
  ok(inOrder(['gx', 'timer', 'daily', 'calc', 'pct', 'gy']), 'DAILY group: timer, tasks, calculator, battery');
  ok(inOrder(['gy', 'weather', 'aiPanel', 'mining', 'chaos', 'g2']), 'ONLINE & SPECIAL group: weather, AI, mining, chaos');
  const labels = (g || []).filter(x => x.tx).map(x => x.tx); console.log('     headings:', labels.join(' | '));
  ok(labels.some(l => /DAILY WIDGETS/.test(l)) && labels.some(l => /ONLINE & SPECIAL/.test(l)), 'EN headings of both groups');
  ok(errs.length === 0, 'no JS errors' + (errs.length ? ': ' + errs.slice(0, 3).join(' | ') : ''));
  await browser.close(); process.exit(fail ? 1 : 0);
})().catch(e => { console.error(e); process.exit(2); });
