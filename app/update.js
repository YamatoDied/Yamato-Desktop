'use strict';
/* Yamato Desktop YD 3.78 - UPDATES FROM GITHUB (3.78: warns when the exe is older than these files, e.g. only the app folder was copied by hand).
   Loaded last (uses state, save, hostSave, i18n, t ... from the other files). Works only inside the standalone program (HOST) on the main monitor.
   - The page never talks to GitHub itself: it asks the program (YamatoDesktop.exe), which reads the latest release of
     https://github.com/YamatoDied/Yamato-Desktop/releases and, on request, downloads and installs it.
   - Edit -> LAYOUT -> UPDATES: "UPDATE" installs the new version (files are replaced, the exe is rebuilt, the program restarts),
     "DOWNLOAD" just opens the zip in the browser. Nothing is installed without a button press. */

const UPD_VER = 'Release 1.4';                                              // version of these files (the host has the same number inside the exe)
const UPD_RELEASES = 'https://github.com/YamatoDied/Yamato-Desktop/releases';
const UPD_EVERY_MS = 6 * 3600 * 1000;                               // automatic check: at start and then every 6 hours

Object.assign(i18n.EN, {
  updTitle: 'UPDATES', updText: 'New versions are published on GitHub. Check for a newer one here and install it with one press.',
  updCurrent: 'INSTALLED VERSION  ', updBadge: 'NEW',
  updInstallBtn: 'UPDATE', updInstallTo: 'UPDATE TO', updInstallConfirm: 'PRESS AGAIN - THE PROGRAM WILL RESTART', updDownloadBtn: 'DOWNLOAD (ZIP)',
  updCheckBtn: 'CHECK NOW', updPageBtn: 'ALL RELEASES ON GITHUB',
  updAutoLabel: 'Check for updates automatically', updAutoSub: 'Asks GitHub about a new version at start and every few hours. Nothing is installed without your press.',
  updStIdle: 'Not checked yet.', updStChecking: 'Checking GitHub...', updStLatest: 'You have the latest version.', updStNew: 'New version available:',
  updStAhead: 'Your version is newer than the latest release on GitHub:', updStFiles: 'Archive:', updStSource: 'No archive attached to the release - the source code will be used.',
  updStDown: 'Downloading...', updStUnpack: 'Unpacking...', updStApply: 'Installing and restarting. In a few seconds the wallpaper disappears and comes back.',
  updNotesTitle: 'WHAT IS NEW',
  updExeOld: 'The program file (exe) is version {a}, but the files are {b}. Run Build.bat once, or update with the UPDATE button (it rebuilds the exe by itself). Until then some new features may not save.',
  updErrOffline: 'Cannot reach GitHub. Check the internet connection.', updErrRate: 'GitHub temporarily limited the requests. Try again later.',
  updErrNone: 'There is no release on GitHub yet.', updErrOldExe: 'The program file is old and does not know about updates. Run Build.bat once to rebuild it.',
  updErrGeneric: 'Could not check for updates:', updErrDownload: 'Could not download the file. Check the internet or press DOWNLOAD.',
  updErrPackage: 'The downloaded archive is not the Windows edition (no YamatoHost.cs and app folder inside). Download it manually from the release page.',
  updErrUnpack: 'Could not unpack the archive (PowerShell is needed).', updErrBig: 'The file is too big.', updErrBusy: 'An update is already running.', updErrStart: 'Could not start the update.',
  updHint: 'The update replaces the files in the program folder and rebuilds the exe (like Build.bat). Your settings and presets stay. If the build fails, the previous version is restored. A copy of the old files is kept in %LOCALAPPDATA%\\YamatoDesktop\\update\\backup.'
});
Object.assign(i18n.UA, {
  updTitle: 'ОНОВЛЕННЯ', updText: 'Нові версії виходять на GitHub. Тут можна перевірити, чи є свіжіша, і поставити її одним натиском.',
  updCurrent: 'ВСТАНОВЛЕНА ВЕРСІЯ  ', updBadge: 'НОВА',
  updInstallBtn: 'ОНОВИТИ', updInstallTo: 'ОНОВИТИ ДО', updInstallConfirm: 'НАТИСНИ ЩЕ РАЗ - ПРОГРАМА ПЕРЕЗАПУСТИТЬСЯ', updDownloadBtn: 'СКАЧАТИ (ZIP)',
  updCheckBtn: 'ПЕРЕВІРИТИ ЗАРАЗ', updPageBtn: 'УСІ РЕЛІЗИ НА GITHUB',
  updAutoLabel: 'Перевіряти оновлення автоматично', updAutoSub: 'Питає GitHub про нову версію при запуску й раз на кілька годин. Без твого натискання нічого не встановлюється.',
  updStIdle: 'Ще не перевіряв.', updStChecking: 'Перевіряю GitHub...', updStLatest: 'У тебе остання версія.', updStNew: 'Доступна нова версія:',
  updStAhead: 'Твоя версія новіша за останній реліз на GitHub:', updStFiles: 'Архів:', updStSource: 'До релізу не прикріплено архів - буде взято вихідний код.',
  updStDown: 'Завантажую...', updStUnpack: 'Розпаковую...', updStApply: 'Встановлюю й перезапускаю. За кілька секунд шпалера зникне й з\u2019явиться знову.',
  updNotesTitle: 'ЩО НОВОГО',
  updExeOld: 'Програма (exe) має версію {a}, а файли - {b}. Один раз запусти Build.bat або онови кнопкою ОНОВИТИ (вона збирає exe сама). Доти деякі нові можливості можуть не зберігатися.',
  updErrOffline: 'Немає зв\u2019язку з GitHub. Перевір інтернет.', updErrRate: 'GitHub тимчасово обмежив запити. Спробуй пізніше.',
  updErrNone: 'На GitHub ще немає жодного релізу.', updErrOldExe: 'Файл програми старий і не знає про оновлення. Один раз запусти Build.bat, щоб зібрати його заново.',
  updErrGeneric: 'Не вдалося перевірити оновлення:', updErrDownload: 'Не вдалося завантажити файл. Перевір інтернет або натисни СКАЧАТИ.',
  updErrPackage: 'Завантажений архів - не Windows-версія (усередині немає YamatoHost.cs і папки app). Скачай його вручну зі сторінки релізу.',
  updErrUnpack: 'Не вдалося розпакувати архів (потрібен PowerShell).', updErrBig: 'Файл завеликий.', updErrBusy: 'Оновлення вже триває.', updErrStart: 'Не вдалося запустити оновлення.',
  updHint: 'Оновлення замінює файли в папці програми й збирає exe заново (як Build.bat). Налаштування та пресети лишаються. Якщо збірка не вдалася, повертається попередня версія. Копія старих файлів лежить у %LOCALAPPDATA%\\YamatoDesktop\\update\\backup.'
});

const UPD = {exeVer: '', warned: false, rel: null, asset: null, err: '', checking: false, checked: false, busy: false, armed: null, stage: null, fail: '', poll: null, misses: 0};

/* RELEASE & VERSION RULE:
   - Modern releases: "Release 1.2", "YD Release 1.2", "Release-1.2", "v1.2", "1.2".
   - Supports beta / pre-release suffixes: "Release 1.3-beta1" is older than "Release 1.3".
   - Legacy pre-releases (e.g. old "YD 3.73", "YD 3.78", "3.34") are Epoch 0 and never override modern Release 1.x+ (Epoch 1). */
const updPreRank = t => t === 'alpha' ? 1 : t === 'rc' ? 3 : 2;   // alpha < beta/pre < rc < final
function updVer(s) {
  const str = String(s || '').trim();
  if (!str) return null;
  // 1. Explicit modern Release format: "Release 1.2", "YD Release 1.2", "Release-1.2", "Release v1.2"
  const mRel = str.match(/release\s*[-_:]?\s*v?(\d+(?:\.\d+)*)(?:[-._]?(beta|rc|alpha|pre)\.?(\d+)*)?/i);
  if (mRel) {
    const nums = mRel[1].split('.').map(Number);
    const preType = mRel[2] ? mRel[2].toLowerCase() : null;
    const preNum = mRel[3] ? Number(mRel[3]) : (preType ? 1 : 0);
    return { epoch: 1, nums, pre: preType ? updPreRank(preType) * 1000 + Math.min(preNum, 999) : 999999 };
  }
  // 2. Standard SemVer: "v1.2", "1.2", "YD 1.2" (modern era >= 1.0, but NOT legacy 2.x/3.x)
  const mVer = str.match(/(?:^|[^a-z0-9])v?(\d+(?:\.\d+)*)(?:[-._]?(beta|rc|alpha|pre)\.?(\d+)*)?/i);
  if (mVer) {
    const nums = mVer[1].split('.').map(Number);
    const isLegacy = /YD\s*[23]\./i.test(str) || (nums[0] >= 2 && nums[0] <= 3 && !/release/i.test(str));
    if (isLegacy) {
      return { epoch: 0, nums, pre: 0 };
    }
    const preType = mVer[2] ? mVer[2].toLowerCase() : null;
    const preNum = mVer[3] ? Number(mVer[3]) : (preType ? 1 : 0);
    return { epoch: 1, nums, pre: preType ? updPreRank(preType) * 1000 + Math.min(preNum, 999) : 999999 };
  }
  return null;
}
function updCmp(a, b) {      // 1 = a is newer, -1 = older, 0 = same
  const x = updVer(a), y = updVer(b);
  if (!x && !y) return 0;
  if (!x) return -1;
  if (!y) return 1;
  if (x.epoch !== y.epoch) return x.epoch > y.epoch ? 1 : -1;
  const n = Math.max(x.nums.length, y.nums.length);
  for (let i = 0; i < n; i++) {
    const p = x.nums[i] || 0, q = y.nums[i] || 0;
    if (p !== q) return p > q ? 1 : -1;
  }
  if (x.pre !== y.pre) return x.pre > y.pre ? 1 : -1;
  return 0;
}
/* which file of the release to install: a .zip asset (the one with "windows" in its name first), otherwise GitHub's source archive */
function updPickAsset(rel) {
  const list = (rel && Array.isArray(rel.assets) ? rel.assets : []).filter(a => a && typeof a.name === 'string' && /\.zip$/i.test(a.name) && typeof a.browser_download_url === 'string');
  const lin = /linux/i.test(navigator.userAgent || '');   // the Linux edition takes the archive made for it (or the common one with a linux folder inside)
  const score = a => (lin ? (/linux/i.test(a.name) ? 3 : /windows/i.test(a.name) ? -2 : 0) : (/windows/i.test(a.name) ? 2 : 0)) - (/wallpaper.?engine|lively/i.test(a.name) ? 3 : 0);
  list.sort((a, b) => score(b) - score(a));
  if (list.length) return {url: list[0].browser_download_url, name: list[0].name, size: Number(list[0].size) || 0, source: false};
  if (rel && typeof rel.zipball_url === 'string') return {url: rel.zipball_url, name: 'source.zip', size: 0, source: true};
  return null;
}
const updTag = () => { const r = UPD.rel; if (!r) return ''; return updVer(r.name) ? r.name : updVer(r.tag_name) ? r.tag_name : (r.name || r.tag_name || ''); };   // the release TITLE counts first
const updIsNew = () => !!UPD.rel && updCmp(updTag(), UPD_VER) > 0;
const updHdr = () => ({'X-YD': '1'});

function updErrText(code) {
  const c = String(code || '');
  if (c === 'offline') return t('updErrOffline');
  if (c === 'rate-limit') return t('updErrRate');
  if (c === 'no-release') return t('updErrNone');
  if (c === 'old-exe') return t('updErrOldExe');
  if (c === 'download-failed') return t('updErrDownload');
  if (c === 'bad-package') return t('updErrPackage');
  if (c === 'unpack-failed') return t('updErrUnpack');
  if (c === 'too-big') return t('updErrBig');
  if (c === 'busy') return t('updErrBusy');
  if (c === 'start') return t('updErrStart');
  return t('updErrGeneric') + ' ' + c;
}

function updRender() {
  const st = $('updStatus'); if (!st) return;
  const isNew = updIsNew(), tag = updTag();
  $('updCur').textContent = UPD_VER;
  const badge = $('updBadge'); badge.textContent = t('updBadge'); badge.classList.toggle('on', isNew);
  $('updAutoToggle').classList.toggle('on', state.update.auto); $('updAutoToggle').setAttribute('aria-checked', String(state.update.auto));

  let text = '', err = false;
  const stg = UPD.stage && UPD.busy ? UPD.stage.stage : '';
  if (UPD.busy) {
    text = stg === 'applying' ? t('updStApply') : stg === 'unpacking' ? t('updStUnpack') : t('updStDown') + (UPD.stage && UPD.stage.pct ? ' ' + UPD.stage.pct + '%' : '');
  } else if (UPD.fail) { text = updErrText(UPD.fail); err = true; }
  else if (UPD.checking) text = t('updStChecking');
  else if (UPD.err) { text = updErrText(UPD.err); err = true; }
  else if (!UPD.rel) text = t('updStIdle');
  else if (isNew) text = t('updStNew') + ' ' + tag + (UPD.asset && UPD.asset.source ? '\n' + t('updStSource') : UPD.asset ? '\n' + t('updStFiles') + ' ' + UPD.asset.name : '');
  else if (updCmp(tag, UPD_VER) === 0) text = t('updStLatest') + ' (' + tag + ')';
  else text = t('updStAhead') + ' ' + tag;
  const exeOld = !!UPD.exeVer && updCmp(UPD.exeVer, UPD_VER) !== 0;   // 3.78: the exe (host) and the page files are different versions
  if (exeOld && !UPD.busy) { text += '\n' + t('updExeOld').replace('{a}', UPD.exeVer).replace('{b}', UPD_VER); err = true; }
  st.textContent = text; st.style.whiteSpace = 'pre-line'; st.classList.toggle('err', err);

  const notes = $('updNotes'), body = isNew && UPD.rel && typeof UPD.rel.body === 'string' ? UPD.rel.body.trim().slice(0, 900) : '';
  notes.textContent = body; notes.classList.toggle('on', !!body && !UPD.busy);

  const bar = $('updBar'); bar.classList.toggle('on', UPD.busy);
  $('updBarFill').style.width = (UPD.busy && UPD.stage ? (stg === 'downloading' ? UPD.stage.pct : 100) : 0) + '%';

  const ib = $('updInstall'), db = $('updDownload');
  ib.textContent = UPD.armed ? t('updInstallConfirm') : (isNew ? t('updInstallTo') + ' ' + tag : t('updInstallBtn'));
  ib.classList.toggle('armed', !!UPD.armed);
  ib.disabled = !(isNew && UPD.asset) || UPD.busy;
  db.textContent = t('updDownloadBtn'); db.disabled = !(isNew && (UPD.asset || (UPD.rel && UPD.rel.html_url))) || UPD.busy;
  $('updCheck').disabled = UPD.checking || UPD.busy;
}

function updCheck(manual) {
  if (UPD.checking || UPD.busy) return Promise.resolve();
  UPD.checking = true; UPD.fail = ''; updRender();
  return fetch('/__update/check?force=' + (manual ? 1 : 0) + '&notify=' + (manual ? 0 : 1), {headers: updHdr(), cache: 'no-store'})
    .then(r => r.ok ? r.json() : Promise.reject(r.status === 404 ? 'old-exe' : 'http ' + r.status))
    .then(j => {
      if (j && typeof j.current === 'string') { UPD.exeVer = j.current; if (updCmp(UPD.exeVer, UPD_VER) !== 0 && !UPD.warned) { UPD.warned = true; try { toast(t('updExeOld').replace('{a}', UPD.exeVer).replace('{b}', UPD_VER)); } catch (_) {} } }   // 3.78
      if (j && j.ok && j.release && typeof j.release === 'object') { UPD.rel = j.release; UPD.asset = updPickAsset(j.release); UPD.err = ''; }
      else { UPD.rel = null; UPD.asset = null; UPD.err = (j && j.error) || 'offline'; }
    })
    .catch(e => { UPD.rel = null; UPD.asset = null; UPD.err = typeof e === 'string' ? e : 'offline'; })
    .then(() => { UPD.checking = false; UPD.checked = true; updRender(); });
}

function updOpen(url) {
  if (!url) return;
  fetch('/__update/open', {method: 'POST', headers: updHdr(), body: JSON.stringify({url})}).catch(() => {});
}

function updFail(code) { UPD.busy = false; UPD.fail = code; clearTimeout(UPD.poll); updRender(); }
function updPoll() {
  clearTimeout(UPD.poll);
  fetch('/__update/status', {headers: updHdr(), cache: 'no-store'}).then(r => r.json()).then(s => {
    UPD.misses = 0; UPD.stage = s;
    if (s.stage === 'error') { updFail(s.msg || 'start'); return; }
    updRender();
    UPD.poll = setTimeout(updPoll, 400);
  }).catch(() => {
    // while "installing" the program quits on purpose, so a silent host is normal there
    if (UPD.stage && UPD.stage.stage === 'applying') return;
    if (++UPD.misses > 6) { updFail('offline'); return; }
    UPD.poll = setTimeout(updPoll, 800);
  });
}
function updInstall() {
  if (UPD.busy || !updIsNew() || !UPD.asset) return;
  if (!UPD.armed) { UPD.armed = setTimeout(() => { UPD.armed = null; updRender(); }, 4000); updRender(); return; }   // first press arms, second really installs
  clearTimeout(UPD.armed); UPD.armed = null;
  UPD.busy = true; UPD.fail = ''; UPD.misses = 0; UPD.stage = {stage: 'downloading', pct: 0, msg: ''}; updRender();
  Promise.resolve().then(() => hostFlush()).catch(() => {})
    .then(() => fetch('/__update/install', {method: 'POST', headers: updHdr(), body: JSON.stringify({url: UPD.asset.url, tag: updTag()})}))
    .then(r => { if (!r.ok) throw new Error(r.status === 409 ? 'busy' : 'start'); updPoll(); })
    .catch(e => updFail(e && e.message === 'busy' ? 'busy' : 'start'));
}

(function updInit() {
  if (!HOST) return;
  if (SECONDARY) return;                  // extra monitors only mirror the wallpaper
  if (!$('updInstall')) return;
  $('updInstall').onclick = updInstall;
  $('updDownload').onclick = () => { if (updIsNew()) updOpen(UPD.asset && !UPD.asset.source ? UPD.asset.url : (UPD.rel && UPD.rel.html_url) || UPD_RELEASES); };
  $('updCheck').onclick = () => updCheck(true);
  $('updPage').onclick = () => updOpen(UPD_RELEASES);
  $('updAutoToggle').onclick = () => { state.update.auto = !state.update.auto; save(); updRender(); if (state.update.auto && !UPD.checked) updCheck(false); };

  new MutationObserver(() => { if ($('editorOverlay').classList.contains('open')) { updRender(); if (!UPD.checked && state.update.auto) updCheck(false); } })
    .observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});

  const updOrigTranslate = applyTranslations;   // language switch: redraw the texts of the card too
  applyTranslations = function () { updOrigTranslate(); updRender(); };   // eslint-disable-line no-global-assign
  applyTranslations();                           // the texts of this file were added after the first translation pass
  setTimeout(() => { if (state.update.auto) updCheck(false); }, 10000);                       // first automatic check a few seconds after start
  setInterval(() => { if (state.update.auto && !UPD.busy) updCheck(false); }, UPD_EVERY_MS);
})();
