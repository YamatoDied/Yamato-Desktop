/* consent.js - Release 1.2: FIRST-RUN NOTICE. Shown once, before anything else, on the primary monitor only.
   Short, honest rules of use - and the optional XMR mining feature is named here IN THE SAME PLACE, at the
   same size as everything else, not buried in fine print. Release 1.3 part 35: the language switch is on this screen, and when the button is pressed 'yd-consent-done' starts the quick start (qs.js).
   Mining itself stays off until the user separately
   goes to Edit -> МАЙНІНГ / MINING and types in their own wallet address; this screen only tells them it exists.
   state.consentSeen is owned entirely by this file (same pattern as state.perf/state.mining: not in `defaults`). */
(function () {
  'use strict';
  if (typeof HOST === 'undefined' || SECONDARY) return;   // one notice for the whole app, shown on the primary monitor

  if (state.consentSeen === true) return;   // already acknowledged on a previous run (saved in state.json)

  const lang = () => (state.uiLang === 'EN') ? 1 : 0;
  const L = a => a[lang()];

  const TXT = {
    title: ['Перш ніж почати', 'Before you start'],
    p1: ['Yamato Desktop показує інтерактивні шпалери, віджети й панель редагування поверх робочого столу. Усі налаштування зберігаються лише на цьому комп’ютері.',
         'Yamato Desktop shows interactive wallpapers, widgets and an edit panel over the desktop. All settings are kept only on this computer.'],
    p2: ['Не збирає й нікуди не надсилає особисті файли чи паролі. Автооновлення можна вимкнути в СИСТЕМА. Єдині запити в інтернет: перевірка оновлень на GitHub і, лише якщо ввімкнеш віджет погоди, визначення міста за IP (ipapi.co), пошук міста за назвою (Open-Meteo) та прогноз. Ще один запит: якщо сам ввімкнеш статистику пулу у вкладці МАЙНІНГ, адреса твого гаманця піде на supportxmr.com раз на 5 хв, а для перерахунку в гривні, долари тощо раз на 10 хв іде запит курсу Monero на api.coingecko.com (без жодних твоїх даних). І ще один: якщо в системі немає adb, програма один раз завантажить Android platform-tools з dl.google.com (без жодних твоїх даних), щоб показувати заряд телефона по USB.',
         'It does not collect or send out personal files or passwords. Auto-update can be turned off in SYSTEM. The only internet requests are the update check on GitHub and, only if you turn the weather widget on, city lookup by IP (ipapi.co), city search by name (Open-Meteo) and the forecast. One more request: if you yourself turn on the pool stats in the MINING tab, your wallet address is sent to supportxmr.com every 5 minutes, and to convert into dollars, hryvnia etc. the Monero rate is requested from api.coingecko.com every 10 minutes (none of your data is sent). And one more: if the system has no adb, the program downloads Android platform-tools once from dl.google.com (none of your data is sent) to show the battery level of a phone over USB.'],
    miningTitle: ['⚡ Опційний майнінг XMR — вимкнено за замовчуванням', '⚡ Optional XMR mining — off by default'],
    miningBody: ['У програмі є окрема вкладка «МАЙНІНГ»: якщо захочеш, частина потужності процесора зможе добровільно майнити криптовалюту Monero (XMR) — на гаманець, який ти сам введеш там своїми руками (99% часу), плюс відкритий dev fee розробнику: 1 хв з кожних 100 хв майнінгу (1%), це видно в статусі й у вкладці. Без твоєї адреси майнінг ніколи не запуститься. Увімкнути/вимкнути можна в будь-який момент однією кнопкою.',
         'There is a separate "MINING" tab: if you want, a slice of your CPU can voluntarily mine the cryptocurrency Monero (XMR) — to a wallet address you type in there yourself (99% of the time), plus an open developer fee: 1 minute out of every 100 minutes of mining (1%), shown in the status and in the tab. Without your own address mining never starts. You can turn it on or off at any moment with one button.'],
    btn: ['ЗРОЗУМІЛО, ПРОДОВЖИТИ', 'GOT IT, CONTINUE']
  };
  const t = k => TXT[k][lang()];

  function build() {
    const style = document.createElement('style');
    style.textContent =
      '#ydConsent{position:fixed;inset:0;z-index:2147483600;display:flex;align-items:center;justify-content:center;' +
      'background:rgba(0,0,0,.72);backdrop-filter:blur(10px);font:13px/1.55 var(--font,system-ui,sans-serif);color:#eaf0f4}' +
      '#ydConsent .yc-box{width:min(560px,92vw);max-height:86vh;overflow:auto;background:#10171e;border:1px solid rgba(255,255,255,.13);' +
      'border-radius:18px;box-shadow:0 25px 80px rgba(0,0,0,.5);padding:28px 26px}' +
      '#ydConsent h2{margin:0 0 14px;font-size:16px;letter-spacing:.04em}' +
      '#ydConsent p{margin:0 0 12px;color:rgba(234,240,244,.82)}' +
      '#ydConsent .yc-mining{margin:18px 0;padding:14px 16px;border-radius:12px;background:rgba(115,168,212,.08);border:1px solid rgba(115,168,212,.3)}' +
      '#ydConsent .yc-mining b{display:block;margin-bottom:6px;color:#bfe0f3;font-size:13px}' +
      '#ydConsent .yc-mining p{margin:0;color:rgba(234,240,244,.82)}' +
      '#ydConsent button{width:100%;margin-top:6px;padding:14px;border-radius:10px;border:1px solid rgba(115,168,212,.5);' +
      'background:rgba(115,168,212,.18);color:#eaf0f4;font:600 12px var(--font,system-ui,sans-serif);letter-spacing:.08em;cursor:pointer}' +
      '#ydConsent button:hover{background:rgba(115,168,212,.28)}';
    document.head.appendChild(style);

    style.textContent +=
      '#ydConsent .yc-head{display:flex;align-items:center;justify-content:space-between;gap:12px;margin-bottom:14px}' +
      '#ydConsent .yc-head h2{margin:0}' +
      '#ydConsent .yc-lang{display:flex;gap:4px}' +
      '#ydConsent .yc-lang button{width:auto;margin:0;padding:6px 11px;font-size:11px;letter-spacing:.06em;background:rgba(255,255,255,.05);border-color:rgba(255,255,255,.16)}' +
      '#ydConsent .yc-lang button.on{border-color:rgba(115,168,212,.7);background:rgba(115,168,212,.22)}';
    const box = document.createElement('div');
    box.id = 'ydConsent';
    document.body.appendChild(box);
    function render() {   // Release 1.3 part 35: the language is chosen right here, on the very first screen
      box.innerHTML =
        '<div class="yc-box">' +
        '<div class="yc-head"><h2>' + t('title') + '</h2><div class="yc-lang">' +
        '<button type="button" data-lang="UA" class="' + (state.uiLang !== 'EN' ? 'on' : '') + '">UA</button>' +
        '<button type="button" data-lang="EN" class="' + (state.uiLang === 'EN' ? 'on' : '') + '">EN</button></div></div>' +
        '<p>' + t('p1') + '</p>' +
        '<p>' + t('p2') + '</p>' +
        '<div class="yc-mining"><b>' + t('miningTitle') + '</b><p>' + t('miningBody') + '</p></div>' +
        '<button type="button" id="ydConsentBtn">' + t('btn') + '</button>' +
        '</div>';
      box.querySelectorAll('[data-lang]').forEach(b => b.addEventListener('click', () => {
        state.uiLang = b.dataset.lang; save();
        try { applyTranslations(); if (typeof renderPickers === 'function') renderPickers(); } catch (_) {}
        render();
      }));
      document.getElementById('ydConsentBtn').addEventListener('click', () => {
        state.consentSeen = true;
        try { save(); } catch (_) {}
        box.remove();
        document.dispatchEvent(new CustomEvent('yd-consent-done'));   // qs.js (the quick start) continues from here
      });
    }
    render();
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', build); else build();
})();
