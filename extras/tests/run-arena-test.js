// Run: node extras/tests/run-arena-test.js   (part 42: the arena - palettes / wallpapers / migration / frozen wallpaper)
const fs = require('fs'), path = require('path'), vm = require('vm');
const app = f => fs.readFileSync(path.join(__dirname, '..', '..', 'app', f), 'utf8');
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };

// ---- palettes + migration, taken straight from script.js
const js = app('script.js');
const a = js.indexOf('const palettes = ['), b = js.indexOf('function ydArenaMig'), e = js.indexOf('\n}', b) + 2;
const ctx = {}; vm.createContext(ctx); vm.runInContext(js.slice(a, e) + ';this.palettes=palettes;this.mig=ydArenaMig;this.MID=YD_PAL_MID;this.PM=YD_PALMAP;this.SM=YD_SCMAP;', ctx);
const P = ctx.palettes;
ok(P.length >= 40 && P.length <= 80, 'palettes stay few: the old 30 + the best new ones (' + P.length + ')');
ok(new Set(P.map(p => p.name)).size === P.length, 'palette names are unique');
const lin = c => { c /= 255; return c <= .04045 ? c / 12.92 : Math.pow((c + .055) / 1.055, 2.4); };
const lum = h => .2126 * lin(parseInt(h.slice(1, 3), 16)) + .7152 * lin(parseInt(h.slice(3, 5), 16)) + .0722 * lin(parseInt(h.slice(5, 7), 16));
const cr = (x, y) => { const p = lum(x), q = lum(y); return (Math.max(p, q) + .05) / (Math.min(p, q) + .05); };
ok(P.every(p => cr(p.text, p.bg) >= 7), 'every palette: text contrast >= 7:1');
ok(P.every(p => cr(p.accent, p.bg) >= 3.4), 'every palette: accent readable on the background');
ok(P.every(p => ['bg', 'text', 'accent', 'panel', 'warm'].every(k => /^#[0-9a-f]{6}$/i.test(p[k]))), 'all colours are valid #rrggbb');
ok(P[ctx.MID].name === 'Midnight Blue', 'default palette is still Midnight Blue');
const oldNames = ['Yamato','Obsidian','Ocean','Forest','Burgundy','Slate','Coffee','Arctic','Midnight Blue','Graphite','Neon Cyan','Deep Green','Steel','Warm Sand','Violet','Crimson','Iron','Deep Violet','Moss','Sakura','Sunset','Mint','Gold','Ice','Pure Black','Aurora','Cherry Night','Desert Dusk','Lavender Mist'];
ok(oldNames.every(n => P.some(p => p.name === n)), 'old palettes the voice commands know are all still there');
// migration: an old file keeps its look
const o = ctx.mig({palette: 8, scene: 5, presets: [{look: {palette: 3}, desk: {palette: 3, scene: 5}}], auto: {theme: {day: 'pal:8', eve: 'p:abc', night: ''}}});
ok(P[o.palette].name === 'Midnight Blue', 'old palette 8 -> still Midnight Blue');
ok(o.arena === 1 && P[o.presets[0].look.palette].name === 'Forest' && P[o.presets[0].desk.palette].name === 'Forest', 'preset palettes follow');
ok(o.auto.theme.day === 'pal:' + ctx.MID && o.auto.theme.eve === 'p:abc', 'auto-theme palette refs follow, preset refs untouched');
const again = ctx.mig(JSON.parse(JSON.stringify(o))); ok(again.palette === o.palette && again.scene === o.scene, 'migration runs only once');
ok(ctx.mig({}).arena === 1 && ctx.mig(null) === null, 'empty / missing settings are safe');

// ---- wallpapers
const sc = app('scenes.js'), A = sc.indexOf('const SC = ['), B = sc.indexOf('\n];', A);
const ids = [...sc.slice(A, B).matchAll(/^\s*\['(\w+)', '/gm)].map(m => m[1]);
ok(ids.length >= 200 && ids.length <= 400, 'wallpapers: ' + ids.length + ' (cap 400 in the settings check)');
ok(new Set(ids).size === ids.length, 'wallpaper ids are unique');
ok(ctx.SM.length === 162 && ctx.SM.every(n => n >= 1 && n <= ids.length), 'every old wallpaper number maps to a real new one');
const canvas = ['lgalaxy','lblackhole','mquasar','mgenesis','gargantua','lplasma','mjulia','lnebula','mflow','warp','coderain','lsnow'];
ok(!canvas.some(id => ids.includes(id)), 'the heavy canvas wallpapers are gone');
const known = new Set([...sc.matchAll(/^  (\w+)\(c(?:, o)?\) \{/gm)].map(m => m[1]));
const layerNames = [...sc.slice(A, B).matchAll(/\['(\w+)', ?\{/g)].map(m => m[1]);
ok(layerNames.every(n => known.has(n)), 'every layer used by a wallpaper exists');
const left = ['sakurashrine','zenwater','portal','stargate','matrixpulse','cyberhex','nebulaforge'].filter(i => ids.includes(i));
ok(left.length <= 8, 'only a handful of canvas wallpapers are left (' + left.length + ')');
ok(/Object\.assign\(SC_CAT, \{gx1:/.test(sc), 'new wallpapers have a category and a coolness rank');

// ---- frozen wallpaper must never leave things half-visible
const pf = app('perf.css');
ok(!/pf-still[^{]*\{[^}]*animation-play-state:paused/.test(pf), 'freeze does not pause animations (a paused fade-in stayed at opacity 0)');
ok(/pf-still[^{]*\{[^}]*animation-iteration-count:1!important/.test(pf) && /animation-duration:\.001s!important/.test(pf), 'freeze lets every animation finish at once');

ok(/scSort/.test(sc) && /SORTS = \[/.test(sc) && /const SC_COST = \{/.test(sc), 'wallpaper grid has sort modes and a cost table');
const costIds = Object.keys(JSON.parse(sc.match(/const SC_COST = (\{.*?\});/)[1]));
ok(ids.every(i => costIds.includes(i)), 'every wallpaper has a cost (power badge)');
ok(!/140\+/.test(app('index.html')) && !/140\+/.test(js), 'label says 200+, not 140+');
const ui = app('ui2.js'), css = app('ui2.css');
ok((ui.match(/\{sw: 'linear-gradient/g) || []).length === 10, 'ten window designs');
ok([5, 6, 7, 8, 9].every(n => css.includes('data-edtheme="' + n + '"')), 'CSS for window designs 5-9');
ok(/nm\(ed\.th, 0, 9, 0\)/.test(js), 'saved settings accept window design 0-9');
ok(ui.match(/th: \[\[(.*?)\], \[/)[1].split(',').length === 10, 'every window design has a name');
ok(/(^|\n)\s*\['\w+', '[^\n]*\]\]\],\s*\n\s*\/\* ARENA part 42/.test(sc.slice(A, B)), 'no missing comma before the new wallpapers (it emptied the grid once)');
// ---- found by the bots (part 44)
const wf = app('wfast.css');
ok(/html\.yd-paused \.editor-overlay \*[^{]*\{[^}]*animation-play-state:running!important/.test(wf), 'a covered (paused) wallpaper never freezes the editor (bot Ghost)');
ok(/data-i18n="mnW2T"/.test(app('index.html')) && /mnW2T:/.test(js), 'mining widget card is translated (bot Babel)');
ok(/window\.ydSceneList = SC/.test(sc), 'test handle for the bots exists');
process.exit(fail ? 1 : 0);
