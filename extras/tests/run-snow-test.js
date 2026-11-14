// Run: node extras/tests/run-snow-test.js   (real headless Chromium + extras/tests/mock-host.js; Release 1.4 part 25)
// Needs puppeteer: PUPPETEER=<path to the puppeteer package>  CHROME=<path to chrome>  (the defaults are tried, see below)
// Checks the SNOW tab and the snow over the desktop: off by default, the tab in the LOOK group, the switch, the amount / presets, the canvas (no mouse), snowdrifts on the widgets,
// sleeping under a fullscreen window, HIDE widgets, a restart, the live update of an extra monitor.
const fs = require('fs'), path = require('path');
const first = a => a.find(p => p && fs.existsSync(p));
const PPT = first([process.env.PUPPETEER, '/opt/npm-tools/node_modules/puppeteer', '/home/claude/.npm-global/lib/node_modules/@mermaid-js/mermaid-cli/node_modules/puppeteer']);
const CHROME = first([process.env.CHROME, '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome', '/home/claude/.cache/puppeteer/chrome/linux-131.0.6778.204/chrome-linux64/chrome']);
if (!PPT || !CHROME) { console.log('SKIP: puppeteer / chrome not found (set PUPPETEER and CHROME)'); process.exit(0); }
const puppeteer = require(PPT), mock = require('./mock-host'), sleep = ms => new Promise(r => setTimeout(r, ms));
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
const YT1 = 'https://www.youtube.com/watch?v=dQw4w9WgXcQ', YT2 = 'https://youtu.be/9bZkp7q19f0', SP = 'https://open.spotify.com/track/4uLU6hMCjMI75M1A2tKUQC', SC = 'https://soundcloud.com/artist/track-name';
const SEARCH = 'https://music.youtube.com/search?q=' + encodeURIComponent('Some Track Some Artist');
const MP4A = 'https://cdn.example.com/a.mp4', MP4B = 'https://cdn.example.com/b.webm';
(async () => {
  const m = await mock.start({musicHosts: ['youtube.com', 'youtu.be', 'spotify.com', 'soundcloud.com']});
  const browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu', '--autoplay-policy=no-user-gesture-required']});
  const page = await browser.newPage(); await page.setViewport({width: 1400, height: 1000});
  const errs = [], missing = [], oem = []; page.on('pageerror', e => errs.push(e.message.split('\n')[0]));
  page.on('response', r => { if (r.status() === 404 && !/\/__|favicon\.ico/.test(r.url())) missing.push(r.url()); });
  await page.setRequestInterception(true);   // no internet is needed: the frames / videos get an empty page
  page.on('request', r => /^http:\/\/127\.0\.0\.1/.test(r.url()) ? r.continue() : /^https:\/\/www\.youtube\.com\/oembed/.test(r.url()) ? (oem.push(r.url()), r.respond({status: 200, contentType: 'application/json', headers: {'access-control-allow-origin': '*'}, body: JSON.stringify({title: 'Never Gonna Give You Up', author_name: 'Rick Astley', thumbnail_url: 'https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg'})})) : r.respond({status: 200, contentType: r.resourceType() === 'script' ? 'text/javascript' : r.resourceType() === 'stylesheet' ? 'text/css' : 'text/html', body: r.resourceType() === 'document' || r.resourceType() === 'subdocument' ? '<html></html>' : ''}));
  const boot = async () => { await page.goto(m.url); await sleep(2200); };
  await boot();

  const ev = (f, ...a) => page.evaluate(f, ...a);
  await ev(() => { for (const b of [...document.querySelectorAll('button')]) if (/ЗРОЗУМІЛО|Пропустити/.test(b.textContent)) b.click(); }); await sleep(500);
  ok((await ev(() => !document.getElementById('snowCanvas') && state.snow.on === 0)), 'snow is OFF by default: no canvas');
  const tb = await ev(() => { const t = document.querySelector('.editor-tab[data-tab="snow"]'); return {has: !!t, prev: t && t.previousElementSibling ? t.previousElementSibling.dataset.tab : '', ic: t ? getComputedStyle(t, '::before').maskImage !== 'none' || getComputedStyle(t, '::before').webkitMaskImage !== 'none' : false, name: t ? t.textContent : ''}; });
  ok(tb.has && tb.prev === 'effects' && tb.name === 'СНІГ', 'the SNOW tab is in the LOOK group, right after the effects (' + tb.prev + ', ' + tb.name + ')');
  await ev(() => document.querySelector('.editor-tab[data-tab="snow"]').click()); await sleep(300);
  ok((await ev(() => document.querySelectorAll('#snowTabRoot .tw-range').length)) === 5 && (await ev(() => document.querySelectorAll('#snowTabRoot .sn-pre button').length)) === 4, 'the tab has 4 quick settings and 5 sliders');
  await ev(() => document.querySelector('#snowTabRoot .switch').click()); await sleep(600);
  let si = await ev(() => ({info: ydSnowInfo(), on: state.snow.on, cv: (() => { const c = document.getElementById('snowCanvas'); if (!c) return null; const s = getComputedStyle(c); return {w: c.width, h: c.height, pe: s.pointerEvents, z: s.zIndex, pos: s.position}; })(), iw: innerWidth, ih: innerHeight}));
  ok(si.on === 1 && si.info.on && si.cv && si.cv.w === si.iw && si.cv.h === si.ih, 'the switch turns the snow on: a canvas over the whole screen');
  ok(si.cv && si.cv.pe === 'none' && si.cv.z === '8' && si.cv.pos === 'fixed', 'the canvas takes no mouse and lies above the widgets (z 8), below the edge buttons');
  ok(si.info.flakes <= 142 && si.info.flakes >= 57 && si.info.frames > 3, 'amount 50% = flakes for this screen size, 142 at most (' + si.info.flakes + '), frames are drawn (' + si.info.frames + ')');
  await ev(() => { const r = document.querySelectorAll('#snowTabRoot .tw-range')[0]; r.value = 100; r.dispatchEvent(new Event('input')); r.dispatchEvent(new Event('change')); }); await sleep(400);
  ok((await ev(() => ydSnowInfo().flakes)) <= 284 && (await ev(() => ydSnowInfo().flakes)) >= 113 && (await ev(() => state.snow.n)) === 100, 'the amount slider changes the number of flakes at once (up to 284, fewer only if the machine is slow)');
  await ev(() => { const r = document.querySelectorAll('#snowTabRoot .tw-range')[0]; r.value = 1; r.dispatchEvent(new Event('input')); }); await sleep(300);
  ok((await ev(() => ydSnowInfo().flakes)) === 6, 'and the least amount is a few flakes (6)');
  await ev(() => [...document.querySelectorAll('#snowTabRoot .sn-pre button')].find(b => b.dataset.k === 'storm').click()); await sleep(300);
  const pr = await ev(() => ({s: JSON.stringify(state.snow), act: [...document.querySelectorAll('#snowTabRoot .sn-pre button')].filter(b => b.classList.contains('active')).map(b => b.dataset.k).join()}));
  ok(JSON.parse(pr.s).n === 100 && JSON.parse(pr.s).wd === 70 && JSON.parse(pr.s).sp === 90 && JSON.parse(pr.s).on === 1 && pr.act === 'storm', 'a quick setting (Blizzard) sets everything at once and is marked (' + pr.act + ')');
  await ev(() => { state.hidden = state.hidden || {}; state.hidden.mediaHub = false; const w = document.getElementById('mediaHubWidget'); w.hidden = false; w.classList.remove('hidden-element'); w.style.display = 'flex'; if (typeof applyAll === 'function') try { applyAll(); } catch (_) {} });
  await sleep(9000);
  const dr = await ev(() => ydSnowInfo());
  ok(dr.caps > 0 && dr.drift > 2, 'snow lies on the widgets: snowdrifts grew on ' + dr.caps + ' widgets (' + dr.drift.toFixed(1) + ' px in total)');
  ok(await ev(() => ydSnowInfo().of('heroCopy')) > 0, 'snow lies on the clock too (part 33)');
  const hub1 = await ev(() => ydSnowInfo().of('mediaHubWidget'));
  await ev(() => { const w = document.getElementById('mediaHubWidget'); w.style.marginLeft = '40px'; }); await sleep(1400);
  const dr2 = await ev(() => ydSnowInfo()), hub2 = await ev(() => ydSnowInfo().of('mediaHubWidget'));
  ok(hub1 > 0 && hub2 < hub1, 'a widget that was moved loses its snowdrift (' + hub1.toFixed(1) + ' -> ' + hub2.toFixed(1) + ')');
  const dBefore = await ev(() => ydSnowInfo().drift);
  await ev(() => { document.querySelector('#snowTabRoot .sn-btns button').click(); }); await sleep(120);
  const dAfter = await ev(() => ydSnowInfo().drift);
  ok(dBefore > 20 && dAfter < dBefore * 0.2, '"Clear the drifts" empties them (' + dBefore.toFixed(0) + ' -> ' + dAfter.toFixed(0) + ')');
  await ev(() => { document.getElementById('wxHide').click(); }); await sleep(1500);
  ok((await ev(() => ydSnowInfo().caps)) === 0, 'HIDE widgets: no widget, no snowdrift');
  await ev(() => { document.getElementById('wxHide').click(); }); await sleep(1200);
  ok((await ev(() => ydSnowInfo().caps)) > 0, 'SHOW: they can hold snow again');
  const sw = await ev(() => [...document.querySelectorAll('#snowTabRoot .switch')][1].click()); await sleep(900);
  ok((await ev(() => ydSnowInfo().caps)) === 0 && (await ev(() => state.snow.lay)) === 0, 'the "lies on the widgets" switch off: no snowdrifts');
  await ev(() => [...document.querySelectorAll('#snowTabRoot .switch')][1].click()); await sleep(300);
  // sleeps under a fullscreen window
  await ev(() => document.documentElement.classList.add('yd-paused')); await sleep(300);
  const f0 = await ev(() => ydSnowInfo().frames); await sleep(600); const f1 = await ev(() => ydSnowInfo().frames);
  ok(f1 === f0, 'a fullscreen window over the wallpaper (yd-paused): nothing is drawn (' + f0 + ' -> ' + f1 + ')');
  await ev(() => document.documentElement.classList.remove('yd-paused')); await sleep(600);
  ok((await ev(() => ydSnowInfo().frames)) > f1, 'and it goes on afterwards');
  // restart
  await sleep(1200); await boot(); await sleep(500);
  const rs = await ev(() => ({on: state.snow.on, n: state.snow.n, wd: state.snow.wd, cv: !!document.getElementById('snowCanvas')}));
  ok(rs.on === 1 && rs.n === 100 && rs.wd === 70 && rs.cv, 'after a restart the snow is still on, with the same settings');
  // an extra monitor
  ok((await ev(() => snowLive(JSON.stringify({snow: {on: 0, n: 20, sz: 30, sp: 30, wd: 0, op: 80, lay: 1}})))) === true && !(await ev(() => document.getElementById('snowCanvas'))) && (await ev(() => state.snow.n)) === 20, 'an extra monitor gets "off" live (no reload)');
  ok((await ev(() => snowLive(JSON.stringify({snow: {on: 1, n: 999, sz: -5, sp: 'x', wd: 500, op: 5, lay: 0}})))) === true && JSON.stringify(await ev(() => state.snow)) === JSON.stringify({on: 1, n: 100, sz: 0, sp: 45, wd: 100, op: 20, lay: 0}), 'wrong values from the settings file are clamped (never a crash)');
  await ev(() => [...document.querySelectorAll('#snowTabRoot .mini-btn')].find(b => /Скинути/.test(b.textContent)).click()); await sleep(300);
  ok(JSON.stringify(await ev(() => state.snow)) === JSON.stringify({on: 1, n: 50, sz: 45, sp: 45, wd: 15, op: 85, lay: 1}), '"Reset the settings" brings the defaults back and keeps the snow on');
  ok(missing.length === 0, 'no missing files (404)' + (missing.length ? ': ' + missing.join(', ') : ''));
  ok(errs.length === 0, 'no page errors' + (errs.length ? ': ' + errs.slice(0, 3).join(' | ') : ''));
  await browser.close(); m.srv.close(); process.exit(fail ? 1 : 0);
})().catch(e => { console.log('TEST CRASH', e.message); process.exit(2); });
