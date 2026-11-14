// Run: node extras/tests/run-weimport-test.js   (Release 1.4 part 5: Wallpaper Engine import; real headless Chromium + mock-we.js; needs ffmpeg for the video fixture)
const fs = require('fs'), path = require('path'), os = require('os'), cp = require('child_process');
const PPT = process.env.PUPPETEER || '/opt/npm-tools/node_modules/puppeteer';
const CHROME = process.env.CHROME || '/opt/pw-browsers/chromium-1243/chrome-linux64/chrome';
const puppeteer = require(PPT), sleep = ms => new Promise(r => setTimeout(r, ms)), {start} = require('./mock-we.js');
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
const SHOT = process.env.SHOT_DIR || '';

function fixtures() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'yd-lib-')), w = (d, f, t) => { fs.mkdirSync(path.join(root, d, path.dirname(f)), {recursive: true}); fs.writeFileSync(path.join(root, d, f), t); };
  const ff = (args, out) => cp.spawnSync('ffmpeg', ['-y', '-loglevel', 'error'].concat(args, [out]));
  // 1) video wallpaper
  w('1001', 'project.json', JSON.stringify({title: 'Test Video', type: 'video', file: 'video.webm', preview: 'preview.gif', workshopid: '1001'}));
  ff(['-f', 'lavfi', '-i', 'testsrc=size=320x180:rate=10:duration=1', '-c:v', 'libvpx', '-b:v', '200k'], path.join(root, '1001', 'video.webm'));
  ff(['-f', 'lavfi', '-i', 'testsrc=size=160x90:rate=5:duration=1'], path.join(root, '1001', 'preview.gif'));
  // 2) web wallpaper with properties, sound, storage, a data file and files that must NOT travel
  w('1002', 'project.json', JSON.stringify({title: 'Test Web', type: 'web', file: 'index.html', preview: 'preview.png', general: {localization: {'en-us': {ui_speed: 'Speed of things'}}, properties: {
    speed: {type: 'slider', text: 'ui_speed', value: 5, min: 0, max: 10, step: 1, order: 1}, glow: {type: 'bool', text: 'Glow', value: true, order: 2}, tint: {type: 'color', text: 'Tint', value: '0.2 0.4 0.8', order: 3},
    mode: {type: 'combo', text: 'Mode', value: 'a', options: [{label: 'Alpha', value: 'a'}, {label: 'Beta', value: 'b'}], order: 4}, msg: {type: 'textinput', text: 'Message', value: 'hi', order: 5}, note: {type: 'text', text: 'just a label', order: 6}}}}));
  w('1002', 'index.html', `<!doctype html><html><head><meta charset="utf-8"><title>t</title></head><body style="margin:0;background:#123"><div id="o">boot</div><script src="js/main.js"></script></body></html>`);
  w('1002', 'js/main.js', `window.R={props:[],gen:[],audio:0,audioLen:0,paused:null,ls:null,state:null,json:null,top:null};
window.wallpaperPropertyListener={applyUserProperties:p=>{R.props.push(JSON.parse(JSON.stringify(p)))},applyGeneralProperties:g=>{R.gen.push(g)},setPaused:v=>{R.paused=v}};
window.wallpaperRegisterAudioListener(a=>{R.audio++;R.audioLen=a.length;R.lastAudio=a.slice(0,64).concat(a.slice(64))});
try{localStorage.setItem('k','v');R.ls=localStorage.getItem('k')}catch(e){R.ls='ERR '+e.name}
fetch('/__state',{headers:{'X-YD':'1'}}).then(r=>{R.state='REACHED '+r.status}).catch(e=>{R.state='BLOCKED'});
fetch('data/cfg.json').then(r=>r.json()).then(j=>{R.json=j.hello}).catch(e=>{R.json='ERR '});
try{R.top=String(parent.document.title)}catch(e){R.top='BLOCKED'}
document.getElementById('o').textContent='web wallpaper';`);
  w('1002', 'data/cfg.json', '{"hello":"world"}'); w('1002', 'evil.exe', 'MZ not for the program'); w('1002', 'run.bat', 'echo no');
  ff(['-f', 'lavfi', '-i', 'color=c=0x336699:size=160x90:d=1', '-frames:v', '1'], path.join(root, '1002', 'preview.png'));
  // 3) scene (cannot be rendered: preview only), 4) a video format Edge does not play, 5) a broken project.json
  w('1003', 'project.json', JSON.stringify({title: 'Test Scene', type: 'scene', file: 'scene.json', preview: 'preview.jpg'})); w('1003', 'scene.pkg', 'PKGV0001-not-copied');
  ff(['-f', 'lavfi', '-i', 'color=c=0x993366:size=160x90:d=1', '-frames:v', '1'], path.join(root, '1003', 'preview.jpg'));
  w('1004', 'project.json', JSON.stringify({title: 'Old AVI', type: 'video', file: 'clip.avi', preview: 'preview.jpg'})); w('1004', 'clip.avi', 'x');
  w('1005', 'project.json', '{ not json');
  return root;
}

(async () => {
  const lib = fixtures(), h = await start({lib}), S = h.S;
  const browser = await puppeteer.launch({executablePath: CHROME, headless: 'new', args: ['--no-sandbox', '--disable-gpu']});
  const page = await browser.newPage(); await page.setViewport({width: 1400, height: 900}); const errs = [];
  page.on('pageerror', e => errs.push(e.message.split('\n')[0] + ' @ ' + String(e.stack || '').split('\n').slice(1, 3).join(' '))); page.on('console', m => { if (m.type() === 'error' && !/Failed to load resource|404|403|origin 'null' has been blocked by CORS/.test(m.text())) errs.push('console: ' + m.text().slice(0, 150)); });
  await page.evaluateOnNewDocument(() => { try { localStorage.setItem('yamatoDesktopState24', JSON.stringify({qsSeen: 1, consentSeen: 1})); } catch (_) {} });   // (also runs inside the sandboxed frame: no storage there)
  await page.goto(h.url); await sleep(2200);
  for (let i = 0; i < 3; i++) { await page.evaluate(() => { [...document.querySelectorAll('button,a')].find(x => /^Пропустити$|^Skip$|ЗРОЗУМІЛО|Got it/i.test(x.textContent.trim()))?.click(); }); await sleep(300); }
  await page.evaluate(() => { document.getElementById('openEditor').click(); document.querySelector('.editor-tab[data-tab="style"]').click(); document.querySelector('.subtab[data-sub="mybg"]').click(); }); await sleep(500);   // the card must be on screen: thumbnails load lazily
  const click = sel => page.evaluate(s => { const e = document.querySelector(s); if (e) e.click(); return !!e; }, sel);
  const clickTxt = (sel, rx) => page.evaluate((s, r) => { const e = [...document.querySelectorAll(s)].find(x => new RegExp(r, 'i').test(x.textContent)); if (e) e.click(); return !!e; }, sel, rx);
  const waitFor = async (fn, ms = 6000, ...a) => { const t = Date.now(); while (Date.now() - t < ms) { if (await page.evaluate(fn, ...a)) return true; await sleep(150); } return false; };

  ok(await page.evaluate(() => !!document.querySelector('.we-card') && !!document.querySelector('.we-drop')), 'the Wallpaper Engine card is on the MY WALLPAPERS page');
  ok(await page.evaluate(() => typeof sanitizeWePath === 'function' && !sanitizeWePath('../a') && !sanitizeWePath('a/../b') && !sanitizeWePath('C:/x') && !sanitizeWePath('a\\b') && sanitizeWePath('js/a b.html')), 'path checker: .. , drive letters and backslashes are refused');

  // ---- scan ----
  await click('.we-card .we-row .wide-btn');
  ok(await waitFor(() => document.querySelectorAll('.we-found .we-item').length >= 4), 'scan lists the wallpapers (broken project.json skipped)');
  const cards = await page.evaluate(() => [...document.querySelectorAll('.we-found .we-item')].map(c => ({t: c.querySelector('.we-ti').textContent, tag: c.querySelector('.we-tag').textContent, ok: c.querySelector('.we-sub').classList.contains('we-ok'), sub: c.querySelector('.we-sub').textContent, btn: c.querySelectorAll('.we-b').length})));
  const by = n => cards.find(c => c.t === n) || {};
  ok(cards.length === 4 && by('Test Video').ok && by('Test Web').ok && by('Test Video').btn === 1, 'video + web wallpapers are marked "works" and have an add button: ' + JSON.stringify(cards.map(c => c.t + ':' + c.tag)));
  ok(!by('Test Scene').ok && by('Test Scene').btn === 1 && /preview|превʼю/i.test(by('Test Scene').sub), 'scene: only the preview picture is offered');
  ok(by('Old AVI').btn === 0 && /mp4/.test(by('Old AVI').sub), 'avi video: no button, tells to re-encode to mp4');
  await page.evaluate(() => document.querySelector('.we-found .we-item').scrollIntoView({block: 'center'})); if (SHOT) { await sleep(900); await page.screenshot({path: path.join(SHOT, 'we-gallery.png')}); }
  ok(await waitFor(() => [...document.querySelectorAll('.we-found .we-th img')].filter(x => x.naturalWidth > 0).length >= 3), 'thumbnails (gif, png, jpg) load lazily when scrolled into view, through the X-YD fetch (blob)');

  // ---- web wallpaper: add + use ----
  await clickTxt('.we-found .we-item', 'Test Web') ; await page.evaluate(() => { const c = [...document.querySelectorAll('.we-found .we-item')].find(x => /Test Web/.test(x.textContent)); c.querySelector('.we-b').click(); });
  ok(await waitFor(() => state.mybg.on === 1 && state.mybg.wt === 'web', 8000), 'add + use: state.mybg points to the imported web wallpaper');
  const id = await page.evaluate(() => state.mybg.w);
  const files = fs.existsSync(path.join(S.weDir, id)) ? fs.readdirSync(path.join(S.weDir, id), {recursive: true}).map(String).sort() : [];
  ok(files.includes('index.html') && files.some(f => f.replace(/\\/g, '/') === 'js/main.js') && files.some(f => f.replace(/\\/g, '/') === 'data/cfg.json') && !files.includes('evil.exe') && !files.includes('run.bat'), 'web folder copied with sub folders, exe / bat NOT copied: ' + files.join(','));
  ok(await waitFor(() => { const f = document.querySelector('#myBg iframe'); return !!f; }), 'the wallpaper is drawn in an iframe');
  ok(await page.evaluate(() => { const f = document.querySelector('#myBg iframe'), s = f.getAttribute('sandbox') || ''; return /allow-scripts/.test(s) && !/allow-same-origin/.test(s); }), 'iframe is sandboxed WITHOUT allow-same-origin');
  await sleep(1500);
  const fr = page.frames().find(f => /\/we\/w[0-9a-f]{12}\/index\.html/.test(f.url()));
  ok(!!fr, 'the frame loaded from /we/<id>/index.html');
  const R = async () => fr.evaluate(() => JSON.parse(JSON.stringify(window.R)));
  let r = await R();
  ok(r && r.props.length >= 1 && r.props[r.props.length - 1].speed && r.props[r.props.length - 1].speed.value === 5 && r.props[r.props.length - 1].glow.value === true && r.props[r.props.length - 1].tint.value === '0.2 0.4 0.8' && r.props[r.props.length - 1].mode.value === 'a' && r.props[r.props.length - 1].msg.value === 'hi' && !('note' in r.props[r.props.length - 1]), 'applyUserProperties got the defaults of project.json (slider, bool, color, combo, text; label-only skipped)');
  ok(r.gen.length >= 1 && r.gen[0].fps === 30, 'applyGeneralProperties got fps 30');
  ok(r.state === 'BLOCKED', 'SECURITY: the sandboxed wallpaper can NOT call the host /__ endpoints (' + r.state + ')');
  ok(r.top === 'BLOCKED', 'SECURITY: the wallpaper can not read the program page');
  ok(r.ls === 'v', 'localStorage works in memory inside the frame (' + r.ls + ')');
  ok(r.json === 'world', 'the wallpaper reads its own data file (CORS for /we/ only)');
  // sound
  await page.evaluate(() => { for (let i = 0; i < MX.tb.length; i++) MX.tb[i] = i / 15; }); await sleep(600);
  r = await R();
  ok(r.audio >= 3 && r.audioLen === 128, 'audio listener gets 128 values ~15 times a second (' + r.audio + ' calls, ' + r.audioLen + ' values)');
  ok(r.lastAudio && r.lastAudio[0] === 0 && Math.abs(r.lastAudio[63] - 1) < 0.01 && r.lastAudio[64] === r.lastAudio[0], 'spectrum goes low -> high, same left and right');
  // properties editor
  ok(await page.evaluate(() => document.querySelectorAll('.we-props .we-prop').length === 5 && /Speed of things/.test(document.querySelector('.we-props .we-prop').textContent)), 'settings editor: 5 controls, label taken from the localization table');
  await page.evaluate(() => { const r = document.querySelector('.we-props input[type=range]'); r.value = 9; r.dispatchEvent(new Event('input', {bubbles: true})); });
  await sleep(500); r = await R();
  ok(r.props[r.props.length - 1].speed.value === 9 && (await page.evaluate(() => state.mybg.wp.speed)) === 9, 'a slider change reaches the wallpaper live and is stored');
  await page.evaluate(() => { const c = document.querySelector('.we-props input[type=color]'); c.value = '#ff0000'; c.dispatchEvent(new Event('input', {bubbles: true})); }); await sleep(300); r = await R();
  ok(r.props[r.props.length - 1].tint.value === '1 0 0', 'colour goes as "r g b" floats: ' + r.props[r.props.length - 1].tint.value);
  // pause
  await page.evaluate(() => document.documentElement.classList.add('yd-paused')); await sleep(1500); r = await R();
  ok(r.paused === true && (await page.evaluate(() => document.querySelector('#myBg iframe').style.display)) === 'none', 'paused mode: setPaused(true) and the frame is not shown');
  await page.evaluate(() => document.documentElement.classList.remove('yd-paused')); await sleep(1500); r = await R(); ok(r.paused === false, 'resumed');
  // part 10: FIT for a web wallpaper (it is a page, object-fit does not exist for it)
  const fitBox = async fit => { await page.evaluate(f => { state.mybg.fit = f; ydMyBgApply(); }, fit); await sleep(200); return page.evaluate(() => { const f = document.querySelector('#myBg iframe'), b = f.getBoundingClientRect(), L = document.querySelector('#myBg').getBoundingClientRect(); return {w: Math.round(b.width), h: Math.round(b.height), x: Math.round(b.left - L.left), y: Math.round(b.top - L.top), LW: Math.round(L.width), LH: Math.round(L.height)}; }); };
  let fb = await fitBox(0); ok(fb.w === fb.LW && fb.h === fb.LH, 'part 10: web wallpaper, FILL: the page gets the real screen size (' + JSON.stringify(fb) + ')');
  fb = await fitBox(1); ok(Math.abs(fb.w / fb.h - 16 / 9) < 0.02 && fb.w <= fb.LW + 1 && fb.h <= fb.LH + 1 && (fb.w === fb.LW || fb.h === fb.LH), 'part 10: web wallpaper, WHOLE: 16:9, not distorted, centred (' + JSON.stringify(fb) + ')');
  fb = await fitBox(2); ok(Math.abs(fb.w - fb.LW) <= 1 && Math.abs(fb.h - fb.LH) <= 1, 'part 10: web wallpaper, STRETCH: fills both ways (' + JSON.stringify(fb) + ')');
  await page.evaluate(() => { state.mybg.fit = 0; ydMyBgApply(); document.querySelector('.mb-card').scrollIntoView({block: 'start'}); }); if (SHOT) { await sleep(500); await page.screenshot({path: path.join(SHOT, 'mybg-card.png')}); }
  ok(await page.evaluate(() => !!document.querySelector('.mb-card .mb-cur-n') && /Test Web/.test(document.querySelector('.mb-card .mb-cur-n').textContent)), 'part 10: the card shows the wallpaper in use (Test Web)');
  // the host refuses odd names
  const evil = await page.evaluate(async id => { const o = {}; for (const p of ['evil.exe', '..%2F..%2Fstate.json', 'nothere.html', 'index.html']) { const x = await fetch('/we/' + id + '/' + p); o[p] = x.status; } o.csp = (await fetch('/we/' + id + '/index.html')).headers.get('content-security-policy'); o.shim = (await (await fetch('/we/' + id + '/index.html')).text()).includes('/weshim.js'); return o; }, id);
  ok(evil['evil.exe'] === 404 && evil['..%2F..%2Fstate.json'] === 404 && evil['nothere.html'] === 404 && evil['index.html'] === 200, 'serving: exe, traversal and unknown files give 404');
  ok(/sandbox/.test(evil.csp || '') && evil.shim, 'html pages carry CSP sandbox and the shim script');
  if (SHOT) await page.screenshot({path: path.join(SHOT, 'we-web.png')});

  // ---- video wallpaper ----
  await page.evaluate(() => { const c = [...document.querySelectorAll('.we-found .we-item')].find(x => /Test Video/.test(x.textContent)); c.querySelector('.we-b').click(); });
  ok(await waitFor(() => state.mybg.on === 1 && state.mybg.wt === 'video', 8000), 'video wallpaper added and in use');
  ok(await waitFor(() => { const v = document.querySelector('#myBg video'); return v && v.readyState >= 2 && v.videoWidth === 320; }, 8000), 'the video plays from /we/<id>/video.webm (Range served)');
  ok(await page.evaluate(() => !document.querySelector('#myBg iframe') && document.body.classList.contains('mybg-on')), 'the web frame is gone, the background layer is on');
  ok(await page.evaluate(() => !document.querySelector('.we-props .we-prop')), 'no settings block for a video wallpaper');

  // ---- scene -> preview only ----
  await page.evaluate(() => { const c = [...document.querySelectorAll('.we-found .we-item')].find(x => /Test Scene/.test(x.textContent)); c.querySelector('.we-b').click(); });
  ok(await waitFor(() => state.mybg.on === 1 && state.mybg.wt === 'img', 8000), 'scene added: shown as its preview picture');
  ok(await waitFor(() => { const i = document.querySelector('#myBg img'); return (i && i.naturalWidth === 160) || !!document.querySelector('#myBg canvas'); }, 6000), 'preview.jpg is drawn (a small picture is enlarged on a canvas, see lowRes)');
  ok(await page.evaluate(() => state.mybg.fit === 1 && document.querySelector('#myBg').classList.contains('mb-fit1') && /url\(/.test(document.querySelector('#myBg').style.getPropertyValue('--mb-bg'))), 'part 10: a scene preview is shown WHOLE on a blurred copy of itself (no crooked stretch)');
  const sid = await page.evaluate(() => state.mybg.w); const sf = fs.readdirSync(path.join(S.weDir, sid)).sort();
  ok(sf.join() === 'preview.jpg,project.json', 'scene: only project.json + preview copied (not scene.pkg): ' + sf.join());

  // ---- library + delete ----
  ok(await page.evaluate(() => document.querySelectorAll('.we-lib .we-item').length === 3 && document.querySelectorAll('.we-lib .we-item.we-active').length === 1), 'library lists 3 imported wallpapers, the one in use is marked');
  await page.evaluate(() => { const c = [...document.querySelectorAll('.we-lib .we-item')].find(x => /Test Scene/.test(x.textContent)); c.querySelector('.we-del').click(); });
  ok(await waitFor(() => state.mybg.on === 0 && state.mybg.w === '' && document.querySelectorAll('.we-lib .we-item').length === 2), 'deleting the one in use switches the background off');
  ok(!fs.existsSync(path.join(S.weDir, sid)), 'its folder is removed on the disk');

  // ---- 2) a dropped folder (several wallpapers at once, exe filtered) ----
  const up = await page.evaluate(async () => {
    const F = (p, t) => ({f: new File([t], p.split('/').pop()), p});
    const list = [F('Pack/Neat/project.json', JSON.stringify({title: 'Dropped Web', type: 'web', file: 'main.html', preview: 'pv.png'})), F('Pack/Neat/main.html', '<html><head></head><body>dropped</body></html>'), F('Pack/Neat/lib/x.js', '1'), F('Pack/Neat/virus.exe', 'MZ'), F('Pack/Neat/pv.png', 'png'),
      F('Pack/Two/project.json', JSON.stringify({title: 'Dropped Video', type: 'video', file: 'a.mp4'})), F('Pack/Two/a.mp4', 'mp4data'), F('Pack/Broken/project.json', JSON.stringify({title: 'No Video', type: 'video', file: 'gone.mp4'}))];
    await window.ydWeImport(list); return {n: document.querySelectorAll('.we-lib .we-item').length, st: document.querySelector('.we-stl').textContent};
  });
  ok(up.n === 4, 'a dropped folder with 3 wallpapers: 2 imported, the one with a missing video refused (library now ' + up.n + ': ' + up.st + ')');
  const ids = fs.readdirSync(S.weDir); const dropped = ids.map(i => fs.readdirSync(path.join(S.weDir, i), {recursive: true}).map(x => String(x).replace(/\\/g, '/')).sort().join(','));
  ok(dropped.some(d => d === 'lib,lib/x.js,main.html,project.json,pv.png') && !dropped.some(d => /virus/.test(d)), 'uploaded by hand: sub folders kept, virus.exe never sent: ' + dropped.join(' | '));
  ok(S.bad.every(b => !/^up:/.test(b)), 'the page sent no refused file names to the host');
  ok(await page.evaluate(async () => { const before = document.querySelectorAll('.we-lib .we-item').length; await window.ydWeImport([{f: new File(['x'], 'cat.mp4'), p: 'cat.mp4'}]); return before === document.querySelectorAll('.we-lib .we-item').length && /project\.json/.test(document.querySelector('.we-stl').textContent); }), 'a plain video without project.json: explained, nothing added');

  // ---- state hostility ----
  await page.close(); await sleep(300);   // an open page keeps saving its own state to the host and would overwrite the hostile one
  const page2 = await browser.newPage(); S.state = JSON.stringify({qsSeen: 1, consentSeen: 1, mybg: {on: 1, f: '', w: 'wABCDEF123456', wt: 'web', wf: '../../x', wp: {a: 'x'.repeat(500), 'bad key': 2}}});
  await page2.goto(h.url); await sleep(1800);
  const hs = await page2.evaluate(() => JSON.stringify(state.mybg)); ok(/"on":0/.test(hs) && /"w":""/.test(hs) && /"wf":""/.test(hs), 'hostile saved state (bad id, ../ path) is cleaned: ' + hs);
  await page2.close(); await sleep(300);
  const page3 = await browser.newPage(); S.state = '{"qsSeen":1,"consentSeen":1,"mybg":{"on":1,"f":"bg_1.mp4","w":"w0123456789ab","wt":"web","wf":"index.html","wp":{"a":"' + 'x'.repeat(500) + '","bad key":2,"good":3,"__proto__":5}}}';
  await page3.goto(h.url); await sleep(1800);
  const gs = await page3.evaluate(() => state.mybg); ok(gs.w === 'w0123456789ab' && gs.f === '' && gs.wp.good === 3 && !('bad key' in gs.wp) && gs.wp.a.length === 200 && Object.getPrototypeOf(gs.wp) === Object.prototype && gs.wp.constructor === Object, 'valid id kept, own file dropped when both set, property names / lengths limited');

  ok(errs.length === 0, 'no JS errors' + (errs.length ? ': ' + errs.join(' | ') : ''));
  await browser.close(); h.close(); fs.rmSync(lib, {recursive: true, force: true});
  console.log(fail ? '\n' + fail + ' FAILED' : '\nALL OK'); process.exit(fail ? 1 : 0);
})().catch(e => { console.error('CRASH', e); process.exit(2); });
