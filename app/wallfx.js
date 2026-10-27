/* YD 3.96: WALLPAPER EFFECTS AND SMALL TOUCHES (main page only; scenes.js builds the wallpapers, this file adds what lives around them).
   Every touch has its own switch in Edit -> STYLE -> COLOURS (the block under the auto-change). The switches are saved in state.wfx (script.js: WFX_DEF / sanitizeWfx).
   - par: the wallpaper moves a little with the mouse          - rea: the wallpaper glows brighter the faster the spinner turns
   - rip: ripples where you click on an empty place             - trl: a star trail behind the mouse (off by default)
   - star: a lucky star flies over the desktop now and then, click it for coins   - grt: a greeting when the program starts
   - cnf: confetti when an achievement is done                   - egg: a secret key code
   - day: a new "wallpaper of the day" every day (also the button in the list)
   Also: PHOTO MODE (a button in the editor, F8): hides every panel, only the wallpaper stays; a click or Esc brings everything back. */
(function () {
'use strict';
if (typeof state === 'undefined') return;
const R = document.documentElement, rs = (a, b) => a + Math.random() * (b - a);
const UA = () => state.uiLang !== 'EN';
const W = k => !!(state.wfx && state.wfx[k]);
const primary = () => !(typeof SECONDARY !== 'undefined' && SECONDARY);
const editorIsOpen = () => { const e = document.getElementById('editorOverlay'); return !!(e && e.classList.contains('open')); };

/* ---------- css ---------- */
const css = `
html.wfx-par .wallpaper>.yd-sc{transform:translate3d(var(--wpx,0px),var(--wpy,0px),0) scale(1.05);transition:transform .35s ease-out}
html.wfx-rea .wallpaper>.yd-sc::after{content:"";position:absolute;inset:0;pointer-events:none;background:radial-gradient(ellipse at 50% 55%,rgba(var(--a),.34),transparent 64%);opacity:calc(var(--spw,0)*.95);transition:opacity .25s linear}
.wfx-rip{position:fixed;z-index:40;width:14px;height:14px;margin:-7px 0 0 -7px;border-radius:50%;border:2px solid var(--accent);pointer-events:none;animation:wfxRip .75s ease-out forwards}
@keyframes wfxRip{from{transform:scale(.4);opacity:.9}to{transform:scale(7);opacity:0}}
.wfx-sp{position:fixed;z-index:40;width:7px;height:7px;margin:-3px 0 0 -3px;pointer-events:none;background:var(--warm);clip-path:polygon(50% 0,62% 38%,100% 50%,62% 62%,50% 100%,38% 62%,0 50%,38% 38%);animation:wfxSp .8s ease-out forwards}
@keyframes wfxSp{from{transform:translate(0,0) scale(1) rotate(0deg);opacity:1}to{transform:translate(var(--dx),var(--dy)) scale(.2) rotate(180deg);opacity:0}}
.wfx-star{position:fixed;z-index:45;left:0;top:0;width:34px;height:34px;margin:-17px 0 0 -17px;cursor:pointer;pointer-events:auto;background:radial-gradient(circle,#fff 0 18%,#ffe9a0 36%,rgba(255,200,80,0) 70%);clip-path:none;animation:wfxStar var(--d) linear forwards;filter:drop-shadow(0 0 10px #ffd27a)}
.wfx-star::before{content:"";position:absolute;right:50%;top:50%;width:150px;height:3px;margin-top:-1px;background:linear-gradient(90deg,transparent,rgba(255,225,140,.85));border-radius:3px;transform-origin:100% 50%;transform:rotate(-14deg)}
html .wfx-star.rtl::before{right:auto;left:50%;transform-origin:0 50%;transform:rotate(14deg);background:linear-gradient(270deg,transparent,rgba(255,225,140,.85))}
@keyframes wfxStar{from{transform:translate(0,0)}to{transform:translate(var(--tx),var(--ty))}}
.wfx-cf{position:fixed;z-index:60;top:-14px;width:9px;height:14px;pointer-events:none;animation:wfxCf var(--d) ease-in forwards}
@keyframes wfxCf{from{transform:translate(0,0) rotate(0deg);opacity:1}85%{opacity:1}to{transform:translate(var(--dx),108vh) rotate(var(--r));opacity:0}}
html.wfx-rb .wallpaper>.yd-sc{animation:wfxHue 4s linear infinite}
@keyframes wfxHue{to{filter:hue-rotate(360deg)}}
html.yd-photo #wallpaper>:not(.yd-sc){opacity:0!important;pointer-events:none!important;transition:opacity .5s}
html.yd-photo #editorOverlay{display:none!important}
.wfx-hint{position:fixed;left:50%;bottom:6vh;transform:translateX(-50%);z-index:70;padding:9px 16px;border-radius:99px;background:rgba(0,0,0,.55);color:#fff;font-size:12px;letter-spacing:.08em;pointer-events:none;animation:wfxHint 3.4s ease forwards}
@keyframes wfxHint{0%{opacity:0}12%,75%{opacity:1}100%{opacity:0}}
.wfx-box{margin:6px 0 12px}
.wfx-row{display:flex;align-items:center;gap:12px;padding:8px 0;border-bottom:1px solid rgba(255,255,255,.06)}
.wfx-row div{flex:1;min-width:0}.wfx-row strong{display:block;font-size:12px;letter-spacing:.06em}.wfx-row small{display:block;font-size:10.5px;opacity:.58;line-height:1.35;margin-top:2px}
.wfx-row .sc-b{min-width:74px;text-align:center}
`;
const st = document.createElement('style'); st.textContent = css; document.head.appendChild(st);

/* ---------- classes that follow the switches ---------- */
function sync() { R.classList.toggle('wfx-nofin', !W('fin')); R.classList.toggle('wfx-par', W('par')); if (!W('par')) { R.style.removeProperty('--wpx'); R.style.removeProperty('--wpy'); } }
sync(); window.ydWfxSync = sync;

/* ---------- parallax + star trail (one pointer listener) ---------- */
let pRaf = 0, pX = 0, pY = 0, lastSp = 0;
document.addEventListener('pointermove', e => {
  if (W('par')) { pX = e.clientX; pY = e.clientY; if (!pRaf) pRaf = requestAnimationFrame(() => { pRaf = 0; R.style.setProperty('--wpx', ((.5 - pX / Math.max(1, innerWidth)) * 26).toFixed(1) + 'px'); R.style.setProperty('--wpy', ((.5 - pY / Math.max(1, innerHeight)) * 18).toFixed(1) + 'px'); }); }
  if (W('trl') && !document.hidden && !R.classList.contains('yd-photo')) {
    const n = performance.now(); if (n - lastSp < 38) return; lastSp = n;
    const s = document.createElement('div'); s.className = 'wfx-sp'; s.style.left = e.clientX + 'px'; s.style.top = e.clientY + 'px'; s.style.setProperty('--dx', rs(-18, 18).toFixed(0) + 'px'); s.style.setProperty('--dy', rs(6, 26).toFixed(0) + 'px');
    document.body.appendChild(s); setTimeout(() => s.remove(), 850);
  }
}, {passive: true});

/* ---------- click ripples ---------- */
document.addEventListener('pointerdown', e => {
  if (!W('rip') || editorIsOpen() || R.classList.contains('yd-photo')) return;
  const t = e.target; if (!t || !t.closest || t.closest('.moveable,.spinner-widget,.sp-popup,button,input,textarea,select,a,#toast,.wfx-star,.editor,#editorOverlay')) return;
  const r = document.createElement('div'); r.className = 'wfx-rip'; r.style.left = e.clientX + 'px'; r.style.top = e.clientY + 'px'; document.body.appendChild(r); setTimeout(() => r.remove(), 800);
}, true);

/* ---------- confetti (celebration helper) ---------- */
function confetti(n) {
  if (document.hidden) return; const cols = ['#ffcf40', '#ff6fd0', '#4fd8ff', '#9cff5c', '#ff8a5c', '#b78bff', '#ffffff'];
  for (let i = 0; i < (n || 46); i++) {
    const c = document.createElement('div'); c.className = 'wfx-cf'; c.style.left = rs(4, 96).toFixed(1) + 'vw'; c.style.background = cols[Math.floor(Math.random() * cols.length)];
    c.style.setProperty('--dx', rs(-12, 12).toFixed(1) + 'vw'); c.style.setProperty('--r', rs(240, 900).toFixed(0) + 'deg'); c.style.setProperty('--d', rs(1.8, 3.2).toFixed(2) + 's'); c.style.animationDelay = rs(0, .5).toFixed(2) + 's';
    c.style.width = rs(6, 11).toFixed(0) + 'px'; c.style.height = rs(9, 16).toFixed(0) + 'px'; if (Math.random() < .4) c.style.borderRadius = '50%';
    document.body.appendChild(c); setTimeout(() => c.remove(), 3900);
  }
}
window.ydConfetti = confetti;

/* ---------- greeting ---------- */
if (primary()) setTimeout(() => {
  if (!W('grt') || typeof toast !== 'function') return;
  const h = new Date().getHours(), u = UA();
  toast(h >= 5 && h < 11 ? (u ? 'Доброго ранку!' : 'Good morning!') : h >= 11 && h < 17 ? (u ? 'Гарного дня!' : 'Have a great day!') : h >= 17 && h < 23 ? (u ? 'Добрий вечір!' : 'Good evening!') : (u ? 'Тихої ночі...' : 'Quiet night...'));
}, 3200);

/* ---------- the secret key code ---------- */
const KON = ['ArrowUp', 'ArrowUp', 'ArrowDown', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'ArrowLeft', 'ArrowRight', 'b', 'a']; let kp = 0, rbT = 0;
document.addEventListener('keydown', e => {
  if (/^(INPUT|TEXTAREA|SELECT)$/.test((e.target && e.target.tagName) || '')) return;
  if (e.key === 'F8') { e.preventDefault(); photo(!R.classList.contains('yd-photo')); return; }
  if (e.key === 'Escape' && R.classList.contains('yd-photo')) { photo(false); return; }
  if (!W('egg')) { kp = 0; return; }
  const k = e.key.length === 1 ? e.key.toLowerCase() : e.key; kp = k === KON[kp] ? kp + 1 : (k === KON[0] ? 1 : 0);
  if (kp === KON.length) { kp = 0; R.classList.add('wfx-rb'); confetti(70); if (typeof toast === 'function') toast(UA() ? 'КОД ПРИЙНЯТО: веселка на 20 секунд' : 'CODE ACCEPTED: rainbow for 20 seconds'); clearTimeout(rbT); rbT = setTimeout(() => R.classList.remove('wfx-rb'), 20000); }
});

/* ---------- photo mode ---------- */
let phGuard = 0;
function hint(t) { const h = document.createElement('div'); h.className = 'wfx-hint'; h.textContent = t; document.body.appendChild(h); setTimeout(() => h.remove(), 3500); }
function photo(on) {
  if (on === R.classList.contains('yd-photo')) return;
  if (on) { if (editorIsOpen() && typeof setEditor === 'function') setEditor(false); R.classList.add('yd-photo'); phGuard = Date.now() + 600; hint(UA() ? 'Фоторежим: клік або Esc, щоб повернутись' : 'Photo mode: click or Esc to come back'); }
  else R.classList.remove('yd-photo');
}
window.ydPhoto = photo;
document.addEventListener('pointerdown', e => { if (R.classList.contains('yd-photo') && Date.now() > phGuard) { e.stopPropagation(); photo(false); } }, true);

/* ---------- wallpaper of the day (every day, also when the program is running at midnight) ---------- */
function dayCheck() {
  if (!W('day') || !primary() || typeof ydScDay !== 'function' || typeof ydScSet !== 'function') return;
  if (typeof ydDtTheme === 'function' && ydDtTheme()) return;
  const d = new Date(), ymd = d.getFullYear() * 10000 + (d.getMonth() + 1) * 100 + d.getDate(); if (state.wfx.dl === ymd) return;
  state.wfx.dl = ymd; const i = ydScDay(); if ((state.scene | 0) !== i + 1) ydScSet(i); else save();
}
setTimeout(dayCheck, 2500); setInterval(dayCheck, 60000);

/* ---------- the block of switches in the editor ---------- */
const TXW = {
  UA: {head: 'ЕФЕКТИ ШПАЛЕР І НАЛАШТУВАННЯ', sub: 'Налаштуйте візуальні ефекти шпалер для максимальної естетики.', on: 'УВІМК.', off: 'ВИМК.', photo: 'ФОТОРЕЖИМ (F8)', photoSub: 'Ховає всі панелі, лишається тільки шпалера. Клік або Esc повертає все назад.',
    fin: ['Кіно-фініш шпалер', 'Тонке плівкове зерно (усуває смуги на темних градієнтах) і м\'яка віньєтка поверх будь-якої шпалери.'],
    par: ['Паралакс мишею', 'Шпалери плавно реагують і рухаються за курсором миші.'],
    rip: ['Хвилі від кліку', 'Плавні неонові імпульси при кліку по вільному місцю на робочому столі.'],
    trl: ['Зоряний слід', 'М\'який слід із зірочок слідує за курсором миші.'],
    day: ['Шпалера дня', 'Автоматичне встановлення гармонійної шпалери під кожну нову добу.'],
    grt: ['Привітання', 'Приємне коротке вітання за часом доби при запуску програми.'],
    egg: ['Секретний режим', 'Підтримка класичних секретних шорткатів і комбінацій.']},
  EN: {head: 'WALLPAPER EFFECTS & SETTINGS', sub: 'Customize visual desktop effects for maximum aesthetics.', on: 'ON', off: 'OFF', photo: 'PHOTO MODE (F8)', photoSub: 'Hides all panels, keeping only the wallpaper. A click or Esc brings everything back.',
    fin: ['Cinematic finish', 'Fine film grain (removes gradient banding) and a soft vignette on top of every wallpaper.'],
    par: ['Mouse parallax', 'Wallpaper smoothly shifts with mouse movement for depth.'],
    rip: ['Click ripples', 'Soft ripples spread where you click on empty desktop space.'],
    trl: ['Star trail', 'A subtle constellation star trail follows your mouse cursor.'],
    day: ['Wallpaper of the day', 'Automatically applies an atmospheric daily scene every morning.'],
    grt: ['Greeting', 'A friendly time-of-day greeting on launch.'],
    egg: ['Secret code', 'Enables legendary classic shortcut combinations.']}
};
window.ydWfxUi = function () {
  const anchor = document.getElementById('sceneRotNote'); if (!anchor) return;
  const tx = TXW[UA() ? 'UA' : 'EN']; let box = document.getElementById('wfxBox');
  if (!box) { box = document.createElement('div'); box.id = 'wfxBox'; box.className = 'wfx-box'; anchor.parentNode.insertBefore(box, anchor.nextSibling); }
  box.innerHTML = '';
  const h = document.createElement('div'); h.className = 'card-title sp'; h.textContent = tx.head; box.appendChild(h);
  const sb = document.createElement('p'); sb.className = 'sc-note'; sb.textContent = tx.sub; box.appendChild(sb);
  const row = (title, sub, btn) => { const r = document.createElement('div'); r.className = 'wfx-row'; const d = document.createElement('div'); const s = document.createElement('strong'); s.textContent = title; const m = document.createElement('small'); m.textContent = sub; d.append(s, m); r.append(d, btn); box.appendChild(r); };
  ['fin', 'par', 'day'].forEach   /* 1.11: only the useful switches are shown */(k => {
    const b = document.createElement('button'); b.type = 'button'; b.className = 'sc-b' + (W(k) ? ' on' : ''); b.textContent = W(k) ? tx.on : tx.off;
    b.onclick = () => { state.wfx[k] = state.wfx[k] ? 0 : 1; if (k === 'day') state.wfx.dl = 0; save(); sync(); if (k === 'day') dayCheck(); b.classList.toggle('on', !!state.wfx[k]); b.textContent = state.wfx[k] ? tx.on : tx.off; };
    row(tx[k][0], tx[k][1], b);
  });
  const pb = document.createElement('button'); pb.type = 'button'; pb.className = 'sc-b'; pb.textContent = tx.photo; pb.onclick = () => photo(true); row(tx.photo, tx.photoSub, pb);
};
})();
