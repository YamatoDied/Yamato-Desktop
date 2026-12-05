var YD_ZK=['coins', 'best', 'upMax', 'upCoast', 'upKick', 'upCoin', 'upCrit', 'upBonus', 'upMotor', 'upReson', 'upRes', 'upResT', 'upResR', 'upDisc', 'gAuto', 'gPow', 'gEcho', 'gGen', 'gTurbo', 'gJack', 'gRain', 'tot', 'type', 'turns', 'skins', 'skin', 'pres', 'pt', 'hy', 'px', 'nx', 'mn', 'mi', 'ac', 'sd', 'sdl', 'su', 'sdt', 'sdm', 'cm', 'sde', 'sdx', 'sgA', 'sgB', 'sgC', 'sgD', 'sgT', 'sgp', 'hze', 'hzs', 'hzt', 's2', 't2a', 't2b', 't2c'];
function ydZn(k){return 'z'+k.replace('2','x');}   // 3.98: names of the saved copy (letters only: the host wants it)
function ydZfix(o){const r={chS:(o&&o.chS===1)?1:0};YD_ZK.forEach(k=>{const v=o&&o[ydZn(k)];r[ydZn(k)]=Number.isFinite(v)?Math.min(1e20,Math.max(0,Math.round(v))):0;});return r;}
'use strict';
/* Yamato Desktop YD 3.81 (Older header: YD 3.43 (the AI helper lives in ai.js, presets / auto theme / system panel in extras.js) */
const $ = id => document.getElementById(id);
const DONATE_URL = 'https://yamatodied.donatik.ua';
const STORAGE_KEY = 'yamatoDesktopState24';
const NOTE_MAX = 2000;                       // characters in a note (the formatting marks count too)
const STATE_VER = 4;                       // 2.4: layout is exactly centred, old saved positions are reset once
/* Standalone host (YamatoDesktop.exe) serves this page from http://127.0.0.1 and keeps the settings in a real file,
   so nothing is lost when the browser is killed, Windows restarts or the folder moves. */
const HOST = location.protocol === 'http:' && location.hostname === '127.0.0.1';
/* multi-monitor: the host opens one copy of this page per monitor (?mon=0 = the main screen). Upgrade stage 2.1: EVERY page works fully (mouse, widgets, settings).
   EXTRA  = not the main screen: no update check, no AI, no first-run wizard here
   OWN    = this screen has its own settings (state.mons.m[N].own of the main file), kept in a file of its own
   MIRROR = an extra screen that shares the settings with the main one; things that must happen once (alarm, auto theme) are left to the main page
   SECONDARY (old name: a read-only page) is always false now. */
const MON = (typeof YD_MON === 'number') ? YD_MON : 0;
const EXTRA = HOST && MON > 0, SECONDARY = false;
const OWN = EXTRA && (() => { try { const m = JSON.parse(hostLoad('/__state').text).mons.m[MON]; return !!(m && m.own); } catch (_) { return false; } })();
const MIRROR = EXTRA && !OWN, STATE_URL = '/__state' + (OWN ? '?own=' + MON : '');
if (EXTRA) document.body.classList.add('secondary');
const YD_DS_N = 41, YD_AS_N = 16;   // 1.4: number of digital clock designs / analog clock designs (clocks.js)
const TPL_COUNT = 16;   // 3.01: +3 clock styles (Gradient, Flip, Frame)
const SCALES = [.7, .85, 1, 1.15, 1.3, 1.5];          // editor menu zoom steps
/* default visibility per template: [analog clock, code text] */
const TPL_DEF = [[1,0],[0,0],[1,0],[0,0],[0,0],[1,0],[0,0],[1,0],[0,0],[1,0],[0,0],[0,0],[0,0],[0,0],[0,0],[0,0]];   // 4.0: the code text is off everywhere by default, the Glass template (8) is a plain text clock
const tplDef = i => ({analog: !!TPL_DEF[i][0], clock: true, date: true, code: false});

const weekdays = ['Sunday','Monday','Tuesday','Wednesday','Thursday','Friday','Saturday'];
const months = ['JANUARY','FEBRUARY','MARCH','APRIL','MAY','JUNE','JULY','AUGUST','SEPTEMBER','OCTOBER','NOVEMBER','DECEMBER'];
// 1.4: the date follows the interface language (months in the genitive: "28 ЛИСТОПАДА")
const weekdaysUA = ['Неділя','Понеділок','Вівторок','Середа','Четвер','Пʼятниця','Субота'];
const wdShortUA = ['НД','ПН','ВТ','СР','ЧТ','ПТ','СБ'];
const monthsUA = ['СІЧНЯ','ЛЮТОГО','БЕРЕЗНЯ','КВІТНЯ','ТРАВНЯ','ЧЕРВНЯ','ЛИПНЯ','СЕРПНЯ','ВЕРЕСНЯ','ЖОВТНЯ','ЛИСТОПАДА','ГРУДНЯ'];
const ydUA = () => typeof state !== 'undefined' && state.uiLang === 'UA';
window.ydWdShort = i => ydUA() ? wdShortUA[i] : weekdays[i].slice(0, 3).toUpperCase();

/* ---------- palettes ---------- */
const palettes = [   /* ARENA part 42: 48 palettes (was 30), see extras/arena/ARENA-REPORT.md. The first 30 are the old ones in the old order */
  ['Yamato','#2c4154','#e7edf2','#73a8d4','#08121c','#d99074'],
  ['Obsidian','#11151a','#e8edf1','#8ca4b7','#070a0d','#c78673'],
  ['Ocean','#244151','#e8f2f5','#68bfd0','#08161d','#e6a278'],
  ['Forest','#293e37','#e7eeea','#7fb89b','#0b1512','#d49a79'],
  ['Burgundy','#432f37','#f1e8eb','#cf91a5','#190c11','#e4aa81'],
  ['Slate','#485158','#eff2f4','#b8c8d4','#13181c','#dba085'],
  ['Coffee','#4b3e36','#f2ece8','#c8a991','#201812','#dda17f'],
  ['Arctic','#d9e1e6','#17222a','#3c718e','#dce4e9','#a76859'],
  ['Midnight Blue','#17263d','#e7edf7','#7da7de','#081323','#d58d73'],
  ['Graphite','#222629','#eceff0','#a3afb5','#0d1012','#c98e78'],
  ['Neon Cyan','#18383c','#e7f7f6','#67d5d0','#071719','#e2a07f'],
  ['Deep Green','#20352a','#eaf2ec','#80be97','#09150e','#dba17d'],
  ['Steel','#39444c','#edf2f5','#8fb8d4','#111a20','#d29a80'],
  ['Warm Sand','#5b4c3f','#fbf6ef','#cbb18f','#2b2119','#ecab8c'],
  ['Violet','#3b3347','#f0ebf5','#ae9ad8','#17111f','#da9aa8'],
  ['Crimson','#4c3035','#f4e8e9','#df8791','#1c0d11','#e1a279'],
  ['Night Teal','#203b42','#edf4f5','#6db5bd','#09171b','#dc9e7e'],
  ['Iron','#30383d','#ebeff1','#8ea6b4','#0f1519','#d28e78'],
  ['Deep Violet','#2b2940','#eeeaf7','#9e98ce','#111022','#da9aa4'],
  ['Moss','#394239','#eef1eb','#9caf89','#101610','#d4a07f'],
  ['Sakura','#4a3340','#fbeff3','#f2a7c0','#1c0f16','#f0b98d'],
  ['Sunset','#4a2f35','#fff0e6','#ff9e6b','#1d0e12','#ffcf7a'],
  ['Mint','#1f3d3a','#eafaf5','#7ee0c3','#08181a','#f0b08a'],
  ['Gold','#2f2a1e','#f7f1de','#e2b94f','#120f08','#d98a6a'],
  ['Ice','#e4eef5','#12202b','#2f80b7','#e9f1f7','#c7683f'],
  ['Pure Black','#000000','#f2f2f2','#9aa7b0','#000000','#d79b7e'],
  ['Aurora','#1b2f3a','#e8f6f3','#5fe3c0','#0a161c','#e59ad8'],
  ['Cherry Night','#2a1424','#f8e9f1','#ff6f9f','#12070f','#ffc27a'],
  ['Desert Dusk','#3a2b2a','#f6ebe0','#f0a35e','#170f0e','#e0686a'],
  ['Lavender Mist','#e9e4f2','#231c33','#6a4fb3','#efeaf6','#c2587a'],
  ['Olive Mist','#2b1d1a','#f7efee','#ece17f','#15100f','#e5917c'],
  ['Olive Dusk','#232619','#f3f4f0','#d0ef52','#141609','#d79b6d'],
  ['Green Storm','#1c2219','#f1f5f0','#79ee71','#080b07','#e3a76d'],
  ['Lime Veil','#1c1f17','#e8f2dc','#c2da94','#0e110a','#e38e6d'],
  ['Olive Night','#242d14','#f2f7ed','#d6e36b','#11130d','#e0a58a'],
  ['Green Ash','#142813','#f1f8f2','#66e782','#091509','#ea7d75'],
  ['Green Abyss','#182217','#e7f3e5','#80d47a','#0c160b','#d9a97d'],
  ['Green Pulse','#1a2a17','#f1f5f1','#a6d79c','#0d170b','#db8e7e'],
  ['Lime Abyss','#182215','#e2f4de','#b1d164','#080c07','#cfa36f'],
  ['Jade Glow','#16201b','#e3efe8','#8fe9d3','#0b130f','#e3896c'],
  ['Jade Pulse','#1c2c26','#f2f6f4','#7af0a4','#090c0b','#dca887'],
  ['Jade Echo','#17211e','#e1f0ec','#65ca90','#0a1914','#e9ba68'],
  ['Teal Dusk','#112316','#e0f0e2','#49eae8','#090e0a','#e79067'],
  ['Teal Noir','#151a20','#e2e8ef','#86dde2','#080f16','#e47f6e'],
  ['Olive Glow','#151421','#efeff4','#e3ef79','#07060e','#e2956b'],
  ['Green Noir','#221329','#f2ebf4','#70e484','#0c060f','#e49881'],
  ['Amber Abyss','#2b1417','#f6eef0','#e7ab4a','#170d0e','#d87c6b'],
  ['Teal Ember','#221617','#f4efef','#67e9de','#0d0506','#e1a16f']
].map(([name,bg,text,accent,panel,warm]) => ({name,bg,text,accent,panel,warm}));
const YD_PAL_MID = 8;   // 'Midnight Blue', the default
/* ARENA part 42: old saved numbers -> new numbers (a saved palette / wallpaper keeps looking the same). Runs once per settings file (no 'arena' flag yet). */
const YD_PALMAP = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29], YD_SCMAP = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 59, 2, 3, 6, 34, 34, 15, 75, 46, 47, 48, 49, 67, 21, 50, 203, 17, 95, 10, 2, 50, 29, 44, 12, 88, 28, 12, 2, 50, 81, 100, 35, 2, 61, 21, 50, 38, 59, 81, 21, 15, 8, 51, 52, 53, 80, 14, 136, 64, 88, 54, 75, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 75, 15, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 205, 88, 89, 90, 91, 92, 93, 94, 95, 96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116];
function ydArenaMig(o) {
  if (!o || typeof o !== 'object' || o.arena) return o;
  const P = n => (Number.isInteger(n) && YD_PALMAP[n] !== undefined) ? YD_PALMAP[n] : n, S = n => (Number.isInteger(n) && n > 0 && YD_SCMAP[n - 1] !== undefined) ? YD_SCMAP[n - 1] : n;
  const R = v => (typeof v === 'string' && /^pal:\d+$/.test(v)) ? 'pal:' + P(Number(v.slice(4))) : v;
  if ('palette' in o) o.palette = P(o.palette); if ('scene' in o) o.scene = S(o.scene);
  if (Array.isArray(o.presets)) o.presets.forEach(p => { if (!p) return; if (p.look && 'palette' in p.look) p.look.palette = P(p.look.palette); if (p.desk && typeof p.desk === 'object') { if ('palette' in p.desk) p.desk.palette = P(p.desk.palette); if ('scene' in p.desk) p.desk.scene = S(p.desk.scene); } });
  const th = o.auto && o.auto.theme; if (th) for (const k of ['day', 'eve', 'night']) if (k in th) th[k] = R(th[k]);
  o.arena = 1; return o;
}

/* ---------- translations ---------- */
const i18n = {
  EN: {
    editorTitle:'Desktop editor', tabContent:'CONTENT', tabLayout:'LAYOUT', tabColors:'COLORS', tabAbout:'ABOUT',
    staticText:'STATIC TEXT', paste:'PASTE', clear:'CLEAR', notes:'NOTES', keyboard:'KEYBOARD', typingInto:'typing into', space:'SPACE',
    typeTip:'You can type with a physical keyboard while the editor is open. Ctrl+V pastes. Texts can also be typed in the Wallpaper Engine properties panel.',
    layoutHeading:'Layout', layoutSub:'Move elements directly on the desktop.',
    moveTitle:'MOVE ELEMENTS', moveText:'Drag any element on the desktop. Free mode snaps to the screen center, Grid mode snaps to a visible grid.',
    moveDesktop:'MOVE ELEMENTS ON DESKTOP', resetOffsets:'RESET OFFSETS', resetAll:'RESET ALL PERSONAL DATA', resetAllSure:'SURE? PRESS AGAIN - EVERYTHING IS RESET', gridAlign:'ALIGN BOTTOM PANELS',
    panelSizes:'PANEL SIZES', sizeNote:'S / M / L changes width, height, padding and text scale together.',
    colorsHeading:'Color palettes', colorsSub:'Pick a palette.',
    aboutWallpaper:'ABOUT THIS WALLPAPER', aboutDescription:'A clean personal desktop with a technical look, live time and date, progress, notes and media information.',
    donateTitle:'SUPPORT THE AUTHOR', donateText:'If you like this wallpaper, you can support it with a donation.',
    copy:'COPY LINK', copied:'COPIED ✓', copyFail:'Could not copy automatically. The link is selected, press Ctrl+C.',
    pasteFail:'Clipboard is blocked here. Click the field and press Ctrl+V.',
    reset:'RESET SETTINGS', resetConfirm:'CLICK AGAIN TO CONFIRM',
    moveMode:'MOVE MODE', modeFree:'FREE', modeGrid:'GRID', done:'DONE', hide:'HIDE', show:'SHOW',
    moveHint:'Drag an element or its tag · double-click resets it · arrows nudge · Esc finishes',
    notePlaceholder:'Write your note in the editor.', noteField:'Write a note...',
    elBrand:'Top-left text', elHero:'Clock & date', elAnalog:'Analog clock', elGrid:'All panels', elNotes:'Notes', elProgress:'Progress', elPlayer:'Player',
    elCustom1:'Custom 01', elCustom2:'Custom 02', elCustom3:'Custom 03', elSys:'System', elMediaHub:'Media Hub', elWk1:'My widget 1', elWk2:'My widget 2', elWk3:'My widget 3', elWk4:'My widget 4', elCal:'Calendar', elAct:'Activity', elRem:'Reminders', elFace:'Clock face', elRings:'Computer', elNowp:'Now playing', elWxsq:'Weather (square)', elBatr:'Batteries',
    hNotes:'// NOTES', hProgress:'// PROGRESS', hSystem:'// SYSTEM', hPlayer:'// PLAYER', mDay:'DAY', mWeek:'WEEK', mMonth:'MONTH', mYear:'YEAR', dayWord:'DAY'
  },
  UA: {
    editorTitle:'Редактор робочого столу', tabContent:'ВМІСТ', tabLayout:'РОЗКЛАДКА', tabColors:'КОЛЬОРИ', tabAbout:'ПРО ШПАЛЕРУ',
    staticText:'СТАТИЧНИЙ ТЕКСТ', paste:'ВСТАВИТИ', clear:'ВИДАЛИТИ', notes:'НОТАТКИ', keyboard:'КЛАВІАТУРА', typingInto:'пишемо в', space:'ПРОБІЛ',
    typeTip:'Поки відкритий редактор, можна друкувати фізичною клавіатурою. Ctrl+V — вставити. Тексти також можна ввести в панелі налаштувань Wallpaper Engine.',
    layoutHeading:'Розкладка', layoutSub:'Пересувай елементи прямо на робочому столі.',
    moveTitle:'ПЕРЕСУВАННЯ', moveText:'Тягни будь-який елемент на робочому столі. «Вільно» притягує до центру екрана, «Сітка» — до видимої сітки.',
    moveDesktop:'ПЕРЕСУВАТИ ЕЛЕМЕНТИ НА РОБОЧОМУ СТОЛІ', resetOffsets:'СКИНУТИ ЗСУВИ', resetAll:'СКИНУТИ ВСІ ОСОБИСТІ ДАНІ', resetAllSure:'ТОЧНО? НАТИСНИ ЩЕ РАЗ - ВСЕ СКИНЕТЬСЯ', gridAlign:'ВИРІВНЯТИ НИЖНІ ПАНЕЛІ',
    panelSizes:'РОЗМІРИ ПАНЕЛЕЙ', sizeNote:'S / M / L змінює ширину, висоту, відступи та масштаб тексту разом.',
    colorsHeading:'Кольорові палітри', colorsSub:'Обери палітру.',
    aboutWallpaper:'ПРО ЦІ ШПАЛЕРИ', aboutDescription:'Чистий персональний робочий стіл у технічному стилі з живими часом і датою, прогресом, нотатками та медіаінформацією.',
    donateTitle:'ПІДТРИМАТИ АВТОРА', donateText:'Якщо шпалери сподобались, можна підтримати автора донатом.',
    copy:'КОПІЮВАТИ ПОСИЛАННЯ', copied:'СКОПІЙОВАНО ✓', copyFail:'Не вдалося скопіювати автоматично. Посилання виділено, натисни Ctrl+C.',
    pasteFail:'Буфер обміну тут заблоковано. Клікни в поле й натисни Ctrl+V.',
    reset:'СКИНУТИ НАЛАШТУВАННЯ', resetConfirm:'НАТИСНИ ЩЕ РАЗ ДЛЯ ПІДТВЕРДЖЕННЯ',
    moveMode:'РЕЖИМ ПЕРЕСУВАННЯ', modeFree:'ВІЛЬНО', modeGrid:'СІТКА', done:'ГОТОВО', hide:'СХОВАТИ', show:'ПОКАЗАТИ',
    moveHint:'Тягни елемент або його мітку · подвійний клік скидає · стрілки зсувають · Esc завершує',
    notePlaceholder:'Напиши нотатку в редакторі.', noteField:'Напиши нотатку...',
    elBrand:'Верхній напис', elHero:'Годинник і дата', elAnalog:'Стрілковий годинник', elGrid:'Усі панелі', elNotes:'Нотатки', elProgress:'Прогрес', elPlayer:'Плеєр',
    elCustom1:'Власний напис 01', elCustom2:'Власний напис 02', elCustom3:'Власний напис 03', elSys:'Система', elMediaHub:'Медіа-хаб', elWk1:'Мій віджет 1', elWk2:'Мій віджет 2', elWk3:'Мій віджет 3', elWk4:'Мій віджет 4', elCal:'Календар', elAct:'Активність', elRem:'Нагадування', elFace:'Циферблат', elRings:'Комп’ютер', elNowp:'Зараз грає', elWxsq:'Погода (квадрат)', elBatr:'Батареї',
    hNotes:'// НОТАТКИ', hProgress:'// ПРОГРЕС', hSystem:'// СИСТЕМА', hPlayer:'// ПЛЕЄР', mDay:'ДЕНЬ', mWeek:'ТИЖДЕНЬ', mMonth:'МІСЯЦЬ', mYear:'РІК', dayWord:'ДЕНЬ'
  }
};

Object.assign(i18n.EN,{restart:'↻ RESTART',restartFull:'RESTART WALLPAPER',lockScreen:'🔒 SET LOCK SCREEN',lockScreenSuccess:'Wallpaper applied to Lock Screen!',subScenes:'LIVE WALLPAPERS',subMyBg:'MY WALLPAPERS',subDtheme:'SPECIAL THEMES',hostHint: 'Ctrl+Alt+E · FULLSCREEN',sysTitle:'SYSTEM',sysText:'Ctrl+Alt+E toggles fullscreen mode (or double-click the tray icon). Settings are saved automatically to a file and survive restarts.',autoLabel:'Start with Windows',autoSub:'Launch the wallpaper automatically when you sign in',toDesktop:'RETURN WALLPAPER TO DESKTOP',quit:'⏻ EXIT',quitFull:'EXIT PROGRAM',quitConfirm:'CLICK AGAIN TO EXIT',clockOn:'DIGITAL CLOCK: ON',clockOff:'DIGITAL CLOCK: OFF',dateOn:'DATE: ON',dateOff:'DATE: OFF',codeOn:'CODE TEXT: ON',codeOff:'CODE TEXT: OFF',subTpl:'TEMPLATES',subCol:'PALETTES',analogOn:'ANALOG CLOCK: ON',analogOff:'ANALOG CLOCK: OFF',tabLayout:'LAYOUT',tabStyle:'STYLE',moveText:'Drag elements on the desktop. On every tag: ✎ edits the text, − / + changes panel size, HIDE hides it.',templates:'CLOCK TEMPLATES',colors:'COLOR PALETTES',customColors:'CUSTOM COLORS',customPal:'Custom',cBg:'BACKGROUND',cText:'TEXT',cAccent:'ACCENT',cWarm:'DETAIL',notePlaceholder:'…',layoutSub:'Everything is edited right on the desktop.',tgChannel:'Telegram channel',editing:'EDITING',enter:'ENTER',ok:'OK'});
Object.assign(i18n.UA,{restart:'↻ ПЕРЕЗАПУСК',restartFull:'ПЕРЕЗАПУСТИТИ ШПАЛЕРУ',lockScreen:'🔒 НА ЕКРАН БЛОКУВАННЯ',lockScreenSuccess:'Шпалеру встановлено на екран блокування!',subScenes:'ЖИВІ ШПАЛЕРИ',subMyBg:'ВЛАСНІ ШПАЛЕРИ',subDtheme:'ОСОБЛИВІ ТЕМИ',hostHint: 'Ctrl+Alt+E · ПОВНИЙ ЕКРАН',sysTitle:'СИСТЕМА',sysText:'Ctrl+Alt+E вмикає й вимикає повноекранний режим (або подвійний клік по іконці в треї). Налаштування зберігаються автоматично у файл і не губляться після перезапуску.',autoLabel:'Запускати разом із Windows',autoSub:'Шпалера стартує сама, коли ти входиш у систему',toDesktop:'ПОВЕРНУТИ ШПАЛЕРУ НА РОБОЧИЙ СТІЛ',quit:'⏻ ВИЙТИ',quitFull:'ВИЙТИ З ПРОГРАМИ',quitConfirm:'НАТИСНИ ЩЕ РАЗ, ЩОБ ВИЙТИ',clockOn:'ЦИФРОВИЙ ГОДИННИК: УВІМК',clockOff:'ЦИФРОВИЙ ГОДИННИК: ВИМК',dateOn:'ДАТА: УВІМК',dateOff:'ДАТА: ВИМК',codeOn:'ТЕКСТ-КОД: УВІМК',codeOff:'ТЕКСТ-КОД: ВИМК',subTpl:'ШАБЛОНИ',subCol:'ПАЛІТРИ',analogOn:'СТРІЛКОВИЙ ГОДИННИК: УВІМК',analogOff:'СТРІЛКОВИЙ ГОДИННИК: ВИМК',tabLayout:'РОЗКЛАДКА',tabStyle:'СТИЛЬ',moveText:'Тягни елементи на робочому столі. На кожній мітці: ✎ — змінити текст, − / + — розмір панелі, СХОВАТИ — сховати.',templates:'ШАБЛОНИ ГОДИННИКА',colors:'КОЛЬОРОВІ ПАЛІТРИ',customColors:'ВЛАСНІ КОЛЬОРИ',customPal:'Власна',cBg:'ФОН',cText:'ТЕКСТ',cAccent:'АКЦЕНТ',cWarm:'ДЕТАЛІ',notePlaceholder:'…',layoutSub:'Усе редагується прямо на робочому столі.',tgChannel:'Telegram-канал',editing:'РЕДАГУЄМО',enter:'ENTER',ok:'ОК'});
Object.assign(i18n.EN,{gpuLabel:'Use graphics card (GPU)',gpuSub:'Drawing, animations and video decoding run on the graphics card instead of the processor. Changing it restarts the wallpaper.'});
Object.assign(i18n.UA,{gpuLabel:'Відеокарта замість процесора (GPU)',gpuSub:'Малювання, анімації та декодування відео виконує відеокарта, а не процесор. Після зміни шпалери перезапускаються.'});
Object.assign(i18n.EN,{megaLabel:'MEGA optimization',megaSub:'While a maximized or fullscreen window covers the screen (game, video, browser), the picture sleeps: nothing is drawn and nothing is polled. It wakes up by itself.'});
Object.assign(i18n.UA,{megaLabel:'МЕГА оптимізація',megaSub:'Поки вікно на весь екран або розгорнуте (гра, відео, браузер) закриває робочий стіл, картинка спить: нічого не малюється й не опитується. Прокидається сама.'});
Object.assign(i18n.EN,{dskFxLabel:'Wallpaper sees the whole desktop',dskFxSub:'The mouse movement and clicks on the empty desktop reach the wallpaper (cursor trail, click effect). The desktop and icons work as usual.',dskT0:'UNDER ICONS',dskT1:'SHORT',dskT2:'OFF',dskTitle:'DESKTOP CLICKS & EDIT',dskText:'Controls how the wallpaper takes the mouse while the icons stay visible. Needs the standalone program (YamatoDesktop.exe).',dskClickLabel:'Widgets clickable without Edit',dskClickSub:'Buttons, sliders and dragging on widgets work straight on the desktop. OFF: widgets are only touched in Edit mode.',dskEmbedLabel:'Edit mode keeps the icons',dskEmbedSub:'Edit / the editor no longer cover the screen: the wallpaper stays behind the icons. OFF: the old fullscreen Edit.',dskAllLabel:'Edit works everywhere on the screen',dskAllSub:'While editing, the mouse goes to the wallpaper over the whole screen (the icons stay visible but are not clickable). OFF: only over widgets and edit panels.',dskTypeLabel:'Typing in text fields',dskTypeSub:'HIDDEN: the picture stays behind the icons and the keys are passed to it (default; if they do not arrive after 3 keys it switches to SHORT by itself). SHORT: while you type the picture briefly leaves the icon layer. OFF: typing on the desktop is not possible.'});
Object.assign(i18n.UA,{dskFxLabel:'Шпалери бачать весь стіл',dskFxSub:'Рух миші та кліки по порожньому столу доходять до шпалер (слід від курсора, ефект кліку). Стіл та іконки працюють як завжди.',dskT0:'ПІД ІКОНКАМИ',dskT1:'КОРОТКО',dskT2:'ВИМК',dskTitle:'КЛІКИ ПО СТОЛУ ТА РЕДАГУВАННЯ',dskText:'Як шпалери беруть мишу, поки іконки лишаються видні. Потрібна окрема програма (YamatoDesktop.exe).',dskClickLabel:'Віджети натискаються без Edit',dskClickSub:'Кнопки, повзунки й перетягування на віджетах працюють прямо на столі. ВИМК: віджетів торкаєшся лише в режимі Edit.',dskEmbedLabel:'Edit лишає іконки',dskEmbedSub:'Edit / редактор більше не закривають екран: шпалери лишаються під іконками. ВИМК: старий Edit на весь екран.',dskAllLabel:'Edit працює по всьому екрану',dskAllSub:'Під час редагування миша йде у шпалери по всьому екрану (іконки видно, але не натискаються). ВИМК: лише над віджетами та панелями редагування.',dskTypeLabel:'Друк у полях',dskTypeSub:'ПІД ІКОНКАМИ: картинка не рухається, клавіші передаються їй (за замовчуванням; якщо після 3 клавіш вони не дійшли, сама перемикається на КОРОТКО). КОРОТКО: поки друкуєш, картинка на мить виходить із шару іконок. ВИМК: друкувати на столі не можна.'});
Object.assign(i18n.EN,{hkTitle:'HOTKEYS',hkText:'Click a button, then press the combination you want: two of Ctrl, Alt, Shift (or Win) plus a key. Esc cancels. It is saved at once and works without a restart.',hkEditLabel:'Fullscreen mode',hkEditSub:'Expands wallpaper to fullscreen (Full)',hkAssistLabel:'AI chat / voice',hkAssistSub:'Opens and closes the chat with the microphone',hkMediaLabel:'Media play / pause',hkMediaSub:'Ctrl+Alt+M by default — sends Play/Pause to the system',hkDeskLabel:'Boss key (hide / show)',hkDeskSub:'Ctrl+Alt+D by default — collapses the wallpaper to the background',hkRandomLabel:'Random style',hkFindLabel:'Search',hkFindSub:'Programs, windows and files from anywhere. Alt+Space by default, Backspace switches it off',hkOffDone:'The key is switched off.',hkRandomSub:'Ctrl+Alt+R by default — randomises wallpaper, palette and template',hkPress:'Press keys…',hkPressSub:'Press the new combination (Esc to cancel)…',hkSaved:'Saved: ',hkBusy:'This combination is already used by another program. Try a different one.',hkSame:'This combination is already used for the other action.',hkInvalid:'Use two of Ctrl, Alt, Shift (or Win) together with a key. A single modifier would break normal shortcuts like Ctrl+C.',hkNoKey:'This key cannot be used as a hotkey.',hkErr:'Could not change the hotkey.',hkReset:'RESET HOTKEYS TO DEFAULT',hkResetDone:'Default hotkeys restored.',hkBadStart:'Taken by another program, does not work: ',btnRandomLook:'🎲 RANDOM STYLE'});
Object.assign(i18n.UA,{hkTitle:'ГАРЯЧІ КЛАВІШІ',hkText:'Натисни кнопку, потім потрібну комбінацію: два з Ctrl, Alt, Shift (або Win) плюс клавіша. Esc — скасувати. Зберігається одразу, перезапуск не потрібен.',hkEditLabel:'Повноекранний режим',hkEditSub:'Розгортає шпалери на весь екран (Full)',hkAssistLabel:'ШІ-чат / голос',hkAssistSub:'Відкриває й закриває чат із мікрофоном',hkMediaLabel:'Медіа відтворення / пауза',hkMediaSub:'Ctrl+Alt+M за замовчуванням — надсилає Play/Pause у систему',hkDeskLabel:'Клавіша боса (сховати / показати)',hkDeskSub:'Ctrl+Alt+D за замовчуванням — згортає шпалеру у фон',hkRandomLabel:'Випадковий стиль',hkFindLabel:'Пошук',hkFindSub:'Програми, вікна й файли з будь-якого місця. За замовчуванням Alt+Space, Backspace вимикає',hkOffDone:'Клавішу вимкнено.',hkRandomSub:'Ctrl+Alt+R за замовчуванням — рандомізує шпалеру, палітру, шаблон',hkPress:'Натисни клавіші…',hkPressSub:'Натисни нову комбінацію (Esc — скасувати)…',hkSaved:'Збережено: ',hkBusy:'Ця комбінація вже зайнята іншою програмою. Спробуй іншу.',hkSame:'Ця комбінація вже призначена для іншої дії.',hkInvalid:'Потрібні два з Ctrl, Alt, Shift (або Win) плюс клавіша. Один модифікатор зламає звичайні скорочення на кшталт Ctrl+C.',hkNoKey:'Цю клавішу не можна використати як гарячу.',hkErr:'Не вдалося змінити гарячу клавішу.',hkReset:'СКИНУТИ ГАРЯЧІ КЛАВІШІ',hkResetDone:'Стандартні гарячі клавіші повернуто.',hkBadStart:'Зайнято іншою програмою, не працює: ',btnRandomLook:'🎲 ВИПАДКОВИЙ ВИГЛЯД'});

/* ---------- elements & defaults ---------- */
const editKeyList = ['brand','heroGroup','analog','bottomGrid','notesPanel','aiPanel','progressPanel','sysPanel','mediaPanel','timer','daily','calc','pct','musicw','chaos','weather','mediaHub','wk1','wk2','wk3','wk4','custom1','custom2','custom3','cal','rem','face','rings','nowp','wxsq','batr','act'];   // 2.0: cal / rem = the small square widgets (sq2.js)
const elementIds  = {cal:'calWidget',rem:'remWidget',face:'faceWidget',rings:'ringsWidget',nowp:'nowpWidget',wxsq:'wxsqWidget',batr:'batrWidget',act:'actWidget',brand:'brandText',heroGroup:'heroCopy',analog:'analogWrap',bottomGrid:'bottomGrid',notesPanel:'notesPanel',aiPanel:'aiPanel',progressPanel:'progressPanel',sysPanel:'sysPanel',mediaPanel:'mediaPanel',timer:'timerWidget',daily:'dailyWidget',calc:'calcWidget',pct:'pctWidget',musicw:'mwWidget',chaos:'chaosWidget',weather:'weatherWidget',mediaHub:'mediaHubWidget',wk1:'wkWidget1',wk2:'wkWidget2',wk3:'wkWidget3',wk4:'wkWidget4',custom1:'customText1',custom2:'customText2',custom3:'customText3'};
const chipNames   = {cal:'elCal',rem:'elRem',face:'elFace',rings:'elRings',nowp:'elNowp',wxsq:'elWxsq',batr:'elBatr',act:'elAct',brand:'elBrand',heroGroup:'elHero',analog:'elAnalog',bottomGrid:'elGrid',notesPanel:'elNotes',aiPanel:'elAi',progressPanel:'elProgress',sysPanel:'elSys',mediaPanel:'elPlayer',timer:'elTimer',daily:'elDaily',calc:'elCalc',pct:'elPct',musicw:'elMusicW',chaos:'elChaos',weather:'elWeather',mediaHub:'elMediaHub',wk1:'elWk1',wk2:'elWk2',wk3:'elWk3',wk4:'elWk4',custom1:'elCustom1',custom2:'elCustom2',custom3:'elCustom3'};
const textKeys    = ['brand','custom1','custom2','custom3'];
const panelKeys   = ['notesPanel','progressPanel','sysPanel','mediaPanel'];
const defaultOffsets = {brand:[0,0],heroGroup:[0,-2],analog:[0,-2],bottomGrid:[0,2],notesPanel:[0,0],aiPanel:[0,0],progressPanel:[0,0],sysPanel:[0,0],mediaPanel:[0,0],timer:[0,0],daily:[0,0],calc:[0,0],pct:[0,0],musicw:[0,0],chaos:[0,0],weather:[0,0],mediaHub:[0,0],wk1:[-5,-4],wk2:[5,-4],wk3:[-5,-1],wk4:[5,-1],custom1:[0,0],custom2:[0,0],custom3:[0,0],cal:[0,0],rem:[0,0],face:[0,0],rings:[0,0],nowp:[0,0],wxsq:[0,0],batr:[0,0],act:[0,0]};
/* the player only exists in Wallpaper Engine (Media Integration); the standalone host has no media API, so it is hidden there */
/* the AI panel needs the standalone host (local bridge to Ollama), so Wallpaper Engine / Lively keep the player instead */
const chipKeys = (HOST ? editKeyList.filter(k => k !== 'mediaPanel') : editKeyList.filter(k => k !== 'aiPanel' && k !== 'sysPanel'));   // Release 1.1: the AI widget is back (standalone program only; it is installed in the WIDGETS tab)   // 2.9: the system panel reads CPU/RAM/GPU from the host, so it is host-only too
/* 3.47: default look of the music visualiser (see sanitizeMusic) */
const MX_DEF = {style: 0, n: 48, hgt: 20, pos: 0, mir: 0, col: 0, hue: 200, op: 92, gap: 40, peak: 1, smooth: 50, glow: 0, beat: 1, spark: 0, vm: 0, est: 2, eint: 100, efade: 70, edep: 100, ebas: 70, ecor: 1, elin: 1, eop: 100, ecol: 0, ehue: 260, ebl: 1, ehgt: 100, eshp: 60, ethr: 50};
/* 3.96: toggles of the wallpaper effects and small touches (see wallfx.js): par parallax, rip click ripples, trl star trail, star lucky star, grt greeting, cnf confetti, egg secret code, day wallpaper of the day (dl = the date it was last applied) */
const WFX_DEF = {par:1, rip:0, trl:0, star:1, grt:0, cnf:0, egg:0, day:0, fin:1, dl:0};   // 3.99: fin = film finish (grain + vignette)
function sanitizeWfx(w) {
  w = (w && typeof w === 'object') ? w : {}; const o = {};
  for (const k in WFX_DEF) o[k] = k === 'dl' ? ((Number.isInteger(w.dl) && w.dl >= 0 && w.dl < 30000000) ? w.dl : 0) : (w[k] === undefined ? WFX_DEF[k] : (w[k] ? 1 : 0));
  return o;
}
/* YD Release: own widgets (% and music), look of all widgets, clock settings, free dragging outside the edit mode (see widgets2.js) */
const W2_DEF = {
  pct: {size:2, st:0, lap:1, dev:1, ex:[]},   // the % widget is now only the laptop battery (day / week / year live in the Progress panel)
  mw:  {size:2, eq:1, art:1, lvl:1, st:0, ctl:1, web:1, lay:null, skin:'classic'},   // lay = null (the old fixed look) or {o: order of the parts, h: hidden parts} (see MW_PARTS in widgets2.js)
  fm:  {on:1, shift:1, cell:48},
  wl:  {r:0, bl:0, bg:0, bd:1, sz:100, ds:0, pd:{}, nfs:16},   // Release 1.1: ds = widget design (0 = standard, 1..29), pd = own design of single widgets {key: design}; nfs = notes font size px
  cx:  {cur:0, clk:0, col:0, hex:'#73a8d4', sz:100, am:100},   // 4.1: effect that follows the mouse (0 off, 1 trail, 2 sparkles, 3 comet, 4 ring, 5 bubbles, 6 aura) + effect on click (0 off, 1 ripple, 2 burst, 3 stars, 4 shockwave, 5 confetti)
  wz:  {on:1, s:{}, lk:{}},   // 4.1: own width x height of each widget, set by dragging its edge / corner (s = {key: [w, h]})
  ed:  {a:100, dim:64, bl:8, w:100, h:100, r:18, th:0, ly:0},   // Editor window look (ui2.js): a = window background opacity %, dim = darkening of the wallpaper behind %, bl = blur of the wallpaper behind px, w / h = window size %, r = corner radius px, th = design 0..4
  snow: {on:0, n:50, sz:45, sp:45, wd:15, op:85, lay:1},   // Release 1.4 part 25: snow over the whole desktop (snow.js): on, amount, size, speed, wind, opacity, lies on the widgets
  wx:  {e:0, h:0},   // Release 1.4 part 21: e = widgets stand out from the background, h = widgets hidden (wx.js)
  eu:  {x:-1, y:-1, a:0, m:1, s:'r', d:26, z:14},   // 4.0: place of the EDIT button + hint (% of the screen), -1 = default (right edge, middle); a = 1: the panel (EDIT / EXIT ...) is hidden until the mouse comes to its place (1.3.49)
  mons: {snd:0, m:{}, w:0, x:-1, y:-1},   // Release 1.4 part 11: settings PER MONITOR (mons.js): snd = the ONLY monitor that plays the wallpaper sound; m = {id: {p: paused, dim, bl, fit (-1 = as in MY WALLPAPERS)}}
  mybg: {on:0, pl:0, f:'', u:'', w:'', wt:'', wf:'', wp:{}, fit:0, dim:0, bl:0, snd:0, vol:50, hp:0, yt:'', fn:''},   // Release 1.3 part 3: the user's own picture / GIF / video as the wallpaper background (mybg.js; the file lives in the host's media folder)
  clk: {h12:0, sec:1, cs:100, font:0, dfmt:0, as:100, hand:1, smooth:1, ticks:0, cpx:0, apx:0, aon:-1, don:-1, dateon:-1, ds:-1, ast:-1, lz:1, blink:0, dcol:0, dhex:'#73a8d4', anum:0, adate:0, acol:0, lgo:10, lgw:500, lga:1, ndq:0, nds:1, ndd:1, ndg:1}   // Release 1: cpx / apx = own size in px of the digital (font) / analog (diameter) clock, 0 = automatic
};
/* Release 1.4 part 5: checks for state.mybg of an imported Wallpaper Engine wallpaper. A path inside the wallpaper folder: "/" only, no "..", no drive, no odd characters.
   Property overrides: {name: number | boolean | text}, plain names, at most 60, text up to 200 characters (only the wallpaper's own script reads them, inside its sandboxed frame). */
function sanitizeWePath(p) {
  if (typeof p !== 'string' || !p || p.length > 200) return false; const seg = p.split('/'); if (seg.length > 12) return false;
  return seg.every(x => x && x.length <= 100 && x !== '.' && x !== '..' && !/[\\:*?"<>|\u0000-\u001f]/.test(x) && !/[. ]$/.test(x));
}
function sanitizeWeProps(v) {
  const o = {}; if (!v || typeof v !== 'object' || Array.isArray(v)) return o; let n = 0;
  for (const k of Object.keys(v)) { if (n >= 60) break; if (!/^[A-Za-z0-9_]{1,40}$/.test(k)) continue; const x = v[k]; if (typeof x === 'number' && Number.isFinite(x)) o[k] = Math.max(-1e9, Math.min(1e9, x)); else if (typeof x === 'boolean') o[k] = x; else if (typeof x === 'string') o[k] = x.slice(0, 200); else continue; n++; }
  return o;
}
/* Release 1.4 part 11: settings per monitor (mons.js). Works on a partial object ({mons}) too, the extra monitors use it for the live update. */
/* Release 1.4 part 28: the WORKSHOP state. Only the shape is checked here (types, sizes, ids); the contents of a widget are cleaned again by wk.js every time it is drawn, so a hand-edited or imported file cannot do more than a widget made in the editor. */
function sanitizeWk(w) {
  w = (w && typeof w === 'object') ? w : {};
  const str = (v, n) => typeof v === 'string' ? v.slice(0, n) : '', lib = [], seen = new Set();
  (Array.isArray(w.lib) ? w.lib : []).slice(0, 60).forEach(it => {
    if (!it || typeof it !== 'object') return;
    const id = typeof it.id === 'string' && /^[A-Za-z0-9_-]{1,24}$/.test(it.id) ? it.id : ''; if (!id || seen.has(id)) return; seen.add(id);
    const o = {id, name: str(it.name, 40) || 'Widget', kind: it.kind === 'code' ? 'code' : 'blocks', au: it.au ? 1 : 0, ok: (Array.isArray(it.ok) ? it.ok : []).filter(p => ['sys', 'media', 'net', 'ctl'].includes(p)).filter((p, i, a) => a.indexOf(p) === i)};
    if (o.kind === 'code') { const c = (it.code && typeof it.code === 'object') ? it.code : {}; o.code = {html: str(c.html, 60000), css: str(c.css, 60000), js: str(c.js, 60000)}; o.need = (Array.isArray(it.need) ? it.need : []).filter(p => ['sys', 'media', 'net', 'ctl'].includes(p)).filter((p, i, a) => a.indexOf(p) === i); }
    else { let j = '{}'; try { j = JSON.stringify(it.spec); } catch (_) {} o.spec = (it.spec && typeof it.spec === 'object' && !Array.isArray(it.spec) && j.length < 80000) ? JSON.parse(j) : {}; }
    if (it.look && typeof it.look === 'object') { const l = it.look, k = {}, n = Number; if (n.isInteger(n(l.sk)) && n(l.sk) >= 1 && n(l.sk) <= 6) k.sk = n(l.sk); if (typeof l.ac === 'string' && /^#[0-9a-fA-F]{6}$/.test(l.ac)) k.ac = l.ac.toLowerCase(); if (l.r !== '' && l.r !== null && l.r !== undefined && n.isFinite(n(l.r)) && n(l.r) >= 0 && n(l.r) <= 44) k.r = Math.round(n(l.r)); if (n.isFinite(n(l.op)) && n(l.op) >= 15 && n(l.op) < 100) k.op = Math.round(n(l.op)); if (l.hd === 0 || l.hd === false) k.hd = 0; if (n.isFinite(n(l.sc)) && n(l.sc) >= 80 && n(l.sc) <= 140 && n(l.sc) !== 100) k.sc = Math.round(n(l.sc)); if (Object.keys(k).length) o.look = k; }   // part 36: the look of a Workshop widget survives saving
    lib.push(o);
  });
  const slots = {}; ['wk1', 'wk2', 'wk3', 'wk4'].forEach(k => { const v = w.slots && w.slots[k]; slots[k] = (typeof v === 'string' && seen.has(v)) ? v : ''; });
  return {v: 1, lib, slots};
}
function sanitizeMons(s) {
  const nm = (v, lo, hi, d) => Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v))) : d;
  const o = (s.mons && typeof s.mons === 'object') ? s.mons : {}, mm = (o.m && typeof o.m === 'object') ? o.m : {}, r = {};
  for (let i = 0; i < 8; i++) { const x = mm[i]; if (x && typeof x === 'object') { const e = {p: x.p ? 1 : 0, dim: nm(x.dim, -1, 90, -1), bl: nm(x.bl, -1, 30, -1), fit: nm(x.fit, -1, 2, -1), own: i && x.own ? 1 : 0}; if (e.p || e.own || e.dim >= 0 || e.bl >= 0 || e.fit >= 0) r[i] = e; } }
  s.mons = {snd: nm(o.snd, 0, 7, 0), sync: o.sync === 0 ? 0 : 1, m: r, w: o.w ? 1 : 0, x: nm(o.x, -1, 98, -1), y: nm(o.y, -1, 98, -1)};   // w = the mini player on the wallpaper (mons.js), x / y = its place in % of the screen (-1 = default)
}
function sanitizeW2(s) {
  const nm = (v, lo, hi, d) => Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v))) : d, bo = (v, d) => v === undefined ? d : (v ? 1 : 0);
  const p = (s.pct && typeof s.pct === 'object') ? s.pct : {}, m = (s.mw && typeof s.mw === 'object') ? s.mw : {}, f = (s.fm && typeof s.fm === 'object') ? s.fm : {}, w = (s.wl && typeof s.wl === 'object') ? s.wl : {}, c = (s.clk && typeof s.clk === 'object') ? s.clk : {}, D = W2_DEF;
  s.pct = {size: nm(p.size, 0, 4, 2), st: nm(p.st, 0, 2, 0), lap: bo(p.lap, 1), dev: bo(p.dev, 1), ex: (Array.isArray(p.ex) ? p.ex : []).filter(x => typeof x === 'string' && x.length && x.length < 80).slice(0, 60)};
  if (!s.yd4) {   // 4.0, one time: Glass template + dark palette (Midnight Blue), plain text clock, no code text
    s.yd4 = 1; s.tpl = 8; s.palette = YD_PAL_MID; s.dtheme = 0;
    for (const k in s.show) if (s.show[k]) s.show[k].code = false;
    s.show[8] = {analog: false, clock: true, date: true, code: false};
  }
  { const r = (s.rnd && typeof s.rnd === 'object') ? s.rnd : {}, o = {}; ['sc','th','pal','tpl','fx'].forEach(k => o[k] = r[k] === undefined ? ((k === 'sc' || k === 'th') ? 1 : 0) : (r[k] ? 1 : 0)); if (!o.sc && !o.th && !o.pal && !o.tpl && !o.fx) o.sc = 1; s.rnd = o; }   // 1.2: what the RANDOM button may change
  for (const k in (s.show || {})) if (s.show[k]) s.show[k].code = false;   // 1.2: the code-text clock was removed for good
  if (!s.ydm) { s.ydm = 1; if (s.hidden) s.hidden.aiPanel = true; }   // one time: the AI panel is off by default (it can be installed in the WIDGETS tab)
  if (!s.ydwk34) { s.ydwk34 = 1; const sp = {wk1: [-5, -4], wk2: [5, -4], wk3: [-5, -1], wk4: [5, -1]}; if (s.offsets) for (const k in sp) if (Array.isArray(s.offsets[k]) && s.offsets[k][0] === 0 && s.offsets[k][1] === 0) s.offsets[k] = sp[k]; }   // part 34, one time: the 4 Workshop slots no longer pile up on one spot
  if (!s.yd13o) { s.yd13o = 1; const z = k => Array.isArray(s.offsets && s.offsets[k]) && s.offsets[k][0] === 0 && s.offsets[k][1] === 0; if (s.offsets && z('heroGroup') && z('analog') && z('bottomGrid')) { s.offsets.heroGroup = [0, -2]; s.offsets.analog = [0, -2]; s.offsets.bottomGrid = [0, 2]; } }   // 1.3, one time: only if all three still stand on the old default place (nobody moved them)
  if (!s.yd41m) { s.yd41m = 1; if (s.music && Number.isFinite(s.music.gain) && s.music.gain >= 100) s.music.gain = 60; }   // 4.1, one time: the sound visualisation was too sensitive and jerky -> lower sensitivity (can be raised again in the music settings)
  s.mw = {size: nm(m.size, 0, 4, 2), eq: bo(m.eq, 1), art: bo(m.art, 1), lvl: bo(m.lvl, 1), st: nm(m.st, 0, 2, 0), ctl: bo(m.ctl, 1), web: bo(m.web, 1), lay: null, skin: 'classic'};   // 1.4 part 16: the old look (prev / play / next) is the default, 'modern' = stop + heart
  { const o = (s.pn && typeof s.pn === 'object') ? s.pn : {f: s.dk === 4 || s.dk === 7 ? 'bar' : 'dock', a: s.eu && s.eu.a};   // 2.0 (panel.js): the control panel; the old looks (dk, dkc, eu) become one of the three forms
if (!o.v && o.f === 'edge') o.f = 'dock';   // v: the dock became the default, once for everybody; picked again after that, the edge stays
    const bar = o.f === 'bar', sd = ['r', 'l', 't', 'b'];   // the old form 'bar' = only the top bar
    s.pn = {v: 1, f: bar ? 'none' : ['edge', 'dock', 'none'].includes(o.f) ? o.f : 'dock', s: sd.includes(o.s) ? o.s : 'r', p: Number.isFinite(o.p) ? Math.min(100, Math.max(0, o.p)) : 50, d: sd.includes(o.d) ? o.d : 'b', a: o.a ? 1 : 0, b: bar || o.f === 'none' || o.b ? 1 : 0, w: o.w === 0 ? 0 : 1}; delete s.eu; delete s.dk; delete s.dkc; }
  s.fm = {on: bo(f.on, 1), shift: bo(f.shift, 1), cell: [24, 32, 48, 64].includes(f.cell) ? f.cell : 48};
  const ed = (s.ed && typeof s.ed === 'object') ? s.ed : {}; s.ed = {a: nm(ed.a, 30, 100, 100), dim: nm(ed.dim, 0, 90, 64), bl: nm(ed.bl, 0, 40, 8), w: nm(ed.w, 70, 150, 100), h: nm(ed.h, 70, 130, 100), r: nm(ed.r, 0, 32, 18), th: nm(ed.th, 0, 12, 0), ly: nm(ed.ly, 0, 9, 9), v2: ed.v2 ? 1 : 0, adv: ed.adv ? 1 : 0};   // adv: all tabs (else the simple set + HOME, simple2.js). 2.0: layout 9 = Yamato 2.0 (the default), v2 = moved to it once   // editor window look (ui2.js)
  const WD_N = 33, WD_KEYS = ['notesPanel', 'progressPanel', 'sysPanel', 'mediaPanel', 'timer', 'daily', 'calc', 'pct', 'musicw', 'aiPanel', 'weather', 'chaos', 'mediaHub'], wpd = {};
  if (w.pd && typeof w.pd === 'object' && !Array.isArray(w.pd)) WD_KEYS.forEach(k => { if (Number.isFinite(w.pd[k])) wpd[k] = Math.min(WD_N, Math.max(0, Math.round(w.pd[k]))); });
  s.wl = {r: nm(w.r, 0, 28, 0), bl: nm(w.bl, 0, 30, 0), bg: nm(w.bg, 0, 90, 0), bd: bo(w.bd, 1), sz: nm(w.sz, 60, 150, 100), ds: nm(w.ds, 0, WD_N, 0), pd: wpd, nfs: nm(w.nfs, 10, 44, 16)};
  const z = (s.wz && typeof s.wz === 'object') ? s.wz : {}, zs = {};   // 4.1: own widget sizes
  for (const k of ['timer', 'daily', 'calc', 'pct', 'musicw', 'aiPanel', 'weather', 'chaos', 'notesPanel', 'progressPanel', 'sysPanel', 'mediaPanel', 'wk1', 'wk2', 'wk3', 'wk4', 'cal', 'rem', 'face', 'rings', 'nowp', 'wxsq', 'batr', 'act']) { const a = z.s && z.s[k]; if (Array.isArray(a) && a.length === 2 && a.every(Number.isFinite)) zs[k] = [nm(a[0], 180, 900, 300), nm(a[1], 170, 1000, 336)]; }
  const zl = {}; if (z.lk && typeof z.lk === 'object') for (const k of ['timer', 'daily', 'calc', 'pct', 'musicw', 'aiPanel', 'weather', 'chaos', 'notesPanel', 'progressPanel', 'sysPanel', 'mediaPanel', 'wk1', 'wk2', 'wk3', 'wk4', 'cal', 'rem', 'face', 'rings', 'nowp', 'wxsq', 'batr', 'act']) if (z.lk[k]) zl[k] = 1;   // 4.2: locked widgets (cannot be moved by accident)
  s.wz = {on: bo(z.on, 1), s: zs, lk: zl};
  if (!s.ydmw) { s.ydmw = 1; if (s.hidden) s.hidden.musicw = false; if (s.offsets) s.offsets.musicw = [0, 0]; delete s.wz.s.musicw; }   // Release 1, one time: the player widget is ON and sits in the bottom row between NOTES and PROGRESS
  if (!s.ydwz4) { s.ydwz4 = 1; s.wz.s = {}; }   // Release 1.4, one time: the standard size changed (10 cells wide), old own sizes are dropped
  if (!s.ydwz3) { s.ydwz3 = 1; s.wz.s = {}; }   // Release 1.4, one time: old own widget sizes are dropped so every widget takes the new standard size (resize again if you want)
  const x = (s.cx && typeof s.cx === 'object') ? s.cx : {};
  if (!s.yd42c) { s.yd42c = 1; s.yd41c = 1; x.cur = 0; x.clk = 0; s.wfx = Object.assign({}, (s.wfx && typeof s.wfx === 'object') ? s.wfx : {}, {trl: 0}); }   // 4.2, one time: no cursor glow, no click burst and no star trail by default (all can be turned on in WIDGETS -> CURSOR EFFECTS / wallpaper effects)   // 4.1, one time: the default is the comet with a glowing trail + a burst on click
  s.cx = {cur: nm(x.cur, 0, 6, 0), clk: nm(x.clk, 0, 5, 0), col: nm(x.col, 0, 3, 0), hex: /^#[0-9a-f]{6}$/i.test(x.hex) ? x.hex : '#73a8d4', sz: nm(x.sz, 50, 200, 100), am: nm(x.am, 30, 200, 100)};
  const shd = (s.show && s.show[s.tpl]) || tplDef(s.tpl), tri = (v, d) => (v === 0 || v === 1) ? v : (d ? 1 : 0);   // 1.4: the clock switches are no longer stored per template (-1 = not decided yet: take the old value of the current template once)
  s.clk = {h12: bo(c.h12, 0), sec: bo(c.sec, 1), cs: nm(c.cs, 60, 160, 100), font: nm(c.font, 0, 4, 0), dfmt: nm(c.dfmt, 0, 6, 0), as: nm(c.as, 60, 150, 100), hand: bo(c.hand, 1), smooth: bo(c.smooth, 1), ticks: nm(c.ticks, 0, 3, 0),
    aon: tri(c.aon, shd.analog), don: tri(c.don, shd.clock), dateon: tri(c.dateon, shd.date), ds: nm(c.ds, -1, YD_DS_N - 1, -1), ast: nm(c.ast, -1, YD_AS_N - 1, -1), lz: bo(c.lz, 1), blink: bo(c.blink, 0), dcol: nm(c.dcol, 0, 4, 0), dhex: /^#[0-9a-f]{6}$/i.test(c.dhex) ? c.dhex : '#73a8d4', anum: nm(c.anum, 0, 3, 0), adate: bo(c.adate, 0), acol: nm(c.acol, 0, 3, 0),
    lgo: nm(c.lgo, 0, 70, 10), lgw: nm(c.lgw, 200, 800, 500), lga: bo(c.lga, 1), ndq: bo(c.ndq, 0), nds: bo(c.nds, 1), ndd: bo(c.ndd, 1), ndg: bo(c.ndg, 1),   // clk3.js
    cpx: (Number.isFinite(c.cpx) && c.cpx >= 40) ? Math.min(320, Math.round(c.cpx)) : 0, apx: (Number.isFinite(c.apx) && c.apx >= 120) ? Math.min(800, Math.round(c.apx)) : 0};
  { const m = (s.mybg && typeof s.mybg === 'object') ? s.mybg : {}, ok = typeof m.f === 'string' && /^bg_\d+\.[a-z0-9]{2,5}$/.test(m.f);
    const okU = typeof m.u === 'string' && m.u.length <= 2000 && /^https:\/\/[^\s\/@?#]+\/[^\s?#]*\.(mp4|m4v|webm|ogv)(\?[^\s#]*)?$/i.test(m.u);   // Release 1.4 part 19: a direct https link to a video file (Media Hub / playlist), played from the link, nothing is stored
    const okW = typeof m.w === 'string' && /^w[0-9a-f]{12}$/.test(m.w) && ['video', 'web', 'img'].includes(m.wt) && sanitizeWePath(m.wf);   // part 5: an imported Wallpaper Engine wallpaper (id, kind, file inside its folder)
    s.mybg = {on: ((ok || okW || okU) && m.on) ? 1 : 0, pl: (m.pl && (ok || okU) && !okW) ? 1 : 0, f: (ok && !okW && !okU) ? m.f : '', u: (okU && !okW) ? m.u : '', w: okW ? m.w : '', wt: okW ? m.wt : '', wf: okW ? m.wf : '', wp: okW ? sanitizeWeProps(m.wp) : {}, fit: nm(m.fit, 0, 2, 0), dim: nm(m.dim, 0, 90, 0), bl: nm(m.bl, 0, 30, 0), snd: m.snd ? 1 : 0, vol: nm(m.vol, 0, 100, 50), hp: 0, yt: (ok && !okW && typeof m.yt === 'string') ? m.yt.replace(/[\u0000-\u001f<>]/g, '').slice(0, 120) : '', fn: ((ok || okU) && !okW && typeof m.fn === 'string') ? m.fn.replace(/[\u0000-\u001f<>]/g, '').slice(0, 90) : '',
      // 2.0 stage 3 (mb2.js): play once / speed / zoom / focus point, and the names of the files of the own library
      once: m.once ? 1 : 0, rate: [.5, .75, 1, 1.25, 1.5, 2].includes(m.rate) ? m.rate : 1, z: nm(m.z, 100, 200, 100), pos: ['', 'left', 'right', 'top', 'bottom', 'left top', 'right top', 'left bottom', 'right bottom'].includes(m.pos) ? m.pos : '',
      lib: (() => { const o = {}, l = (m.lib && typeof m.lib === 'object') ? m.lib : {}; let k = 0; for (const f in l) { if (k >= 200) break; if (/^bg_\d+\.[a-z0-9]{2,5}$/.test(f) && typeof l[f] === 'string') { o[f] = l[f].replace(/[\u0000-\u001f<>]/g, '').slice(0, 90); k++; } } return o; })()}; }   // snd / vol: sound of the video (own file, YouTube, Wallpaper Engine) - off by default   // part 3 + 5
  sanitizeMons(s);   // Release 1.4 part 11
  s.wx = {e: (s.wx && s.wx.e) ? 1 : 0, h: (s.wx && s.wx.h) ? 1 : 0};   // part 21
  { const o = (s.snow && typeof s.snow === 'object') ? s.snow : {}, c = (v, lo, hi, d) => { v = Number(v); return isFinite(v) ? Math.max(lo, Math.min(hi, Math.round(v))) : d; };   // part 25
    s.snow = {on: o.on ? 1 : 0, n: c(o.n, 1, 100, 50), sz: c(o.sz, 0, 100, 45), sp: c(o.sp, 0, 100, 45), wd: c(o.wd, -100, 100, 15), op: c(o.op, 20, 100, 85), lay: o.lay === 0 ? 0 : 1}; }
  if (s.clk.dfmt === 3) { s.clk.dfmt = 0; s.clk.dateon = 0; }   // 1.4: the old date format HIDE is now the date switch
  // Release 1.4 part 13-15: music playlists, favorites, media hub
  if (!Array.isArray(s.favMusic)) s.favMusic = [];
  s.favMusic = s.favMusic.filter(x => x && typeof x === 'object').slice(0, 500);
  if (!s.userPlaylists || typeof s.userPlaylists !== 'object' || Array.isArray(s.userPlaylists)) s.userPlaylists = {};
  for (const id in s.userPlaylists) {
    const pl = s.userPlaylists[id];
    if (!pl || typeof pl !== 'object' || typeof pl.name !== 'string') { delete s.userPlaylists[id]; continue; }
    if (!Array.isArray(pl.items)) pl.items = [];
    pl.items = pl.items.filter(x => x && typeof x === 'object' && typeof x.url === 'string').slice(0, 500);
  }
  if (!Object.keys(s.userPlaylists).length) {
    s.userPlaylists = {pl_default: {id: 'pl_default', name: s.uiLang === 'EN' ? 'My Playlist' : 'Мій плейлист', items: []}};
  }
  if (!s.activePlaylistId || !s.userPlaylists[s.activePlaylistId]) s.activePlaylistId = Object.keys(s.userPlaylists)[0];
  if (!s.videoPlaylist || typeof s.videoPlaylist !== 'object') s.videoPlaylist = {items: [], loop: 'all', curIdx: 0};
  if (!Array.isArray(s.videoPlaylist.items)) s.videoPlaylist.items = [];
  s.videoPlaylist.items = s.videoPlaylist.items.filter(it => it && typeof it === 'object' && typeof it.url === 'string' && it.url).slice(0, 500).map(it => Object.assign({}, it, {url: it.url.slice(0, 2000), title: typeof it.title === 'string' ? it.title.slice(0, 200) : ''}));   // part 27: a broken entry used to break the whole VIDEO list (null.title)
  if (s.videoPlaylist.loop === 'one') s.videoPlaylist.loop = 'single';   // part 19: the card always wrote 'single' and this check threw it away, so the button did nothing
  if (!['all', 'single'].includes(s.videoPlaylist.loop)) s.videoPlaylist.loop = 'all';
  s.videoPlaylist.curIdx = Number.isFinite(s.videoPlaylist.curIdx) ? Math.max(0, Math.round(s.videoPlaylist.curIdx)) : 0;
  if (!s.ydmh16) { s.ydmh16 = 1; if (s.hidden) s.hidden.mediaHub = true; }   // 1.4 part 16, one time: the Media Hub is OFF until the user turns it on (it never had a place on the screen before)
  if (s.hidden && typeof s.hidden.mediaHub !== 'boolean') s.hidden.mediaHub = true;
  ['wk1', 'wk2', 'wk3', 'wk4', 'cal', 'rem', 'face', 'rings', 'nowp', 'wxsq', 'batr', 'act'].forEach(k => { if (s.hidden && typeof s.hidden[k] !== 'boolean') s.hidden[k] = true; });   // 2.0: the square widgets too   // part 28: the slots of own widgets are OFF until a widget is put in
  s.wk = sanitizeWk(s.wk);
  delete s.wgl;   // part 16: the widget editor was removed, every widget has its standard layout
  if (!s.mediaHub || typeof s.mediaHub !== 'object') s.mediaHub = {mode: 'music', playing: false, btn: true};
  if (!['music', 'video'].includes(s.mediaHub.mode)) s.mediaHub.mode = 'music';
  if (s.mediaHub.btn === undefined) s.mediaHub.btn = true;
  s.mediaHub.embed = s.mediaHub.embed === 0 ? 0 : 1;   // part 19: 1 = the music plays inside the tile, 0 = it opens in the browser
}
const defaults = {
  pct: W2_DEF.pct, mw: W2_DEF.mw, ed: W2_DEF.ed, eu: W2_DEF.eu, fm: W2_DEF.fm, wl: W2_DEF.wl, wz: W2_DEF.wz, cx: W2_DEF.cx, clk: W2_DEF.clk, mybg: W2_DEF.mybg, mons: W2_DEF.mons, wx: W2_DEF.wx, snow: W2_DEF.snow,
  texts:{brand:'Yamato / Desktop',custom1:'',custom2:'',custom3:''},
  note:'', palette:YD_PAL_MID, dtheme:0, scene:0, scrot:0, arena:1, wfx:WFX_DEF, scfav:[], tpl:8, show:{}, uiScale:2, custom:{bg:'#2c4154',text:'#e7edf2',accent:'#73a8d4',warm:'#d99074'}, uiLang:'UA', keyLang:'UA', snap:'free', dsk:{click:true, embed:true, all:true, fx:true, tmode:'fwd'}, ver:STATE_VER,
  offsets:defaultOffsets,
  chaos:{pts:0},   // Release 1.2 part 3e: chaos points of the CHAOS widget (chaos.js)
  weather:{lat:null, lon:null, city:'', unit:'C', auto:true},   // Release 1.3: weather widget (weather.js)
  hidden:{...Object.fromEntries(editKeyList.map(k => [k,false])), aiPanel:true, timer:true, daily:true, calc:true, pct:true, musicw:false, chaos:true, weather:true, mediaHub:true, wk1:true, wk2:true, wk3:true, wk4:true, cal:true, rem:true, face:true, rings:true, nowp:true, wxsq:true, batr:true, act:true},   // 3.0: widgets hidden by default until installed
  timer:{mode:'idle', subMode:'tm', swStart:0, end:true, pm:{on:false, n:0, f:300}, total:300, left:300, endAt:0, sound:true, size:2, bar:true, ring:true, vol:70, beeps:4, quick:[1,5,10,15,25,45]},   // 3.1: size 0-4, progress bar, pulse, volume, signal length, quick buttons
  daily:{tasks:[], day:'', size:2, hour:6, bar:true, ts:85},   // 3.02: daily tasks widget (tasks keep their names; the done-marks reset every day at `hour`)
  panelSizes:{notesPanel:2,aiPanel:2,progressPanel:2,sysPanel:2,mediaPanel:2},
  props:{},   // last values received from the Wallpaper Engine properties panel
  presets:[],   // 2.9: named looks [{id,name,look:{tpl,palette,custom,show}}]
  music:{on:true, bars:true, edge:true, panels:true, clock:true, gain:60, ...MX_DEF},   // 3.41: things on the desktop react to the music (see music.js)
  update:{auto:true},   // 3.0: check GitHub for a newer release (the install itself only happens on a button press)
  auto:{skip:'', theme:{on:false,mode:'time',day:'',eve:'',night:'',t:{day:'07:00',eve:'18:00',night:'22:00'},lat:'',lon:'',last:''}, sched:{on:false,what:'palette',every:'daily',at:'09:00',mins:60,last:0}},
  favMusic:[],   // Release 1.4 part 13: tracks favorited via the heart button in the desktop player
  userPlaylists:{},   // Release 1.4 part 14: custom music playlists (musictab.js)
  activePlaylistId:'',   // Release 1.4 part 14: id of the currently selected playlist
  videoPlaylist:{items:[], loop:'all', curIdx:0},   // Release 1.4 part 15: video wallpaper playlist (mediahub.js)
  mediaHub:{mode:'music', playing:false, btn:true},   // Release 1.4 part 15: Media Hub widget state
  sq:{cal:{mon:1, dot:1}, rem:{items:[], hd:0}, face:{num:1, sec:1, date:1}, v2:0},   // 2.0: the small square widgets (sq2.js): calendar (week from Monday, dots on days with reminders), reminders
  wk:{v:1, lib:[], slots:{wk1:'', wk2:'', wk3:'', wk4:''}}   // Release 1.4 part 28: the WORKSHOP (wk.js / wkui.js): own widgets, 4 slots on the desktop
};
const SZ = [.8,.9,1,1.1,1.2];

/* ---------- state ---------- */
const clone = v => JSON.parse(JSON.stringify(v));
function merge(a, b) {
  const o = clone(a);
  (function walk(x, y) {
    for (const k in y || {}) {
      if (y[k] && typeof y[k] === 'object' && !Array.isArray(y[k]) && x[k] && typeof x[k] === 'object' && !Array.isArray(x[k])) walk(x[k], y[k]);
      else x[k] = y[k];
    }
  })(o, b);
  return o;
}
function sanitize(s) {
  const nm = (v, lo, hi, d) => Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v))) : d;   // it was missing here since 2.0 stage 2: every load of real settings threw and the page fell back to the defaults
  for (const k of editKeyList) {
    const o = s.offsets[k];
    if (!Array.isArray(o) || o.length !== 2 || !o.every(Number.isFinite)) s.offsets[k] = defaultOffsets[k].slice();
  }
  for (const k of panelKeys) if (![0,1,2,3,4].includes(s.panelSizes[k])) s.panelSizes[k] = 2;
  if (s.palette !== -1 && !palettes[s.palette]) s.palette = 0;
  if (!(Number.isInteger(s.dtheme) && s.dtheme >= 0 && s.dtheme <= 64)) s.dtheme = 0;   // 3.8: the chosen special desktop theme (number + 1, 0 = none)
  if (!(Number.isInteger(s.scene) && s.scene >= 0 && s.scene <= 400)) s.scene = 0;   // 3.95: the chosen free scene (number + 1, 0 = none)
  for (const k of ['spinner', 'spin2']) { if (s.hidden) delete s.hidden[k]; if (s.offsets) delete s.offsets[k]; if (s.wz) { delete s.wz.s[k]; delete s.wz.lk[k]; } }   // removed widget: old saves lose its leftovers
  delete s.spinner; delete s.swin;
  s.wfx = sanitizeWfx(s.wfx);   // 3.96
  s.scfav = Array.isArray(s.scfav) ? [...new Set(s.scfav.filter(x => typeof x === 'string' && /^[a-z0-9]{1,24}$/.test(x)))].slice(0, 80) : [];   // 3.96: favourite scenes (ids)
  if (![0,1,5,15,30,60].includes(s.scrot)) s.scrot = 0;   // 3.96: auto-change of the scene, minutes (0 = off)
  if (!(s.tpl >= 0 && s.tpl < TPL_COUNT)) s.tpl = 0;
  { const g = (s.wg && typeof s.wg === 'object') ? s.wg : {}, hx = v => typeof v === 'string' && /^#[0-9a-f]{6}$/i.test(v), per = {};   // 2.0: widget colours (wg2.js): m 0 colourful, 1 calm, 2 mono glass, 3 two colours
    if (g.per && typeof g.per === 'object') for (const k in g.per) { const p = g.per[k]; if (/^[A-Za-z][\w-]{0,40}$/.test(k) && Array.isArray(p) && hx(p[0]) && hx(p[1])) per[k] = [p[0], p[1]]; }
    s.wg = {m: [0, 1, 2, 3].includes(g.m) ? g.m : 0, c1: hx(g.c1) ? g.c1 : '#7c5cff', c2: hx(g.c2) ? g.c2 : '#ff4f9a', ang: nm(g.ang, 0, 359, 135), i: nm(g.i, 0, 200, 100), per}; }
  { const g = (s.gt && typeof s.gt === 'object') ? s.gt : {}, out = {}, hx = v => typeof v === 'string' && /^#[0-9a-f]{6}$/i.test(v);   // 2.0 stage 3 (wp2.js): tuning of the living wallpapers
    let k = 0; if (g.s && typeof g.s === 'object') for (const id in g.s) { const x = g.s[id]; if (k >= 120 || !/^[a-z0-9]{1,24}$/.test(id) || !x || typeof x !== 'object') continue;
      const o = {}; if (x.sp != null) o.sp = nm(x.sp, 25, 300, 100); if (x.dn != null) o.dn = nm(x.dn, 50, 200, 100); if (x.sat != null) o.sat = nm(x.sat, 0, 200, 100); if (x.br != null) o.br = nm(x.br, 50, 150, 100);
      if (x.tm === 1) o.tm = 1; if (x.ta != null) o.ta = nm(x.ta, 10, 100, 45); if (hx(x.c1)) o.c1 = x.c1; if (hx(x.c2)) o.c2 = x.c2;
      if (Object.keys(o).length) { out[id] = o; k++; } }
    s.gt = {f: g.f === 0 ? 0 : 1, s: out}; }
  { const d = (s.dn && typeof s.dn === 'object') ? s.dn : {}, id = v => typeof v === 'string' && /^[a-z0-9]{1,24}$/.test(v) ? v : '';
    s.dn = {on: d.on ? 1 : 0, d: id(d.d), n: id(d.n), h1: nm(d.h1, 0, 23, 7), h2: nm(d.h2, 0, 23, 20)}; }
  s.mbacc = s.mbacc ? 1 : 0;
  s.lite = s.lite ? 1 : 0;   // 2.0 stage 4: Lite glass (no backdrop blur anywhere, cheaper for the GPU)
  { const e = (s.eco && typeof s.eco === 'object') ? s.eco : {}; s.eco = {a: e.a === 0 ? 0 : 1, t: [0, 20, 30, 50].includes(e.t) ? e.t : 50, m: [1, 2].includes(e.m) ? e.m : 0}; }   // eco.js: lighter on battery, hard saving below t %, by hand (1 on, 2 off until the charger)
  s.wzLayout = typeof s.wzLayout === 'string' && /^[a-z0-9]{1,12}$/.test(s.wzLayout) ? s.wzLayout : '';   // 2.0 (wiz2.js): the last ready layout picked
  s.wzPack = typeof s.wzPack === 'string' && /^[a-z0-9]{1,12}$/.test(s.wzPack) ? s.wzPack : '';   // the last ready desktop (wiz2.js)
  if (![0, 1, 2].includes(s.mvg)) s.mvg = 1;   // 2.0 stage 4 (move2.js): size of the snapping grid 0 small, 1 medium, 2 large (Free = magnets)
  if (![0, 1, 2, 3, 4].includes(s.ys)) s.ys = 0;   // 1.5: widget family (yd15.js / yd15.css): 0 classic, 1 iOS, 2 Material You, 3 Nothing; 2.0: 4 Yamato 2.0
  if (!(Number.isInteger(s.uiScale) && s.uiScale >= 0 && s.uiScale < SCALES.length)) s.uiScale = 2;
  const sh = {};
  for (const k in (s.show || {})) {
    const i = Number(k), v = s.show[k];
    if (!Number.isInteger(i) || i < 0 || i >= TPL_COUNT || !v || typeof v !== 'object') continue;
    sh[i] = tplDef(i);
    for (const x of ['analog','clock','date','code']) if (typeof v[x] === 'boolean') sh[i][x] = v[x];
  }
  s.show = sh;
  for (const c of ['bg','text','accent','warm']) if (!/^#[0-9a-f]{6}$/i.test(s.custom[c])) s.custom[c] = defaults.custom[c];
  if (!['EN','UA'].includes(s.uiLang)) s.uiLang = 'EN';
  if (!['EN','UA'].includes(s.keyLang)) s.keyLang = 'EN';
  if (!s.blk3) { s.blk3 = 1; s.snap = 'block'; }   // 2.0, one time: the block grid (grid3.js) is the way to place widgets
  if (!['free','grid','block'].includes(s.snap)) s.snap = 'block';
  sanitizeExtra(s); sanitizeTimer(s); sanitizeDaily(s); sanitizeCalc(s); sanitizeNotes(s); sanitizeUpdate(s); sanitizeMusic(s); sanitizeW2(s); sanitizeSq(s);
  if (typeof sanitizeWeather === 'function') sanitizeWeather(s);   // 1.3 part 16: weather.js is loaded AFTER this file, so at start it does not exist yet (the ReferenceError threw away ALL settings, see load()); weather.js cleans state.weather itself once it is loaded
  return s;
}
/* Release 1.1: a preset may carry `desk` (the visual part of the whole desktop, see prof6.js); it is cleaned again whenever it is applied or imported */
function ydKeepDesk(d) { try { if (!d || typeof d !== 'object' || Array.isArray(d)) return undefined; const s = JSON.stringify(d); return s.length > 40000 ? undefined : JSON.parse(s); } catch (_) { return undefined; } }
/* 2.9: saved looks (presets) and the auto theme / schedule settings */
const HM_RE = /^([01]\d|2[0-3]):[0-5]\d$/;
function sanitizeExtra(s) {
  const hex = (v, d) => /^#[0-9a-f]{6}$/i.test(v) ? v : d;
  if (!Array.isArray(s.presets)) s.presets = [];
  const seen = {};
  s.presets = s.presets.filter(p => p && typeof p === 'object' && typeof p.name === 'string' && p.look && typeof p.look === 'object').slice(0, 24).map(p => {
    const l = p.look, tpl = Number.isInteger(l.tpl) && l.tpl >= 0 && l.tpl < TPL_COUNT ? l.tpl : 0;
    const pal = (l.palette === -1 || (Number.isInteger(l.palette) && palettes[l.palette])) ? l.palette : 0;
    const c = l.custom && typeof l.custom === 'object' ? l.custom : {}, d = tplDef(tpl), sh = l.show && typeof l.show === 'object' ? l.show : {};
    let id = typeof p.id === 'string' && /^[A-Za-z0-9_-]{1,24}$/.test(p.id) ? p.id : 'p' + Math.random().toString(36).slice(2, 9);
    while (seen[id]) id += 'x'; seen[id] = 1;
    return {id, name: p.name.trim().slice(0, 24) || 'Look',
      look: {tpl, palette: pal, custom: {bg: hex(c.bg, defaults.custom.bg), text: hex(c.text, defaults.custom.text), accent: hex(c.accent, defaults.custom.accent), warm: hex(c.warm, defaults.custom.warm)},
        show: {analog: typeof sh.analog === 'boolean' ? sh.analog : d.analog, clock: typeof sh.clock === 'boolean' ? sh.clock : d.clock, date: typeof sh.date === 'boolean' ? sh.date : d.date, code: false}}, desk: ydKeepDesk(p.desk), ic: typeof p.ic === 'string' && /^[a-z]{2,8}$/.test(p.ic) ? p.ic : 'star', lk: p.lk ? 1 : 0, g: p.g ? 1 : 0, tp: typeof p.tp === 'string' ? p.tp.slice(0, 8) : '',
      a: (Array.isArray(p.a) ? p.a : []).filter(x => x && /^[0-9a-f]{12}$|^a\d+$/.test(x.id) && typeof x.n === 'string').slice(0, 8).map(x => ({id: x.id, n: x.n.slice(0, 40)}))};   // prof6.js
  });
  const wp = s.wsp && typeof s.wsp === 'object' ? s.wsp : {}; s.wsp = {}; ['cur', 'back', 'hot'].forEach(k => { s.wsp[k] = s.presets.some(p => p.id === wp[k]) ? wp[k] : ''; });
  const D = defaults.auto, a = (s.auto && typeof s.auto === 'object') ? s.auto : {};
  const th = (a.theme && typeof a.theme === 'object') ? a.theme : {}, sc = (a.sched && typeof a.sched === 'object') ? a.sched : {}, tt = (th.t && typeof th.t === 'object') ? th.t : {};
  const ref = v => (typeof v === 'string' && ((/^p:[A-Za-z0-9_-]+$/.test(v) && s.presets.some(p => 'p:' + p.id === v)) || (/^pal:\d+$/.test(v) && palettes[Number(v.slice(4))]))) ? v : '';
  const num = (v, lo, hi) => { if (v === '' || v == null) return ''; const n = Number(v); return Number.isFinite(n) && n >= lo && n <= hi ? n : ''; };
  s.auto = {
    skip: typeof a.skip === 'string' ? a.skip.slice(0, 10) : '',
    theme: {on: th.on === true, mode: th.mode === 'sun' ? 'sun' : 'time', day: ref(th.day), eve: ref(th.eve), night: ref(th.night),
      t: {day: HM_RE.test(tt.day) ? tt.day : D.theme.t.day, eve: HM_RE.test(tt.eve) ? tt.eve : D.theme.t.eve, night: HM_RE.test(tt.night) ? tt.night : D.theme.t.night},
      lat: num(th.lat, -90, 90), lon: num(th.lon, -180, 180), last: ['day', 'eve', 'night'].includes(th.last) ? th.last : ''},
    sched: {on: sc.on === true, what: ['palette', 'template', 'all', 'colors'].includes(sc.what) ? sc.what : 'palette', every: ['daily', 'hourly', 'mins'].includes(sc.every) ? sc.every : 'daily',
      at: HM_RE.test(sc.at) ? sc.at : D.sched.at, mins: Number.isInteger(sc.mins) && sc.mins >= 5 && sc.mins <= 1440 ? sc.mins : 60, last: Number.isFinite(sc.last) && sc.last >= 0 ? sc.last : 0}
  };
}
/* 3.0: timer widget state. mode: idle | run | pause | done. A running timer stores the moment it ends (endAt), so every monitor counts down on its own and nothing is saved each second. */
const TM_MAX = 86400;
function sanitizeTimer(s) {
  const T = (s.timer && typeof s.timer === 'object') ? s.timer : {}, D = defaults.timer;
  const sec = (v, d) => Number.isFinite(v) ? Math.min(TM_MAX, Math.max(1, Math.round(v))) : d;
  const total = sec(T.total, D.total);
  const mode = ['idle', 'run', 'pause', 'done'].includes(T.mode) ? T.mode : 'idle';
  const left = Number.isFinite(T.left) ? Math.min(TM_MAX, Math.max(0, Math.round(T.left))) : total;
  const endAt = Number.isFinite(T.endAt) && T.endAt > 0 ? T.endAt : 0;
  const quick = (Array.isArray(T.quick) ? T.quick.map(Number) : []).filter((n, i, a) => Number.isInteger(n) && n >= 1 && n <= 1440 && a.indexOf(n) === i).slice(0, 6);
  const P = T.pm && typeof T.pm === 'object' ? T.pm : {}, sw = T.subMode === 'sw', swStart = Number.isFinite(T.swStart) && T.swStart > 0 ? T.swStart : 0;   // the stopwatch used to get lost on every reload
  s.timer = {mode: mode === 'run' && !(sw ? swStart : endAt) ? 'idle' : mode, total, left: mode === 'idle' ? (sw ? 0 : total) : left, endAt, sound: T.sound !== false, subMode: sw ? 'sw' : 'tm', swStart, end: T.end !== false,
    pm: {on: P.on === true, n: Number.isInteger(P.n) && P.n >= 0 && P.n < 8 ? P.n : 0, f: sec(P.f, total)},
    size: [0, 1, 2, 3, 4].includes(T.size) ? T.size : D.size, bar: T.bar !== false, ring: T.ring !== false,
    vol: Number.isFinite(T.vol) ? Math.min(100, Math.max(0, Math.round(T.vol))) : D.vol, beeps: [1, 2, 4].includes(T.beeps) ? T.beeps : D.beeps, quick: quick.length ? quick : D.quick.slice()};
  if (typeof s.hidden.timer !== 'boolean') s.hidden.timer = true;
}
/* 3.02: daily tasks widget. tasks: [{id, name, done}]. `day` is the "task day" the marks belong to (the day changes at `hour`, 06:00 by default):
   when it no longer matches the current task day, every mark counts as not done and the primary monitor clears them. */
const DY_MAX = 12;
function sanitizeDaily(s) {
  const D = (s.daily && typeof s.daily === 'object') ? s.daily : {}, DF = defaults.daily, seen = {};
  const tasks = (Array.isArray(D.tasks) ? D.tasks : []).filter(x => x && typeof x === 'object' && typeof x.name === 'string' && x.name.trim()).slice(0, DY_MAX).map(x => {
    let id = typeof x.id === 'string' && /^[A-Za-z0-9_-]{1,24}$/.test(x.id) ? x.id : 'd' + Math.random().toString(36).slice(2, 9);
    while (seen[id]) id += 'x'; seen[id] = 1;
    const dk = v => typeof v === 'string' && /^\d{4}-\d\d-\d\d$/.test(v) ? v : '';
    // part 32: rep = d (daily) | w (weekly, dow = renew weekday 0=Sun) | m (monthly, dom = renew day 1..31) | o (once, due = deadline date or ''); pk = start of the period the mark belongs to
    return {id, name: x.name.trim().slice(0, 40), done: x.done === true, rep: ['d', 'w', 'm', 'o'].includes(x.rep) ? x.rep : 'd',
      dow: Number.isInteger(x.dow) && x.dow >= 0 && x.dow <= 6 ? x.dow : 1, dom: Number.isInteger(x.dom) && x.dom >= 1 && x.dom <= 31 ? x.dom : 1,
      due: dk(x.due), pk: dk(x.pk) || (x.done === true ? dk(D.day) : '')};
  });
  s.daily = {tasks, day: typeof D.day === 'string' && /^\d{4}-\d\d-\d\d$/.test(D.day) ? D.day : '', size: [0, 1, 2, 3, 4].includes(D.size) ? D.size : DF.size,
    hour: Number.isInteger(D.hour) && D.hour >= 0 && D.hour <= 23 ? D.hour : DF.hour, bar: D.bar !== false, hd: D.hd === true, sr: D.sr !== false, st: Number.isInteger(D.st) && D.st > 0 ? Math.min(9999, D.st) : 0,   // hide the done ones, show the streak, the streak in days
    ts: Number.isFinite(D.ts) ? Math.min(130, Math.max(50, Math.round(D.ts))) : DF.ts};   // part 32: size of the task text in the widget, %
  if (typeof s.hidden.daily !== 'boolean') s.hidden.daily = true;
}

/* 2.0: the small square widgets (sq2.js). rem.items: [{id, t: text, d: 'YYYY-MM-DD' or '' (no date), done}], at most 30; hd = hide the done ones */
const SQ_MAX = 30;
/* stage 2.5: the calculator, the pages of the notes panel (s.note = the open page, s.nts.l = all of them) and the progress panel */
function sanitizeCalc(s) {
  const C = s.calc && typeof s.calc === 'object' ? s.calc : {};
  s.calc = {hs: C.hs !== false, cp: C.cp === true, h: (Array.isArray(C.h) ? C.h : []).filter(x => Array.isArray(x) && x.length === 2 && x.every(y => typeof y === 'string' && y.length < 80)).slice(0, 12)};
}
function sanitizeNotes(s) {
  const N = s.nts && typeof s.nts === 'object' ? s.nts : {}, l = (Array.isArray(N.l) ? N.l : []).filter(x => typeof x === 'string').slice(0, 9).map(x => x.slice(0, NOTE_MAX));
  if (!l.length) l.push(''); const i = Number.isInteger(N.i) && N.i >= 0 && N.i < l.length ? N.i : 0; l[i] = s.note || '';
  s.nts = {l, i, ed: N.ed !== false, pp: Number.isInteger(N.pp) && N.pp >= 0 && N.pp <= 4 ? N.pp : 0};
  const P = s.prg && typeof s.prg === 'object' ? s.prg : {}, h = (v, d) => Number.isInteger(v) && v >= 0 && v <= 24 ? v : d; let a = h(P.a, 9), b = h(P.b, 18); if (b <= a) { a = 9; b = 18; }
  const A = s.aiw && typeof s.aiw === 'object' ? s.aiw : {}; s.aiw = {g: A.g !== false, d: A.d !== false};   // the AI tile: greeting, the dice
  s.prg = {w: P.w === true, l: P.l !== false, a, b};
}
function sanitizeSq(s) {
  const q = (s.sq && typeof s.sq === 'object') ? s.sq : {}, c = (q.cal && typeof q.cal === 'object') ? q.cal : {}, r = (q.rem && typeof q.rem === 'object') ? q.rem : {}, seen = {};
  const items = (Array.isArray(r.items) ? r.items : []).filter(x => x && typeof x === 'object' && typeof x.t === 'string' && x.t.trim()).slice(0, SQ_MAX).map(x => {
    let id = typeof x.id === 'string' && /^[A-Za-z0-9_-]{1,24}$/.test(x.id) ? x.id : 'r' + Math.random().toString(36).slice(2, 9);
    while (seen[id]) id += 'x'; seen[id] = 1;
    return {id, t: x.t.replace(/[\u0000-\u001f]/g, ' ').trim().slice(0, 60), d: typeof x.d === 'string' && /^\d{4}-\d\d-\d\d$/.test(x.d) ? x.d : '', done: x.done === true};
  });
  const f = (q.face && typeof q.face === 'object') ? q.face : {};
  s.sq = {cal: {mon: c.mon === 0 ? 0 : 1, dot: c.dot === 0 ? 0 : 1}, rem: {items, hd: r.hd ? 1 : 0, td: r.td ? 1 : 0}, wxsq: {f: q.wxsq && q.wxsq.f === 0 ? 0 : 1, p: q.wxsq && q.wxsq.p === 0 ? 0 : 1},   // reminders: only today's; weather: details, chance of rain
    face: {num: f.num === 0 ? 0 : 1, sec: f.sec === 0 ? 0 : 1, date: f.date === 0 ? 0 : 1,   // clock face: numerals, second hand, date window
      tz: (Array.isArray(f.tz) ? f.tz : []).slice(0, 4).map(x => typeof x === 'string' && /^[A-Za-z]+\/[A-Za-z_]+$/.test(x) ? x : '')},   // the cities of the big tile (sq2.js TZ)
    rings: {m: q.rings && q.rings.m === 1 ? 1 : 0, t: q.rings && q.rings.t === 0 ? 0 : 1, f: q.rings && q.rings.f === 0 ? 0 : 1},   // t: temperatures, f: clocks + video memory
    nowp: {c: q.nowp && q.nowp.c === 0 ? 0 : 1, m: q.nowp && q.nowp.m === 0 ? 0 : 1},   // player: colour of the cover, a long title runs
      // 'Computer' tile: 0 = processor / memory / graphics / disk, 1 = how much of the day / week / month / year has gone
    act: (() => { const a = (q.act && typeof q.act === 'object') ? q.act : {}, c = {}; Object.keys(a.c && typeof a.c === 'object' ? a.c : {}).slice(0, 80).forEach(k => { if (/^[0-9a-f]{12}$/.test(k) && /^[a-z]{2,5}$/.test(a.c[k])) c[k] = a.c[k]; }); return {m: a.m === 1 ? 1 : 0, w: a.w === 0 ? 0 : 1, d: a.d === 0 ? 0 : 1, c}; })(),   // Activity: 1 = the session, window titles, the desktop counts too, own categories {program: category}
    v2: q.v2 ? 1 : 0,   // 2.0: the square set was shown once (sq2.js)
    stk: (() => { const t = (q.stk && typeof q.stk === 'object') ? q.stk : {}, was = {};   // sq5.js: smart stacks, every widget in one group at most
      const g = (Array.isArray(t.g) ? t.g : t.on && Array.isArray(t.k) ? [t.k] : []).map(a => (Array.isArray(a) ? a : []).filter(x => editKeyList.includes(x) && !was[x] && (was[x] = 1))).filter(a => a.length > 1);
      return {g, auto: t.auto === 0 ? 0 : 1}; })()};
  if (s.hidden) for (const k of ['cal', 'rem', 'face', 'rings', 'nowp', 'wxsq', 'batr', 'act']) if (typeof s.hidden[k] !== 'boolean') s.hidden[k] = true;
}
/* 3.47: look of the music visualiser (all numbers are clamped here; music.js draws them) */
function sanitizeMusic(s) {
  const M = (s.music && typeof s.music === 'object') ? s.music : {};
  const nm = (v, lo, hi, d, st) => Number.isFinite(v) ? Math.min(hi, Math.max(lo, Math.round(v / st) * st)) : d, D = MX_DEF;
  s.music = {on: M.on !== false, bars: M.bars !== false, edge: M.edge !== false, panels: M.panels !== false, clock: M.clock !== false,
    gain: nm(M.gain, 20, 250, 60, 5),
    style: nm(M.style, 0, 5, D.style, 1), n: nm(M.n, 16, 96, D.n, 8), hgt: nm(M.hgt, 10, 60, D.hgt, 5), pos: nm(M.pos, 0, 2, D.pos, 1), mir: M.mir ? 1 : 0,
    col: nm(Number.isFinite(M.col) ? M.col : (M.color === 1 ? 1 : 0), 0, 3, 0, 1), hue: nm(M.hue, 0, 360, D.hue, 5), op: nm(M.op, 30, 100, D.op, 5), gap: nm(M.gap, 0, 80, D.gap, 5),
    peak: M.peak === undefined ? D.peak : (M.peak ? 1 : 0), smooth: nm(M.smooth, 0, 100, D.smooth, 5), glow: nm(M.glow, 0, 100, D.glow, 5),
    beat: M.beat === undefined ? D.beat : (M.beat ? 1 : 0), spark: M.spark ? 1 : 0,
    vm: M.vm === 1 ? 1 : 0, ering: 1, est: M.ering ? ((M.est | 0) > 2 ? 0 : nm(M.est, 0, 2, D.est, 1)) : 2,   /* part 24: RINGS are the default edge look; one-time move for older saves (ering) */ eint: nm(M.eint, 20, 150, D.eint, 5), efade: nm(M.efade, 0, 100, D.efade, 5), edep: nm(M.edep, 40, 200, D.edep, 10), ebas: nm(M.ebas, 0, 100, D.ebas, 5),
    ecor: M.ecor === undefined ? D.ecor : (M.ecor ? 1 : 0), elin: M.elin === undefined ? D.elin : (M.elin ? 1 : 0),
    eop: nm(M.eop, 10, 100, D.eop, 5), ecol: nm(M.ecol, 0, 5, D.ecol, 1), ehue: nm(M.ehue, 0, 360, D.ehue, 5), ebl: M.ebl === undefined ? D.ebl : (M.ebl ? 1 : 0),
    ehgt: nm(M.ehgt, 30, 250, D.ehgt, 10), eshp: nm(M.eshp, 0, 100, D.eshp, 5), ethr: nm(M.ethr, 0, 100, D.ethr, 5)};
}
/* 3.0: update settings (only the on/off switch for the automatic check is stored) */
function sanitizeUpdate(s) { const u = (s.update && typeof s.update === 'object') ? s.update : {}; s.update = {auto: u.auto !== false}; }
/* 3.84: before this page reloads itself it writes the reason into restart.log (host) */
function ydNote(t) { try { fetch('/__note', {method: 'POST', headers: {'X-YD': '1'}, body: 'monitor ' + (typeof YD_MON === 'number' ? YD_MON : 0) + ': ' + t, keepalive: true}).catch(() => {}); } catch (_) {} }
function hostLoad(path) {
  try { const x = new XMLHttpRequest(); x.open('GET', path, false); x.setRequestHeader('X-YD', '1'); x.send(); return {status: x.status, text: x.responseText}; } catch (_) {}
  return {status: 0, text: ''};
}
let stateRaw = null;      // text of the settings file as it was read at start (extra monitors compare against it)
let hostKnown = true;      // false = the settings file could not be read right now; then it must not be overwritten at start
function fromSaved(o) {    // settings written by 2.4 keep their positions, older ones get the new centred layout
  const old = !(o && o.ver >= STATE_VER);
  const m = merge(defaults, ydArenaMig(o)); let s = m;
  try { s = sanitize(m); } catch (e) { ydNote('settings check failed, kept as they are: ' + (e && e.message)); }   // a bug in a check must never throw away the user's settings (it did: the defaults were saved over them)
  if (old) s.offsets = clone(defaultOffsets);
  s.ver = STATE_VER;
  return s;
}
function legacy(o) { const s = sanitize(merge(defaults, ydArenaMig(o))); s.offsets = clone(defaultOffsets); s.ver = STATE_VER; return s; }
function load() {
  try {
    if (HOST) {
      /* 3.32: the settings file is THE source of truth. If the host does not answer right now we retry a few times (and then keep retrying in the background,
         see hostRecover) instead of falling back to an old browser copy and later overwriting the good file with it. */
      hostKnown = false; let garbage = false;
      for (let round = 0; round < 4 && !hostKnown; round++) {
        for (const p of OWN ? [STATE_URL, '/__state'] : ['/__state', '/__state?bak=1', '/__state?bak=2']) {   // the file, the previous copy, the newest rolling backup
          let r = hostLoad(p);
          if (r.status === 0) r = hostLoad(p);                       // one retry on a network hiccup
          if (r.status === 200 && r.text) { try { const s = fromSaved(JSON.parse(r.text)); hostKnown = true; stateRaw = r.text; return s; } catch (e) { garbage = true; ydNote('settings load failed (' + p + '): ' + (e && e.message)); } }
          else if (r.status === 404 && p === '/__state') { hostKnown = true; break; }   // no file yet = first run
        }
        if (!hostKnown && round < 3) { const t0 = Date.now(); while (Date.now() - t0 < 400) {} }   // short pause (the host may still be starting)
      }
      if (!hostKnown && garbage) hostKnown = true;   // the file answered but no copy is readable: nothing to protect any more
    }
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) return fromSaved(JSON.parse(raw));
    const v23 = localStorage.getItem('yamatoDesktopState23');
    if (v23) return legacy(JSON.parse(v23));
    const v22 = localStorage.getItem('yamatoDesktopState22');
    if (v22) {   // 2.2 had one global analog switch; 2.3+ remembers the switches per template
      const o = JSON.parse(v22);
      if (o.analog === false) { o.show = {}; for (let i = 0; i < 10; i++) o.show[i] = {analog: false, clock: true, date: true, code: !!TPL_DEF[i][1]}; }
      delete o.analog;
      return legacy(o);
    }
    const v21 = localStorage.getItem('yamatoDesktopState21');
    if (v21) {
      const o = JSON.parse(v21); delete o.props;
      if (o.texts) for (const k of ['custom1','custom2','custom3']) if (/^CUSTOM 0\d$/.test(o.texts[k])) o.texts[k] = '';
      if (o.panelSizes) for (const k in o.panelSizes) o.panelSizes[k] = Math.min(4, o.panelSizes[k] + 1);
      return legacy(o);
    }
    const v20 = localStorage.getItem('yamatoDesktopState20');
    if (v20) {
      const o = JSON.parse(v20);
      delete o.props;
      return legacy(o);
    }
    const v19 = localStorage.getItem('yamatoDesktopState19');
    if (v19) {
      const o = JSON.parse(v19);
      return legacy({texts:o.texts, note:o.note, palette:o.palette, uiLang:o.uiLang, keyLang:o.keyLang});
    }
  } catch (e) { try { ydNote('settings load failed: ' + (e && e.message)); } catch (_) {} }
  return clone(defaults);
}
let state = load();
/* 3.32: reliable saving.
   - one request at a time, in order (before, several requests could overtake each other and an OLD state could overwrite the new one);
   - a failed save is retried (before, it was silently lost and everything "came back as it was" after a restart);
   - nothing is written until the settings file has been read successfully (hostKnown);
   - every request carries a time stamp, the host ignores a request older than the one it already wrote;
   - a safety net re-checks every 0.7 s whether anything differs from what the host has, so no change can be forgotten. */
let hostTimer = null, hostBusy = null, hostAgain = false, savedStr = null, saveFails = 0, tLast = 0;
const nextT = () => (tLast = Math.max(Date.now() * 1000, tLast + 1));
function stateStr() { return JSON.stringify(state); }
const hostDirty = () => stateStr() !== savedStr;
function hostPost(body, keep) {
  return fetch(STATE_URL + (STATE_URL.includes('?') ? '&' : '?') + 'by=' + MON, {method: 'POST', headers: {'X-YD': '1', 'X-YD-T': String(nextT()), 'Content-Type': 'application/json'}, body, keepalive: !!keep, cache: 'no-store'});
}
function hostSave() {
  if (!HOST || SECONDARY || !hostKnown) return Promise.resolve(false);
  clearTimeout(hostTimer); hostTimer = null;
  if (hostBusy) { hostAgain = true; return hostBusy; }
  const body = stateStr();
  if (body === savedStr) return Promise.resolve(true);
  hostBusy = hostPost(body, false)
    .then(r => { if (!r.ok) throw new Error('save'); savedStr = body; saveFails = 0; return true; })
    .catch(() => { saveFails++; return false; })
    .then(ok => {
      hostBusy = null;
      if (!ok || hostAgain) { hostAgain = false; hostTimer = setTimeout(hostSave, ok ? 0 : Math.min(5000, 300 * Math.pow(2, Math.min(saveFails, 5)))); }
      return ok;
    });
  return hostBusy;
}
/* resolves when everything that is in `state` right now has really been written (used before restart / exit / update) */
function hostFlush(n) {
  n = n || 0;
  if (!HOST || SECONDARY || !hostKnown) return Promise.resolve(true);
  return hostSave().then(ok => {
    if (n < 5 && (hostBusy || hostAgain || !ok || hostDirty())) return new Promise(r => setTimeout(r, ok ? 30 : 250)).then(() => hostFlush(n + 1));
    return ok;
  });
}
function hostSaveNow() {   // the page is closing: send the last state in a request that survives the page
  if (!HOST || SECONDARY || !hostKnown) return;
  const body = stateStr();
  if (body === savedStr) return;
  try { hostPost(body, body.length < 60000).catch(() => {}); } catch (_) {}
}
let lastTouch = -1e9;   // a page that shares the settings writes them only after somebody used THIS page: its own rounding or timers must never overwrite the others
['pointerdown', 'keydown', 'wheel', 'input', 'change'].forEach(n => document.addEventListener(n, () => { lastTouch = performance.now(); }, {capture: true, passive: true}));
function save() {
  if (MIRROR && performance.now() - lastTouch > 15000) return;
  try { localStorage.setItem(STORAGE_KEY, stateStr()); } catch (_) {}
  if (HOST) { clearTimeout(hostTimer); hostTimer = setTimeout(hostSave, 200); }
}
window.addEventListener('pagehide', hostSaveNow);
document.addEventListener('visibilitychange', () => { if (document.hidden) hostSave(); });
/* the host asks for a flush before it closes the windows (tray: Restart / Exit, monitor change) and waits for our answer */
let flushSeen = 0;
window.hostFlushReq = function (n) {
  if (!Number.isFinite(n) || n <= flushSeen) return;
  flushSeen = n;
  hostFlush().then(() => fetch('/__flushed', {method: 'POST', headers: {'X-YD': '1'}, body: JSON.stringify({n})})).catch(() => {});
};
/* the settings file could not be read at start: keep asking; as soon as it answers, reload so the real settings come in. Nothing is written meanwhile. */
function hostRecover() {
  const tm = setInterval(() => { const r = hostLoad('/__state'); if (r.status === 200 || r.status === 404) { clearInterval(tm); ydNote('settings file readable again -> page reload'); location.reload(); } }, 1500);
}

/* autostart switch (only inside the standalone host) */
let autoOn = false;
function renderAuto() { const b = $('autoToggle'); b.classList.toggle('on', autoOn); b.setAttribute('aria-checked', String(autoOn)); }
function hostAuto(method, on) {
  const opt = {method, headers: {'X-YD': '1'}}; if (method === 'POST') opt.body = JSON.stringify({on});
  return fetch('/__autostart', opt).then(r => r.json()).then(j => { autoOn = !!j.on; renderAuto(); }).catch(() => {});
}
/* 3.76: GPU mode switch (standalone host): ON = drawing / animations / video decoding on the graphics card; a change restarts the wallpaper */
let gpuOn = true;
function renderGpu() { const g = $('gpuToggle'); if (!g) return; g.classList.toggle('on', gpuOn); g.setAttribute('aria-checked', String(gpuOn)); }
function hostGpu(method, on) {
  const opt = {method, headers: {'X-YD': '1'}}; if (method === 'POST') opt.body = JSON.stringify({on});
  return fetch('/__gpu', opt).then(r => r.json()).then(j => { gpuOn = !!j.on; renderGpu(); }).catch(() => {});
}
/* 3.77: MEGA OPTIMIZATION switch (standalone host): ON = while a maximized / fullscreen window covers the monitor the wallpaper sleeps (see mega.js) */
let megaOn = true;
function renderMega() { const g = $('megaToggle'); if (!g) return; g.classList.toggle('on', megaOn); g.setAttribute('aria-checked', String(megaOn)); }
function hostMega(method, on) {
  const opt = {method, headers: {'X-YD': '1'}}; if (method === 'POST') opt.body = JSON.stringify({on});
  return fetch('/__mega', opt).then(r => r.json()).then(j => { megaOn = !!j.on; renderMega(); }).catch(() => {});
}
/* 3.73: the host watches this page: no heartbeat (3.82: for 3 minutes, and never while a window covers the monitor) = frozen / crashed page = it restarts the browser, so the desktop never stays blank */
if (HOST) { const hb = () => fetch('/__hb?mon=' + MON, {headers: {'X-YD': '1'}, cache: 'no-store'}).catch(() => {}); hb(); (window.ydEvery || ((ms, f) => setInterval(f, ms)))(10000, hb); }   // 3.82: the heartbeat comes from the ticker the browser cannot throttle (mega.js): a page covered by a game is not "frozen"
function hostCall(path) { return fetch(path, {method: 'POST', headers: {'X-YD': '1'}, body: '{}'}).catch(() => {}); }
/* 3.3: the hotkeys can be changed (Edit -> Layout -> System); every hint that mentions the default combos shows the current ones */
var HK = {edit: 'Ctrl+Alt+E', assist: 'Ctrl+Alt+A', media: 'Ctrl+Alt+M', desk: 'Ctrl+Alt+D', random: 'Ctrl+Alt+R', find: 'Alt+Space'}, hkOk = {edit: true, assist: true, media: true, desk: true, random: true, find: true}, hkCapturing = null;
function t(k) {
  const v = (i18n[state.uiLang] || i18n.EN)[k] || i18n.EN[k] || k;
  return typeof v === 'string' ? v.replace(/Ctrl\+Alt\+([EA])/g, (m, c) => c === 'E' ? HK.edit : HK.assist) : v;
}
/* exit button: first click arms it, second click really quits the program (standalone host only) */
let quitTimer = null;
function quitLabels() {
  $('quitBtn').textContent = t(quitTimer ? 'quitConfirm' : 'quit'); $('quitSys').textContent = t(quitTimer ? 'quitConfirm' : 'quitFull');
  $('quitBtn').classList.toggle('armed', !!quitTimer); $('quitSys').classList.toggle('armed', !!quitTimer);
}
function onQuit() {
  try { save(); } catch (_) {}
  hostCall('/__quit');
  setTimeout(() => hostCall('/__quit'), 150);
}

let selectedKey = 'brand';      // which static text is being edited
let activeField = 'text';       // 'text' | 'note' – where the keyboard types
let editorOpen = false, moveMode = false, dragging = null, selectedMove = null, mediaState = 'stopped';

/* ---------- visuals ---------- */
const hex2rgb = h => { h = h.replace('#',''); const n = parseInt(h, 16); return [n >> 16 & 255, n >> 8 & 255, n & 255]; };
const ydDtActive = () => state.dtheme | 0;
function ydDtTheme() { return null; }   // the special desktop themes are gone
function applyPalette() {
  const th = ydDtTheme(), sc = th ? null : (typeof ydScDef === 'function' ? ydScDef() : null);   // 3.95: a free scene gives its colours too
  if (th) document.body.dataset.fx = th.fx; else delete document.body.dataset.fx;   // the animated background (style.css: body[data-fx])
  const p = th ? th.pal : sc ? sc.pal : state.palette === -1 ? state.custom : (palettes[state.palette] || palettes[0]);
  const bg = hex2rgb(p.bg), s = document.documentElement.style;
  const lum = (.2126 * bg[0] + .7152 * bg[1] + .0722 * bg[2]) / 255;   // custom light colours: the panel stays light too (dark text must stay readable)
  const pn = p.panel ? hex2rgb(p.panel) : (lum > .55 ? bg.map(v => Math.min(255, v + 4)) : bg.map(v => Math.round(v * .4)));
  for (const k of ['bg','text','accent','warm']) s.setProperty('--' + k, p[k]);
  s.setProperty('--t', hex2rgb(p.text).join(',')); s.setProperty('--a', hex2rgb(p.accent).join(',')); s.setProperty('--wrm', hex2rgb(p.warm).join(',')); s.setProperty('--p', pn.join(','));
  if (typeof ydScSync === 'function') ydScSync();   // 3.95: the scene / the comets of an old theme
}
function setOffsetStyle(key) {
  const e = $(elementIds[key]); if (!e) return;
  const [x, y] = state.offsets[key] || [0, 0];
  e.style.setProperty('--move-x', x + 'vw');
  e.style.setProperty('--move-y', y + 'vh');
  e.classList.toggle('hidden-element', !!state.hidden[key]);
}
const applyOffsets = () => editKeyList.forEach(setOffsetStyle);
function applySizes() {
  for (const k of panelKeys) {
    const e = $(k); if (!e) continue; const s = SZ[state.panelSizes[k] ?? 2];
    e.style.setProperty('--panel-width', (31 * s) + '%'); e.style.setProperty('--panel-height', (194 * s) + 'px');
    e.style.setProperty('--panel-pad', `${18 * s}px ${20 * s}px`); e.style.setProperty('--zoom', s);
  }
  const mw = $('mwWidget'), pz = SZ[state.panelSizes.progressPanel ?? 2];   // Release 1: the player in the bottom row is exactly as big as the PROGRESS panel
  if (mw && pz) { mw.style.setProperty('--panel-width', (31 * pz) + '%'); mw.style.setProperty('--panel-height', (194 * pz) + 'px'); mw.style.setProperty('--panel-pad', `${18 * pz}px ${20 * pz}px`); mw.style.setProperty('--zoom', pz); }
}
/* 1.4: the digital clock (with its date) and the analog clock are two independent widgets: their switches live in state.clk and no longer depend on the template */
const show = () => { const c = state.clk || {}; return {analog: c.aon === 1, clock: c.don !== 0, date: c.dateon !== 0, code: false}; };
function ydSetShow(o) { const c = state.clk; if ('analog' in o) c.aon = o.analog ? 1 : 0; if ('clock' in o) c.don = o.clock ? 1 : 0; if ('date' in o) c.dateon = o.date ? 1 : 0; }
function setShow(k, v) { ydSetShow({[k]: v}); save(); applyVisual(); replay(); if (window.w2Build) try { w2Build(); } catch (_) {} }
/* the design that is really drawn: own choice (state.clk.ds / .ast) or, when -1, the one of the template */
const AS_FOLLOW = {5: 1, 8: 2, 9: 3};
const effDS = () => state.clk.ds >= 0 ? state.clk.ds : state.tpl;
const effAS = () => state.clk.ast >= 0 ? state.clk.ast : (AS_FOLLOW[state.tpl] || 0);
function applyUiScale() {
  const s = SCALES[state.uiScale], r = document.documentElement.style;
  r.setProperty('--ui', s);
  r.setProperty('--ew', Math.min(1180, innerWidth * .94 / s) + 'px');
  r.setProperty('--eh', Math.min(760, innerHeight * .92 / s) + 'px');
  r.setProperty('--kw', Math.min(880, innerWidth * .96 / s) + 'px');
  $('uiScaleVal').textContent = Math.round(s * 100) + '%';
  $('uiScaleDown').disabled = state.uiScale <= 0; $('uiScaleUp').disabled = state.uiScale >= SCALES.length - 1;
  if (moveMode) positionChips();
}
function changeUiScale(d) {
  const v = Math.max(0, Math.min(SCALES.length - 1, state.uiScale + d)); if (v === state.uiScale) return;
  state.uiScale = v; save(); applyUiScale();
}
/* Release 1.3 / 1.4: exactly 4 tiles in the bottom row = a 48-cell grid: margin 2 | tile 10 | gap 1 | tile 10 | gap 2 | tile 10 | gap 1 | tile 10 | margin 2.
   Hidden tiles (.hidden-element) do not count. With any other number of tiles the row works as before. */
function layoutBottomRow() {
  const g = $('bottomGrid'); if (!g) return;
  const kids = [...g.children].filter(e => !e.classList.contains('chaos-piece')), vis = kids.filter(e => !e.classList.contains('hidden-element') && getComputedStyle(e).display !== 'none');   // 1.3: the pieces of the Chaos widget live in this grid too - they are not tiles (4 tiles + broken pieces made the row jump to the 'other number of tiles' layout)
  const gap = vis.length === 4;
  g.classList.toggle('bg-gap', gap);
  kids.forEach(e => { const i = vis.indexOf(e), col = (gap && i >= 0) ? String(2 * i + 2) : ''; if (e.style.gridColumn !== col) e.style.gridColumn = col; });
}
function watchBottomRow() {
  const g = $('bottomGrid'); if (!g) return;
  let q = 0; const run = () => { cancelAnimationFrame(q); q = requestAnimationFrame(layoutBottomRow); };
  if (window.MutationObserver) { const mo = new MutationObserver(ms => { if (ms.every(m => [...m.addedNodes, ...m.removedNodes].every(n => n.nodeType !== 1 || n.classList.contains('chaos-piece')) && (m.type === 'childList' || (m.target.classList && m.target.classList.contains('chaos-piece'))))) return; run(); }); [...g.children].forEach(e => mo.observe(e, {attributes: true, attributeFilter: ['class']})); mo.observe(g, {childList: true}); }
  layoutBottomRow();
}

function applyVisual() {
  const sh = show(); applyPalette(); document.body.dataset.tpl = state.tpl; document.body.dataset.dstyle = effDS(); document.body.dataset.astyle = effAS();
  document.body.classList.toggle('no-analog', !sh.analog); document.body.classList.toggle('no-clock', !sh.clock);
  document.body.classList.toggle('no-date', !sh.date); document.body.classList.toggle('no-code', !sh.code);
  applyUiScale();
  $('brandLabel').textContent = state.texts.brand;
  $('customText1').textContent = state.texts.custom1;
  $('customText2').textContent = state.texts.custom2;
  $('customText3').textContent = state.texts.custom3;
  setNoteText();
  applyOffsets(); applySizes(); if (window.ckApply) ckApply(); if (window.ydMyBgApply) ydMyBgApply(); lockLayout();
}
/* 3.41: STABLE LAYOUT. The page is one centred column (clock block + analog clock above, panels below). When the digital clock, date, code card or analog clock were switched off,
   the block became smaller and EVERYTHING was re-centred: the panels jumped down, the analog clock slid sideways. Now the block keeps the size it has with everything shown
   (measured here with the "lock-off" class, in the same frame, so nothing flickers) and only its content is re-centred inside it: other elements stay where they were. */
function lockLayout() {
  const b = document.body, hero = document.querySelector('.hero'), hc = $('heroCopy'); if (!hero || !hc) return;
  const flags = ['no-analog', 'no-clock', 'no-date', 'no-code'].filter(c => b.classList.contains(c));
  b.classList.add('lock-off'); flags.forEach(c => b.classList.remove(c));
  const rc = hc.getBoundingClientRect(), w = Math.ceil(rc.width), h = Math.ceil(rc.height), hh = Math.ceil(hero.getBoundingClientRect().height);
  flags.forEach(c => b.classList.add(c)); b.classList.remove('lock-off');
  const r = document.documentElement.style;
  r.setProperty('--hc-w', w + 'px'); r.setProperty('--hc-h', h + 'px'); r.setProperty('--hero-h', hh + 'px');
}

/* ---------- clock (rAF; text refreshed once per second) ---------- */
const clockEls = Object.fromEntries(['clock','ch','cm','cs','date','dayPct','weekPct','monthPct','yearPct','dayBar','weekBar','monthBar','yearBar','dayCounter','secondHand','minuteHand','hourHand'].map(id => [id, $(id)]));
function setText(el, v) { if (el._v !== v) { el._v = v; el.textContent = v; } }
const pad2 = n => String(n).padStart(2, '0');
let lastStamp = -1;
const clkHour = h => (state.clk && state.clk.h12) ? (h % 12 || 12) : h;
function fmtDate(now) {
  const f = state.clk ? state.clk.dfmt : 0, d = pad2(now.getDate()), m = now.getMonth(), y = now.getFullYear(), ua = ydUA();
  const wd = (ua ? weekdaysUA : weekdays)[now.getDay()].toUpperCase(), mn = (ua ? monthsUA : months)[m];
  if (f === 1) return `${ydWdShort(now.getDay())} · ${d} ${mn.slice(0, 3)}`;
  if (f === 2) return `${d}.${pad2(m + 1)}.${y}`;
  if (f === 4) return `${y}-${pad2(m + 1)}-${d}`;
  if (f === 5) return wd;
  if (f === 6) return `${d} ${mn}`;
  return `${wd} · ${d} ${mn} ${y}`;
}
function renderTime(now) {
  const y = now.getFullYear(), m = now.getMonth(), d = now.getDate(), h = now.getHours(), mi = now.getMinutes(), s = now.getSeconds();
  const today = new Date(y, m, d), tomorrow = new Date(y, m, d + 1), first = new Date(y, 0, 1), nextY = new Date(y + 1, 0, 1);
  const dp = (now - today) / (tomorrow - today) * 100;
  const monday = (now.getDay() + 6) % 7, ws = new Date(y, m, d - monday), we = new Date(y, m, d - monday + 7);
  const wp = (now - ws) / (we - ws) * 100, yp = (now - first) / (nextY - first) * 100, mp = (now - new Date(y, m, 1)) / (new Date(y, m + 1, 1) - new Date(y, m, 1)) * 100;
  // Math.round: with daylight saving a plain floor() gives "yesterday" all summer
  const day = Math.round((today - first) / 86400000) + 1, total = Math.round((nextY - first) / 86400000);
  setText(clockEls.ch, state.clk && state.clk.lz === 0 ? String(clkHour(h)) : pad2(clkHour(h))); setText(clockEls.cm, pad2(mi)); setText(clockEls.cs, pad2(s));
  setText(clockEls.date, fmtDate(now));
  [['dayPct','dayBar',dp],['weekPct','weekBar',wp],['monthPct','monthBar',mp],['yearPct','yearBar',yp]].forEach(([a, b, v]) => {
    setText(clockEls[a], v.toFixed(2) + '%');
    clockEls[b].style.width = Math.max(0, Math.min(100, v)) + '%';
  });
  setText(clockEls.dayCounter, `${t('dayWord')} ${day} / ${total}`);
  if (window.ckTime) ckTime(now);
}
window.forceClockUpdate = function() {
  lastStamp = -1;
  Object.values(clockEls).forEach(el => { if (el) el._v = null; });
  renderTime(new Date());
  try { if (typeof applyVisual === 'function') applyVisual(); } catch (_) {}
};
/* 3.1 optimisation: the analog hands are drawn at 30 fps (not 60), and when the analog clock is off the page wakes up only once a second instead of every frame */
let lastFrame = 0;
const analogShown = () => !document.body.classList.contains('no-analog') && !state.hidden.analog;
function tick(ts) {
  const now = new Date(), an = analogShown() && !document.hidden, smooth = !(state.clk && !state.clk.smooth);   // part 39: no per-frame wake-ups when the second hand ticks once a second
  if (an && !(ts - lastFrame < 20)) {
    lastFrame = ts;
    const sec = now.getSeconds() + (state.clk && !state.clk.smooth ? 0 : now.getMilliseconds() / 1000), mi = now.getMinutes(), h = now.getHours();
    clockEls.secondHand.style.transform = `translateX(-50%) rotate(${sec * 6}deg)`;
    clockEls.minuteHand.style.transform = `translateX(-50%) rotate(${mi * 6 + sec * .1}deg)`;
    clockEls.hourHand.style.transform = `translateX(-50%) rotate(${(h % 12) * 30 + mi * .5 + sec / 120}deg)`;
  }
  const stamp = Math.floor(now.getTime() / 1000);
  if (stamp !== lastStamp) { lastStamp = stamp; renderTime(now); }
  if (an && smooth) { if (window.ydPf && ydPf.next) ydPf.next(tick, 30); else requestAnimationFrame(tick); } else setTimeout(tick, 1005 - now.getMilliseconds());
}

/* ---------- toast & clipboard ---------- */
let toastTimer = null;
function toast(msg) {
  const el = $('toast'); el.textContent = msg; el.classList.add('show');
  clearTimeout(toastTimer); toastTimer = setTimeout(() => el.classList.remove('show'), 2800);
}
async function copyText(text) {
  try { if (navigator.clipboard && window.isSecureContext) { await navigator.clipboard.writeText(text); return true; } } catch (_) {}
  try {   // fallback for embedded browsers without the Clipboard API
    const ta = document.createElement('textarea');
    ta.value = text; ta.setAttribute('readonly', '');
    ta.style.cssText = 'position:fixed;left:-9999px;top:0;opacity:0;user-select:text';
    document.body.appendChild(ta); ta.select(); ta.setSelectionRange(0, text.length);
    const ok = document.execCommand('copy'); ta.remove(); return ok;
  } catch (_) { return false; }
}

/* ---------- keyboard sheet ---------- */
let target = 'brand', sheetOpen = false, sheetFromDesk = false;   // sheetFromDesk: opened with the pencil on the Notes panel
const ta = () => $('sheetEditor');
const isNote = () => target === 'note';
function updateCount() { $('sheetCount').textContent = `${ta().value.length} / ${ta().maxLength}`; }
function refreshSheet() {
  ta().value = isNote() ? state.note : (state.texts[target] || ''); updateCount();
  $('sheetTitle').textContent = `${t('editing')} · ${t(chipNames[isNote() ? 'notesPanel' : target]).toUpperCase()}`;
}
function openSheet(k) {
  target = k; ta().maxLength = isNote() ? NOTE_MAX : 120; refreshSheet(); ydHistReset(); sheetOpen = true; $('kbSheet').classList.toggle('sheet-note', isNote());
  $('kbSheet').classList.add('open'); $('kbSheet').setAttribute('aria-hidden', 'false');
  setTimeout(() => ta().focus({preventScroll: true}), 80);
}
function closeSheet() { sheetOpen = false; sheetFromDesk = false; $('kbSheet').classList.remove('emoji-on'); $('kbSheet').classList.remove('open'); $('kbSheet').setAttribute('aria-hidden', 'true'); ta().blur(); }
/* Release 1.1: own undo / redo for the text field (Ctrl+Z / Ctrl+Y or Ctrl+Shift+Z, and the buttons): it also sees paste, clear and emoji, which the browser's own undo cannot */
let hist = [''], hIdx = 0, hLast = 0;
function ydHistReset() { hist = [ta().value]; hIdx = 0; hLast = 0; ydHistBtns(); }
function ydHistBtns() { const u = $('noteUndo'), r = $('noteRedo'); if (u) u.disabled = hIdx <= 0; if (r) r.disabled = hIdx >= hist.length - 1; }
function ydHistPush(typing) {
  const v = ta().value; if (v === hist[hIdx]) return;
  const now = Date.now();
  hist.length = hIdx + 1;
  if (typing && hIdx > 0 && now - hLast < 900) hist[hIdx] = v;   // fast typing is one step
  else { hist.push(v); if (hist.length > 200) hist.shift(); hIdx = hist.length - 1; }
  hLast = typing ? now : 0; ydHistBtns();
}
function ydHistStep(d) {
  const n = hIdx + d; if (n < 0 || n >= hist.length) return;
  hIdx = n; hLast = 0; ta().value = hist[hIdx]; commitState(); ta().focus({preventScroll: true});
  const L = ta().value.length; try { ta().setSelectionRange(L, L); } catch (_) {}
  ydHistBtns();
}
function commitState() {
  if (isNote()) state.note = ta().value.slice(0, NOTE_MAX); else state.texts[target] = ta().value.slice(0, 120);
  save(); applyVisual(); updateCount(); if (moveMode) positionChips();
}
function commitField(e) {
  const typing = !!(e && e.type === 'input');
  if (!isNote()) { const v = ta().value.replace(/[\r\n]+/g, ' '); if (v !== ta().value) ta().value = v; }   // a one-line text never gets a line break
  ydHistPush(typing); commitState();
}
function insertAtCaret(text) {
  const e0 = ta(); e0.focus({preventScroll: true});
  if (!isNote()) text = text.replace(/\s*[\r\n]+\s*/g, ' ');
  const s = e0.selectionStart ?? e0.value.length, e = e0.selectionEnd ?? s;
  text = text.slice(0, Math.max(0, e0.maxLength - (e0.value.length - (e - s))));
  if (!text && s === e) return;
  e0.setRangeText(text, s, e, 'end'); commitField();
}
function backspace() {
  const e0 = ta(); e0.focus({preventScroll: true});
  let s = e0.selectionStart, e = e0.selectionEnd;
  if (s === e) { if (s === 0) return; s -= 1; }
  e0.setRangeText('', s, e, 'end'); commitField();
}
async function pasteInto() {
  try { const txt = await navigator.clipboard.readText(); if (txt) { insertAtCaret(txt); return; } } catch (_) {}
  ta().focus({preventScroll: true}); toast(t('pasteFail'));
}

/* 3.02: pencil on the Notes panel = edit the note right from the desktop (works whenever the wallpaper can be clicked: AI chat open (Ctrl+Alt+A), Lively / Wallpaper Engine) */
function deskNoteEdit() {
  if (SECONDARY || moveMode) return;
  if (sheetOpen && isNote()) { closeSheet(); return; }
  openSheet('note'); sheetFromDesk = !editorOpen;
}
$('noteEditBtn').addEventListener('click', e => { e.stopPropagation(); deskNoteEdit(); });


/* ---------- sizes, templates, palettes ---------- */
function cycleSize(k, d) {
  if (k === 'pct' || k === 'musicw') { const o = k === 'pct' ? state.pct : state.mw; o.size = Math.max(0, Math.min(4, o.size + d)); save(); if (window.w2Apply) w2Apply(); refreshChip(k); followChips(500); return; }   // 3.1: the timer widget keeps its own size in state.timer.size
  const v = Math.max(0, Math.min(4, (state.panelSizes[k] ?? 2) + d)); if (v === state.panelSizes[k]) return;
  state.panelSizes[k] = v; save(); applySizes(); refreshChip(k); followChips(750);
}
function followChips(ms) { const end = performance.now() + ms; (function f() { layoutChips(); if (performance.now() < end) requestAnimationFrame(f); })(); }
const tpls = [
  ['Classic','300 22px Consolas,monospace'],['Thin','100 26px "Segoe UI Light","Segoe UI",sans-serif'],['Segment','700 22px "Lucida Console",monospace;color:var(--accent)'],
  ['Minimal','200 26px "Segoe UI",sans-serif'],['Terminal','400 20px Consolas,monospace;color:var(--warm)'],['Analog','300 18px Consolas,monospace'],
  ['Outline','800 26px "Segoe UI",sans-serif;color:transparent;-webkit-text-stroke:1px var(--text)'],['Stacked','700 22px "Segoe UI",sans-serif;color:var(--accent)'],
  ['Glass','300 22px "Segoe UI",sans-serif'],['Neon','400 22px Consolas,monospace;color:var(--accent);text-shadow:0 0 10px var(--accent)'],
  ['Retro LED','700 20px "Lucida Console",Consolas,monospace;color:var(--warm);text-shadow:0 0 8px var(--warm);letter-spacing:.08em'],
  ['Card','300 22px Consolas,monospace;border-left:3px solid var(--accent);padding-left:10px;background:rgba(255,255,255,.05);padding-right:10px'],
  ['Pill','600 18px "Segoe UI",sans-serif;color:var(--bg);background:var(--accent);border-radius:999px;padding:3px 16px'],
  ['Gradient','700 24px "Segoe UI",sans-serif;background:linear-gradient(100deg,var(--accent),var(--warm));-webkit-background-clip:text;background-clip:text;color:transparent;-webkit-text-fill-color:transparent'],
  ['Flip','600 20px "Segoe UI",sans-serif;background:rgba(var(--p),.7);border:1px solid rgba(var(--t),.2);border-radius:6px;padding:2px 10px'],
  ['Frame','200 22px Consolas,monospace;letter-spacing:.18em;border-top:1px solid var(--accent);border-bottom:1px solid var(--accent);padding:4px 10px']
];
function renderTemplates() {
  const g = $('tplGrid'); g.innerHTML = '';
  tpls.forEach(([name, css], i) => {
    const b = document.createElement('button'); b.type = 'button'; b.className = 'tpl-card' + (state.tpl === i ? ' selected' : '');
    b.innerHTML = `<div class="tpl-prev"><span>12:34</span></div><strong>${String(i + 1).padStart(2,'0')} · ${name}</strong>`;
    b.querySelector('span').style.cssText = 'font:' + css;
    b.onclick = () => setTpl(i); g.appendChild(b);
  });
}
function setTpl(i) { state.tpl = i; save(); applyVisual(); renderTemplates(); replay(); }
function replay() {
  document.querySelectorAll('.clock,.date,.code-card,.analog-clock,.hero-copy').forEach(e => { e.style.animation = 'none'; void e.offsetWidth; e.style.animation = ''; });
  if (moveMode) followChips(700);
}
function renderPalettes() {
  const grid = $('paletteGrid'); grid.innerHTML = '';
  const all = [{...state.custom, name: t('customPal'), idx: -1}].concat(palettes.map((p, i) => ({...p, idx: i})));
  all.forEach(p => {
    const b = document.createElement('button'); b.type = 'button'; b.className = 'palette-card' + (state.palette === p.idx ? ' selected' : '');
    b.innerHTML = `<div class="palette-preview"><span style="background:${p.bg}"></span><span style="background:${p.accent}"></span><span style="background:${p.text}"></span><span style="background:${p.warm}"></span></div>`; { const st = document.createElement('strong'); st.textContent = p.name; b.append(st); }
    b.onclick = () => { state.palette = p.idx; state.dtheme = 0; state.scene = 0; save(); applyPalette(); renderPalettes(); renderPickers(); };
    grid.appendChild(b);
  });
  renderDeskThemes();
}
function renderDeskThemes() { if (typeof ydScUi === 'function') ydScUi(); }   // the scenes (scenes.js)
window.addEventListener('load', () => { applyPalette(); renderDeskThemes(); });
const pickKeys = [['bg','cBg'],['text','cText'],['accent','cAccent'],['warm','cWarm']];
function renderPickers() {
  const box = $('customPickers'), cur = state.palette === -1 ? state.custom : palettes[state.palette] || palettes[0];
  if (!box.children.length) pickKeys.forEach(([k, n]) => {
    const l = document.createElement('label'); l.className = 'pk'; l.innerHTML = `<input type="color" data-k="${k}"><span data-i18n="${n}"></span>`;
    l.firstChild.oninput = e => {
      if (state.palette !== -1) { state.custom = {bg: cur.bg, text: cur.text, accent: cur.accent, warm: cur.warm}; state.palette = -1; }
      state.custom[k] = e.target.value; state.dtheme = 0; state.scene = 0; save(); applyPalette(); renderPalettes();
    };
    box.appendChild(l);
  });
  box.querySelectorAll('input').forEach(i => i.value = cur[i.dataset.k]);
  box.querySelectorAll('[data-i18n]').forEach(e => e.textContent = t(e.dataset.i18n));
}

/* ---------- translations ---------- */
/* Release 1.1 part 8: note formatting. Markup kept in the note text (so undo, AI, presets keep working):
   **bold**  *italic*  ++underline++  ~~strike~~  {s24}bigger text{/}  {f:serif}other font{/}  {c:#ff8800}colour{/}  */
const NOTE_FONTS = {sans: "'Segoe UI',system-ui,sans-serif", serif: "Georgia,'Times New Roman',serif", mono: "Consolas,'Courier New',monospace", hand: "'Segoe Print','Comic Sans MS',cursive", bold: "Impact,'Arial Black',sans-serif", elegant: "'Palatino Linotype',Palatino,'Book Antiqua',serif"};
function noteMarkdown(s) {
  let h = String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  h = h.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>').replace(/(^|[^\w])__(?!\s)(.+?)(?<!\s)__(?!\w)/g, '$1<strong>$2</strong>');
  h = h.replace(/\+\+(.+?)\+\+/g, '<u>$1</u>').replace(/~~(.+?)~~/g, '<s>$1</s>');
  h = h.replace(/\*(?![\s*])([^*\n]+?)(?<![\s*])\*/g, '<em>$1</em>').replace(/(^|[^\w])_(?![\s_])([^_\n]+?)(?<![\s_])_(?!\w)/g, '$1<em>$2</em>');   // 1.3 part 16: my_file_name and 2 * 3 * 4 stay as typed
  let open = 0;
  h = h.replace(/\{(?:s(\d{1,2})|f:([a-z]+)|c:(#[0-9a-fA-F]{6}))\}|\{\/\}/g, (m, sz, f, c) => {
    if (m === '{/}') { if (open > 0) { open--; return '</span>'; } return ''; }
    let st = '';
    if (sz) st = 'font-size:' + Math.max(8, Math.min(72, +sz)) + 'px;line-height:1.3';
    else if (f && NOTE_FONTS[f]) st = 'font-family:' + NOTE_FONTS[f];
    else if (c) st = 'color:' + c;
    else return m;
    open++; return '<span style="' + st + '">';
  });
  while (open-- > 0) h += '</span>';
  return h.replace(/\n/g, '<br>');
}
function setNoteText() {
  const el = $('noteDisplay');
  if (!el) return;
  const raw = state.note || '';
  if (!raw) { el.textContent = t('notePlaceholder'); el._noteHtml = null; if (window.ydNotePrev) window.ydNotePrev(); return; }   // placeholder as text
  const html = noteMarkdown(raw);
  if (el._noteHtml !== html) { el._noteHtml = html; el.innerHTML = html; if (window.ydNoteTicks) ydNoteTicks(); }
  if (window.ydNotePrev) window.ydNotePrev();   // Part 6: markdown bold/italic; same html = no repaint
}
function applyTranslations() {
  document.querySelectorAll('[data-i18n]').forEach(e => e.textContent = t(e.dataset.i18n));
  document.documentElement.lang = state.uiLang === 'UA' ? 'uk' : 'en';
  if (applyTranslations._lang !== state.uiLang) {   // 1.4: language changed -> the date and "DAY n / 365" are drawn again on the next tick
    applyTranslations._lang = state.uiLang;
    Object.values(clockEls).forEach(el => { if (el) el._v = null; });
    const ad = $('anDate'); if (ad) ad._v = null;
  }
  $('uiEN').classList.toggle('active', state.uiLang === 'EN'); $('uiUA').classList.toggle('active', state.uiLang === 'UA');
  setNoteText();
  renderPalettes(); renderTemplates(); renderAuto(); renderGpu(); renderMega(); renderHotkeys(); quitLabels(); if (sheetOpen) refreshSheet();
  if (resetTimer) $('resetEditor').textContent = t('resetConfirm');
  if (moveMode) buildChips();
  if (window.aiOnTranslate) window.aiOnTranslate();
  if (window.ydNoteFmtLang) window.ydNoteFmtLang();   // part 48: notes toolbar texts
}

/* ---------- editor open / close ---------- */
function setEditor(open) {
  editorOpen = open; $('editorOverlay').classList.toggle('open', open); $('editorOverlay').setAttribute('aria-hidden', String(!open));
  if (open) { renderPalettes(); renderTemplates(); renderPickers(); if (HOST) { hostAuto('GET'); hostGpu('GET'); hostMega('GET'); hostHk(); } }
  else hkStop();
}

/* ---------- move mode ---------- */
const clampRange = (v, lo, hi) => lo > hi ? v : Math.min(hi, Math.max(lo, v));
const gridStep = () => innerWidth / ((state.fm && state.fm.cell) || 48);
let chipRaf = 0;

function setDragMode(mode) {
  state.snap = mode; save();
  document.body.classList.toggle('grid-mode', mode === 'grid');
  $('modeFree').classList.toggle('active', mode === 'free');
  $('modeGrid').classList.toggle('active', mode === 'grid');
  $('gridOverlay').style.setProperty('--cell', gridStep() + 'px');
}
const hasSizeKey = k => panelKeys.includes(k) || ['pct','musicw'].includes(k);
function mkBtn(txt, cls, fn, label) { const b = document.createElement('button'); b.type = 'button'; b.className = cls; b.textContent = txt; if (label) b.setAttribute('aria-label', label); b.onclick = e => { e.stopPropagation(); fn(); }; return b; }
function buildChips() {
  const layer = $('moveLayer'); layer.innerHTML = '';
  chipKeys.forEach(k => {
    const chip = document.createElement('div'); chip.className = 'move-chip'; chip.dataset.key = k;
    const grip = document.createElement('span'); grip.className = 'chip-grip'; grip.textContent = '⠿';
    const name = document.createElement('span'); name.className = 'chip-name'; name.textContent = t(chipNames[k]);
    chip.append(grip, name);
    const ek = textKeys.includes(k) ? k : (k === 'notesPanel' ? 'note' : null);
    if (ek) chip.appendChild(mkBtn('✎', 'chip-btn chip-edit', () => openSheet(ek), 'Edit'));
    if (hasSizeKey(k)) { chip.appendChild(mkBtn('−', 'chip-btn chip-m', () => cycleSize(k, -1), '−')); chip.appendChild(mkBtn('+', 'chip-btn chip-p', () => cycleSize(k, 1), '+')); }
    chip.appendChild(mkBtn('', 'chip-vis', () => { state.hidden[k] = !state.hidden[k]; save(); setOffsetStyle(k); refreshChip(k); layoutChips(); }));
    layer.appendChild(chip); refreshChip(k);
  });
  positionChips();
}
function refreshChip(k) {
  const chip = $('moveLayer').querySelector(`[data-key="${k}"]`); if (!chip) return;
  chip.classList.toggle('is-hidden', !!state.hidden[k]); chip.classList.toggle('selected', selectedMove === k);
  chip.querySelector('.chip-vis').textContent = state.hidden[k] ? t('show') : t('hide');
  if (hasSizeKey(k)) { const v = k === 'pct' ? state.pct.size : k === 'musicw' ? state.mw.size : (state.panelSizes[k] ?? 2); chip.querySelector('.chip-m').disabled = v <= 0; chip.querySelector('.chip-p').disabled = v >= 4; }
}
function layoutChips() {
  if (!moveMode) return;
  const W = innerWidth, H = innerHeight;
  $('moveLayer').querySelectorAll('.move-chip').forEach(chip => {
    const key = chip.dataset.key, el = $(elementIds[key]); if (!el) return;
    const sc = SCALES[state.uiScale], r = el.getBoundingClientRect(), w = chip.offsetWidth * sc, h = chip.offsetHeight * sc;
    let y = key === 'bottomGrid' ? r.bottom + 4 : r.top - h - 4;
    chip.style.transform = `translate(${clampRange(r.left, 4, W - w - 4)}px,${clampRange(y, 4, H - h - 4)}px) scale(${sc})`;
  });
}
function positionChips() { cancelAnimationFrame(chipRaf); chipRaf = requestAnimationFrame(layoutChips); }
function selectMove(key) {
  selectedMove = key;
  editKeyList.forEach(k => { $(elementIds[k]).classList.toggle('selected', k === key); refreshChip(k); });
}
function beginMove() {
  if (moveMode) return;
  setEditor(false);
  moveMode = true;
  document.body.classList.add('move-mode');
  document.querySelectorAll('.moveable').forEach(e => e.classList.add('editing-target'));
  $('moveBar').setAttribute('aria-hidden', 'false');
  selectedMove = null; buildChips(); setDragMode(state.snap);
}
function endMove() {
  closeSheet();
  moveMode = false; dragging = null; selectedMove = null; save();
  document.body.classList.remove('move-mode');
  document.querySelectorAll('.moveable').forEach(e => e.classList.remove('editing-target', 'selected'));
  $('moveLayer').innerHTML = ''; $('moveBar').setAttribute('aria-hidden', 'true');
  $('guideV').style.opacity = $('guideH').style.opacity = 0;
}
/* Works out how far (px) an element may move: snapping + keeping it fully on screen. */
function computeShift(rect, dx, dy, snap) {
  const W = innerWidth, H = innerHeight;
  if (snap === 'grid') {
    const st = gridStep();
    dx = Math.round((rect.left + dx) / st) * st - rect.left;
    dy = Math.round((rect.top + dy) / st) * st - rect.top;
  } else if (snap === 'free') {
    const cx = rect.left + dx + rect.width / 2, cy = rect.top + dy + rect.height / 2, T = 8;
    if (Math.abs(cx - W / 2) < T) dx += W / 2 - cx;
    if (Math.abs(cy - H / 2) < T) dy += H / 2 - cy;
  }
  dx = clampRange(dx, -rect.left, W - rect.right);
  dy = clampRange(dy, -rect.top, H - rect.bottom);
  const gv = snap === 'free' && Math.abs(rect.left + dx + rect.width / 2 - W / 2) < 1;
  const gh = snap === 'free' && Math.abs(rect.top + dy + rect.height / 2 - H / 2) < 1;
  return {dx, dy, gv, gh};
}
function setOffset(key, x, y) {
  state.offsets[key] = [Math.round(x * 1000) / 1000, Math.round(y * 1000) / 1000];
  setOffsetStyle(key); positionChips();
}
function moveTargetKey(e) {
  const chip = e.target.closest('.move-chip');
  if (chip) return chip.dataset.key;
  const el = e.target.closest('.moveable');
  // the grid can only be dragged by its tag, otherwise empty space around the panels would drag everything
  return el && el.dataset.key !== 'bottomGrid' ? el.dataset.key : null;
}
function onPointerDown(e) {
  if (!moveMode || e.button !== 0 || e.target.closest('.move-bar') || e.target.closest('.chip-vis, .chip-btn')) return;
  const key = moveTargetKey(e); if (!key) return;
  if (window.wzLocked && wzLocked(key)) { selectMove(key); if (typeof toast === 'function') toast(state.uiLang === 'EN' ? 'This widget is locked' : 'Віджет заблоковано'); e.preventDefault(); return; }
  const el = $(elementIds[key]);
  dragging = {key, id: e.pointerId, sx: e.clientX, sy: e.clientY, base: state.offsets[key].slice(), rect: el.getBoundingClientRect()};
  selectMove(key);
  try { e.target.setPointerCapture(e.pointerId); } catch (_) {}
  e.preventDefault();
}
function onPointerMove(e) {
  if (!dragging || e.pointerId !== dragging.id) return;
  const c = computeShift(dragging.rect, e.clientX - dragging.sx, e.clientY - dragging.sy, state.snap);
  setOffset(dragging.key, dragging.base[0] + c.dx / innerWidth * 100, dragging.base[1] + c.dy / innerHeight * 100);
  $('guideV').style.opacity = c.gv ? 1 : 0; $('guideH').style.opacity = c.gh ? 1 : 0;
}
function onPointerUp(e) {
  if (!dragging || e.pointerId !== dragging.id) return;
  dragging = null; save();
  $('guideV').style.opacity = $('guideH').style.opacity = 0;
}
function nudge(dx, dy) {
  if (!selectedMove) return;
  const key = selectedMove; if (window.wzLocked && wzLocked(key)) return;
  const r = $(elementIds[key]).getBoundingClientRect(), base = state.offsets[key];
  const c = computeShift(r, dx, dy, 'none');
  setOffset(key, base[0] + c.dx / innerWidth * 100, base[1] + c.dy / innerHeight * 100); save();
}
function resetElement(key) { state.offsets[key] = defaultOffsets[key].slice(); setOffsetStyle(key); positionChips(); save(); }
function resetOffsets() { state.offsets = clone(defaultOffsets); save(); applyOffsets(); positionChips(); }
function alignPanels() { panelKeys.forEach(k => state.offsets[k] = [0, 0]); save(); applyOffsets(); positionChips(); }

/* ---------- media (Wallpaper Engine Media Integration) ---------- */
function setMediaState(n) { mediaState = n; $('mediaStatus').textContent = n.toUpperCase(); $('equalizer').classList.toggle('playing', n === 'playing'); }
function mediaProperties(e) { if (!e) return; $('track').textContent = e.title || 'NO MEDIA DETECTED'; $('artist').textContent = e.artist || 'Enable Media Integration in Wallpaper Engine'; }
function mediaStatus(e) { if (!e) return; if (e.enabled === false) { $('track').textContent = 'MEDIA INTEGRATION OFF'; $('artist').textContent = 'Enable Media Integration in Wallpaper Engine'; setMediaState('stopped'); } }
function mediaPlayback(e) {
  if (!e) return; const p = window.wallpaperMediaIntegration?.playback || {};
  if (e.state === p.PLAYING) setMediaState('playing'); else if (e.state === p.PAUSED) setMediaState('paused'); else setMediaState('stopped');
}
function mediaThumbnail(e) {
  const box = $('album'); box.innerHTML = '';
  if (!e?.thumbnail) { box.textContent = '♪'; return; }   // new track without artwork must not keep the old cover
  const img = document.createElement('img'); img.src = e.thumbnail; box.appendChild(img);
}
if (typeof window.wallpaperRegisterMediaStatusListener === 'function') window.wallpaperRegisterMediaStatusListener(mediaStatus);
if (typeof window.wallpaperRegisterMediaPropertiesListener === 'function') window.wallpaperRegisterMediaPropertiesListener(mediaProperties);
if (typeof window.wallpaperRegisterMediaThumbnailListener === 'function') window.wallpaperRegisterMediaThumbnailListener(mediaThumbnail);
if (typeof window.wallpaperRegisterMediaPlaybackListener === 'function') window.wallpaperRegisterMediaPlaybackListener(mediaPlayback);

/* ---------- Wallpaper Engine properties panel ----------
   WE sends every property on load. Values that did not change since the last run are skipped,
   otherwise they would overwrite whatever was edited in the on-screen editor. */
let propsReady = false;
window.wallpaperPropertyListener = {
  applyUserProperties(p) {
    if (!p) return;
    const first = !propsReady; propsReady = true;
    const handlers = {
      brandText:   v => state.texts.brand   = String(v).slice(0, 120),
      customText1: v => state.texts.custom1 = String(v).slice(0, 120),
      customText2: v => state.texts.custom2 = String(v).slice(0, 120),
      customText3: v => state.texts.custom3 = String(v).slice(0, 120),
      template:    v => { const n = Number(v); if (n >= 0 && n < TPL_COUNT) state.tpl = n; },
      desktopNote: v => state.note          = String(v).slice(0, NOTE_MAX),
      palette:     v => { const n = Number(v); if (palettes[n]) { state.palette = n; state.dtheme = 0; state.scene = 0; } },
      uiLanguage:  v => state.uiLang        = String(v).toUpperCase() === 'UA' ? 'UA' : 'EN'
    };
    for (const [name, apply] of Object.entries(handlers)) {
      const v = p[name]?.value;
      if (v === undefined) continue;
      if (first && state.props[name] === v) continue;
      state.props[name] = v; apply(v);
    }
    save(); applyVisual(); applyTranslations(); renderPalettes(); renderTemplates(); renderPickers();
    if (sheetOpen) refreshSheet();
  }
};

/* ---------- wiring ---------- */
$('openEditor').onclick = () => setEditor(true);
$('closeEditor').onclick = () => setEditor(false);
document.querySelectorAll('.editor-tab').forEach(b => b.onclick = () => {
  document.querySelectorAll('.editor-tab').forEach(x => x.classList.toggle('active', x === b));
  document.querySelectorAll('.editor-page').forEach(x => x.classList.toggle('active', x.dataset.page === b.dataset.tab));
});
$('uiEN').onclick = () => { state.uiLang = 'EN'; save(); applyTranslations(); renderPickers(); };
$('uiUA').onclick = () => { state.uiLang = 'UA'; save(); applyTranslations(); renderPickers(); };

ta().addEventListener('input', commitField);
$('pasteBtn').onclick = pasteInto;
$('clearBtn').onclick = () => { ta().value = ''; commitField(); ta().focus({preventScroll: true}); };   // Release 1.1: not lost for good: Ctrl+Z brings the text back
$('noteUndo').onclick = () => ydHistStep(-1);
$('noteRedo').onclick = () => ydHistStep(1);
$('noteList').onclick = () => {   // Release 1.1: a check-list line: puts ☐ at the start of the current line (again = ☑, again = removes it)
  const e0 = ta(); e0.focus({preventScroll: true});
  const v = e0.value, p = e0.selectionStart ?? v.length, s = v.lastIndexOf('\n', p - 1) + 1;
  const m = /^(☐|☑) ?/.exec(v.slice(s));
  let rep2;
  if (!m) rep2 = '☐ '; else if (m[1] === '☐') rep2 = '☑ '; else rep2 = '';
  const old = m ? m[0] : '';
  const out = v.slice(0, s) + rep2 + v.slice(s + old.length);
  if (out.length > e0.maxLength) return;
  e0.value = out; const np = Math.max(s, p + rep2.length - old.length); e0.setSelectionRange(np, np); commitField();
};
$('sheetDone').onclick = closeSheet;
$('markOk').onclick = () => insertAtCaret('✓');
$('markNo').onclick = () => insertAtCaret('✗');
$('emojiBtn').onclick = () => $('kbSheet').classList.toggle('emoji-on');
['✅','❌','⭐','❤️','🔥','✨','😀','😎','🙂','😉','👍','🚀','💡','⚡','🎯','🎮','🎵','💻','📌','📝','⏰','🌙','☀️','🌸','⌫'].forEach(em => {
  const b = document.createElement('button'); b.type = 'button'; b.textContent = em;
  if (em === '⌫') b.onclick = backspace; else b.onclick = () => insertAtCaret(em);
  $('emojiBox').appendChild(b);
});
document.querySelectorAll('.subtab').forEach(b => b.onclick = () => {
  document.querySelectorAll('.subtab').forEach(x => x.classList.toggle('active', x === b));
  document.querySelectorAll('.subpage').forEach(x => x.classList.toggle('active', x.dataset.subpage === b.dataset.sub));
});
$('autoToggle').onclick = () => hostAuto('POST', !autoOn);
$('megaToggle').onclick = () => hostMega('POST', !megaOn);
$('gpuToggle').onclick = () => hostGpu('POST', !gpuOn).then(() => hostFlush().then(() => hostCall('/__restart')));

/* ---------- 3.3: configurable hotkeys (standalone host only) ---------- */
const HK_CODES = (() => {
  const m = {Space: 0x20, Enter: 0x0D, NumpadEnter: 0x0D, Tab: 0x09, Backspace: 0x08, Insert: 0x2D, Delete: 0x2E, Home: 0x24, End: 0x23, PageUp: 0x21, PageDown: 0x22,
    ArrowLeft: 0x25, ArrowUp: 0x26, ArrowRight: 0x27, ArrowDown: 0x28, Pause: 0x13, PrintScreen: 0x2C, ScrollLock: 0x91,
    Backquote: 0xC0, Minus: 0xBD, Equal: 0xBB, BracketLeft: 0xDB, BracketRight: 0xDD, Backslash: 0xDC, Semicolon: 0xBA, Quote: 0xDE, Comma: 0xBC, Period: 0xBE, Slash: 0xBF,
    NumpadMultiply: 0x6A, NumpadAdd: 0x6B, NumpadSubtract: 0x6D, NumpadDecimal: 0x6E, NumpadDivide: 0x6F};
  for (let i = 0; i < 26; i++) m['Key' + String.fromCharCode(65 + i)] = 0x41 + i;
  for (let i = 0; i < 10; i++) { m['Digit' + i] = 0x30 + i; m['Numpad' + i] = 0x60 + i; }
  for (let i = 1; i <= 24; i++) m['F' + i] = 0x6F + i;
  return m;
})();
/* two of Ctrl / Alt / Shift, or Win: a lone Ctrl+C-style combo would break normal shortcuts in every program */
function hkRule(m) { const n = (m & 1 ? 1 : 0) + (m & 2 ? 1 : 0) + (m & 4 ? 1 : 0); return n >= 2 || (m & 8) !== 0; }
function hkMsg(text, bad) { const e = $('hkStatus'); e.textContent = text || ''; e.classList.toggle('bad', !!bad); }
function renderHotkeys() {
  [['edit', 'hkEditBtn'], ['assist', 'hkAssistBtn'], ['media', 'hkMediaBtn'], ['desk', 'hkDeskBtn'], ['random', 'hkRandomBtn'], ['find', 'hkFindBtn']].forEach(([w, id]) => {
    const b = $(id); if (!b) return;
    b.textContent = hkCapturing === w ? t('hkPress') : (HK[w] || '—');
    b.classList.toggle('capturing', hkCapturing === w); b.classList.toggle('bad', !hkOk[w] && hkCapturing !== w);
  });
}
function hkApply(j) {
  if (!j || !j.edit || !j.assist) return;
  const changed = HK.edit !== j.edit.label || HK.assist !== j.assist.label
    || HK.media !== (j.media && j.media.label) || HK.desk !== (j.desk && j.desk.label) || HK.random !== (j.random && j.random.label) || !!j.find && HK.find !== j.find.label;
  HK.edit = j.edit.label; HK.assist = j.assist.label;
  if (j.media) { HK.media = j.media.label; hkOk.media = !!j.media.ok; }
  if (j.desk)  { HK.desk  = j.desk.label;  hkOk.desk  = !!j.desk.ok; }
  if (j.random){ HK.random = j.random.label; hkOk.random = !!j.random.ok; }
  if (j.find)  { HK.find  = j.find.label;  hkOk.find  = !!j.find.ok; }
  hkOk = {edit: !!j.edit.ok, assist: !!j.assist.ok, media: hkOk.media, desk: hkOk.desk, random: hkOk.random, find: hkOk.find};
  if (changed) applyTranslations(); else renderHotkeys();
}
function hostHk(body) {
  const opt = {method: body ? 'POST' : 'GET', headers: {'X-YD': '1'}, cache: 'no-store'}; if (body) opt.body = JSON.stringify(body);
  return fetch('/__hotkeys', opt).then(r => r.json()).then(j => { hkApply(j); return j; }).catch(() => null);
}
function hkLoad() {
  return hostHk().then(j => {
    if (!j) return;
    const bad = []; if (!j.edit.ok) bad.push(j.edit.label); if (!j.assist.ok) bad.push(j.assist.label);
    if (j.media && !j.media.ok) bad.push(j.media.label);
    if (j.desk  && !j.desk.ok)  bad.push(j.desk.label);
    if (j.random && !j.random.ok) bad.push(j.random.label);
    if (j.find && !j.find.ok) bad.push(j.find.label);
    if (bad.length) hkMsg(t('hkBadStart') + bad.join(', '), true);
  });
}
function hkStop(resume) { if (!hkCapturing) return; hkCapturing = null; renderHotkeys(); if (resume !== false) hostHk({action: 'resume'}); }
function hkStart(which) {
  if (hkCapturing === which) { hkStop(); hkMsg(''); return; }
  hkCapturing = which; renderHotkeys(); hkMsg(t('hkPressSub'));
  hostHk({action: 'suspend'});   // the current combos stop working while we listen, so pressing one of them reaches the page instead of toggling edit mode
}
document.addEventListener('keydown', e => {
  if (!hkCapturing) return;
  e.preventDefault(); e.stopImmediatePropagation();
  if (e.key === 'Escape') { hkStop(); hkMsg(''); return; }
  if (['Control', 'Alt', 'Shift', 'Meta', 'AltGraph', 'OS'].includes(e.key)) return;   // wait for the real key
  const vk = HK_CODES[e.code], mods = (e.altKey ? 1 : 0) | (e.ctrlKey ? 2 : 0) | (e.shiftKey ? 4 : 0) | (e.metaKey ? 8 : 0);
  if (hkCapturing === 'find' && e.code === 'Backspace' && !mods) { hkCapturing = null; hostHk({which: 'find', off: 1}).then(j => { renderHotkeys(); hkMsg(t(j ? 'hkOffDone' : 'hkErr'), !j); }); return; }
  if (!vk) { hkMsg(t('hkNoKey'), true); return; }
  if (!hkRule(mods) && !(mods === 1 && vk === 0x20)) { hkMsg(t('hkInvalid'), true); return; }
  const which = hkCapturing; hkCapturing = null; renderHotkeys();
  hostHk({which, mods, vk}).then(j => {
    if (!j) hkMsg(t('hkErr'), true);
    else if (j.status === 'ok') hkMsg(t('hkSaved') + HK[which]);
    else if (j.status === 'busy') hkMsg(t('hkBusy'), true);
    else if (j.status === 'same') hkMsg(t('hkSame'), true);
    else if (j.status === 'invalid') hkMsg(t('hkInvalid'), true);
    else hkMsg(t('hkErr'), true);
  });
}, true);
$('hkEditBtn').onclick = () => hkStart('edit');
$('hkAssistBtn').onclick = () => hkStart('assist');
$('hkEditBtn').onblur = () => { if (hkCapturing === 'edit') hkStop(); };
$('hkAssistBtn').onblur = () => { if (hkCapturing === 'assist') hkStop(); };
/* 1.2: media / desk / random hotkeys */
const hkExtra = [['hkMediaBtn','media'],['hkDeskBtn','desk'],['hkRandomBtn','random'],['hkFindBtn','find']];
hkExtra.forEach(([id, w]) => {
  const b = $(id); if (!b) return;
  b.onclick = () => hkStart(w);
  b.onblur  = () => { if (hkCapturing === w) hkStop(); };
});
$('hkReset').onclick = () => hostHk({action: 'reset'}).then(j => { if (!j) hkMsg(t('hkErr'), true); else if (j.status === 'ok') hkMsg(t('hkResetDone')); else hkMsg(t('hkBusy'), true); });
$('quitBtn').onclick = onQuit;
/* restart the wallpaper windows (host only): save first, the host closes and reopens the browser windows */
function restartWallpaper() { hostFlush().then(() => hostCall('/__restart')); }
$('restartBtn').onclick = restartWallpaper; $('restartSys').onclick = restartWallpaper;
$('quitSys').onclick = onQuit;
$('deskBtn').onclick = () => { setEditor(false); hostCall('/__desktop'); };
$('uiScaleDown').onclick = () => changeUiScale(-1);
$('uiScaleUp').onclick = () => changeUiScale(1);
$('kbSheet').addEventListener('mousedown', e => { if (e.target.closest('button')) e.preventDefault(); });
$('startMove').onclick = beginMove;
$('doneMove').onclick = endMove;
$('modeFree').onclick = () => setDragMode('free');
$('modeGrid').onclick = () => setDragMode('grid');
$('resetOffsets').onclick = resetOffsets;

$('donateLink').addEventListener('focus', e => e.target.select());
$('copyDonate').onclick = async () => {
  const btn = $('copyDonate');
  if (await copyText(DONATE_URL)) {
    btn.textContent = t('copied'); btn.classList.add('done');
    setTimeout(() => { btn.textContent = t('copy'); btn.classList.remove('done'); }, 1800);
  } else { const i = $('donateLink'); i.focus(); i.select(); toast(t('copyFail')); }
};

/* Release 1.4: RESET ALL PERSONAL DATA - every setting, position, size, lock, preset, text, widget design and AI setting goes back to the factory state
   (two presses). Only the chaos points and the values the Wallpaper Engine sends stay. Then the page reloads so every part starts clean. */
let resetAllTimer = null;
function disarmResetAll() { clearTimeout(resetAllTimer); resetAllTimer = null; const b = $('resetAll'); b.classList.remove('armed'); b.textContent = t('resetAll'); }
$('resetAll').onclick = () => {
  const b = $('resetAll');
  if (!resetAllTimer) { b.textContent = t('resetAllSure'); b.classList.add('armed'); resetAllTimer = setTimeout(disarmResetAll, 4000); return; }
  disarmResetAll();
  const props = state.props, chaos = state.chaos;
  state = fromSaved(clone(defaults)); state.props = props; state.chaos = chaos;
  for (const k of ['yd.lastPreset', 'ydPerfSnap', 'ydSnd', 'ydSpLay', 'yd.gemLite']) { try { localStorage.removeItem(k); } catch (_) {} }
  save();
  hostFlush().then(() => location.reload());
};
let resetTimer = null;
function disarmReset() { clearTimeout(resetTimer); resetTimer = null; const b = $('resetEditor'); b.classList.remove('armed'); b.textContent = t('reset'); }
$('resetEditor').onclick = () => {
  const b = $('resetEditor');
  if (!resetTimer) { b.textContent = t('resetConfirm'); b.classList.add('armed'); resetTimer = setTimeout(disarmReset, 3500); return; }
  disarmReset();
  const props = state.props, keep = state.presets; state = clone(defaults); state.props = props; state.presets = keep;   // saved looks survive a settings reset
  closeSheet();
  save(); applyVisual(); applyTranslations(); renderTemplates(); renderPickers();
};

document.addEventListener('pointerdown', onPointerDown, true);
window.addEventListener('pointermove', onPointerMove);
window.addEventListener('pointerup', onPointerUp);
window.addEventListener('pointercancel', onPointerUp);
document.addEventListener('dblclick', e => { if (moveMode) { const k = moveTargetKey(e); if (k) resetElement(k); } });
window.addEventListener('resize', () => { lockLayout(); applyUiScale(); if (moveMode) { positionChips(); $('gridOverlay').style.setProperty('--cell', gridStep() + 'px'); } });

document.addEventListener('keydown', e => {
  const inChat = !!(e.target && e.target.closest && e.target.closest('#aiShell'));   // part 13: the chat and the note window can be open together; keys go to the window that has the focus
  if (e.key === 'Escape' && inChat && window.aiEscape && window.aiEscape()) return;
  if (e.key === 'Escape' && sheetOpen && sheetFromDesk) { closeSheet(); return; }   // 3.02: Esc first puts away the note editor opened from the desktop pencil
  if (e.key === 'Escape' && window.aiEscape && window.aiEscape()) return;
  if (e.key === 'Escape') { if (sheetOpen) closeSheet(); else if (moveMode) endMove(); else if (editorOpen) setEditor(false); return; }
  if (sheetOpen && !inChat) {
    const k = e.key.toLowerCase(), mod = e.ctrlKey || e.metaKey;
    if (mod && !e.altKey && (k === 'z' || k === 'y' || e.code === 'KeyZ' || e.code === 'KeyY')) {   // Release 1.1: Ctrl+Z / Ctrl+Y inside the note
      e.preventDefault(); e.stopPropagation();
      ydHistStep((k === 'y' || e.code === 'KeyY' || e.shiftKey) ? 1 : -1); return;
    }
    if (mod && e.key === 'Enter') { e.preventDefault(); closeSheet(); return; }
    if (document.activeElement === ta()) { if (e.key === 'Enter' && !isNote() && !e.shiftKey) { e.preventDefault(); closeSheet(); } return; }
    if (mod || e.altKey) return;
    if (e.key === 'Backspace') { e.preventDefault(); backspace(); }
    else if (e.key === 'Enter') { e.preventDefault(); if (isNote()) insertAtCaret('\n'); else closeSheet(); }
    else if (e.key.length === 1) { e.preventDefault(); insertAtCaret(e.key); }
    return;
  }
  if (moveMode) {
    const arrows = {ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1]};
    if (arrows[e.key] && selectedMove) {
      e.preventDefault();
      const step = state.snap === 'grid' ? gridStep() : (e.shiftKey ? 10 : 1);
      nudge(arrows[e.key][0] * step, arrows[e.key][1] * step);
    }
  }
});
document.addEventListener('paste', e => {
  if (!sheetOpen || document.activeElement === ta() || (e.target && e.target.closest && e.target.closest('#aiShell'))) return;
  const txt = e.clipboardData?.getData('text'); if (txt) { e.preventDefault(); insertAtCaret(txt); }
});

/* ---------- scrolling without a mouse wheel: drag on empty space (Release 1.1: the ugly up / down buttons are gone) ---------- */
let pageDrag = null;
$('editorOverlay').addEventListener('pointerdown', e => {
  const p = e.target.closest('.editor-page'); if (!p || e.target.closest('button,input,label')) return;
  pageDrag = {p, y: e.clientY, top: p.scrollTop};
});
window.addEventListener('pointermove', e => { if (pageDrag) pageDrag.p.scrollTop = pageDrag.top - (e.clientY - pageDrag.y); });
['pointerup', 'pointercancel'].forEach(ev => window.addEventListener(ev, () => pageDrag = null));

/* ---------- the monitors share the settings: a change made on one page comes to the others at once (mirror.js draws it, no reload) ---------- */
window.ydSyncOn = () => (EXTRA || window.ydMonN > 1) && !(state.mons && state.mons.sync === 0);   // the same wallpaper moves in step on all monitors (gl2.js, mybg.js)
if (HOST) {
  let ver = -1, shown = stateRaw;
  let early = 0;
  const take = txt => {
    if (!txt || txt === shown) return;
    if (typeof dragging !== 'undefined' && dragging) { setTimeout(() => take(txt), 300); return; }
    if (MIRROR && typeof window.mirrorLive !== 'function' && early++ < 40) { setTimeout(() => take(txt), 250); return; }   // the main page saves at its start, before mirror.js of this page is loaded: wait for it, do not reload (was 2 reloads on every start)
    if (OWN) { shown = txt; try { const m = JSON.parse(txt).mons; if (!(m && m.m && m.m[MON] && m.m[MON].own)) return hostFlush().then(() => location.reload()); if (window.monLive) monLive(txt); } catch (_) {} return; }   // own settings: only the monitor card of the main page counts here
    if (MIRROR) { try { const m = JSON.parse(txt).mons; if (m && m.m && m.m[MON] && m.m[MON].own) return location.reload(); } catch (_) {} }
    if (window.mirrorLive && mirrorLive(txt)) { shown = stateRaw = txt; savedStr = stateStr(); }
    else if (MIRROR) { ydNote('settings changed on another monitor -> page reload'); location.reload(); }
  };
  const get = () => fetch('/__state', {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.text() : null).then(take).catch(() => {});
  (function wait() {   // a long request: the host answers when the settings file was written (v = its number, by = the monitor that wrote it)
    fetch('/__statewait?v=' + ver, {headers: {'X-YD': '1'}, cache: 'no-store'}).then(r => r.ok ? r.json() : Promise.reject(r.status)).then(j => {
      const first = ver < 0; ver = j.v; window.ydMonN = j.n | 0;
      if (!first && j.by !== MON) return get().then(wait);
      wait();
    }).catch(st => { if (st === 404) { if (MIRROR) setInterval(get, 1500); } else setTimeout(wait, 2000); });   // 404: an older host
  })();
}

/* ---------- init ---------- */
if (HOST) document.body.classList.add('host');
applyVisual(); watchBottomRow(); applyTranslations(); renderTemplates(); renderPickers();
if (HOST) { if (hostKnown && !MIRROR) hostSave(); hostAuto('GET'); hostGpu('GET'); hostMega('GET'); hkLoad(); }
if (HOST) {
  if (!hostKnown) hostRecover();
  setInterval(() => { if (!MIRROR && hostKnown && !hostBusy && !hostTimer && !dragging && (!window.ydPf || ydPf.dirtyOk()) && hostDirty()) hostSave(); }, 700);   // 3.32 safety net (see "reliable saving")
}
setDragMode(state.snap); setMediaState('stopped');
requestAnimationFrame(tick);
if (document.fonts && document.fonts.ready) document.fonts.ready.then(lockLayout);
setInterval(lockLayout, 60000);   // 3.41: the date text changes length (month / weekday names)

/* 4.3: the text sheet can be dragged away by its empty edge, so it never covers the widget you are moving */
(function () {
  const sh = document.getElementById('kbSheet'); if (!sh) return; let d = null;
  sh.addEventListener('pointerdown', e => { if (e.target !== sh || e.button !== 0) return; d = {x: e.clientX, y: e.clientY, dx: parseFloat(sh.style.getPropertyValue('--kdx')) || 0, dy: parseFloat(sh.style.getPropertyValue('--kdy')) || 0}; try { sh.setPointerCapture(e.pointerId); } catch (_) {} e.preventDefault(); });
  sh.addEventListener('pointermove', e => { if (!d) return; sh.style.setProperty('--kdx', (d.dx + e.clientX - d.x) + 'px'); sh.style.setProperty('--kdy', Math.min(0, d.dy + e.clientY - d.y + 0) + 'px'); });
  const up = () => { d = null; }; sh.addEventListener('pointerup', up); sh.addEventListener('pointercancel', up);
})();

