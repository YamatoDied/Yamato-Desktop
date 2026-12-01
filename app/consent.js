/* consent.js - Release 1.2: FIRST-RUN NOTICE. Shown once, before anything else, on the primary monitor only.
   Short, honest rules of use. Release 1.3 part 35: the language switch is on this screen, and when the button is pressed 'yd-consent-done' starts the quick start (qs.js).
   state.consentSeen is owned entirely by this file (same pattern as state.perf: not in `defaults`). */
(function () {
  'use strict';
  if (typeof HOST === 'undefined' || SECONDARY) return;   // one notice for the whole app, shown on the primary monitor

  const lang = () => (state.uiLang === 'EN') ? 1 : 0;
  window.ydConsentText = () => [TXT.p1[lang()], TXT.p2[lang()]];   // 2.0: the new wizard (wiz2.js) shows the same full text under "Network details"

  const L = a => a[lang()];

  const TXT = {
    title: ['Перш ніж почати', 'Before you start'],
    p1: ['Yamato Desktop показує інтерактивні шпалери, віджети й панель редагування поверх робочого столу. Усі налаштування зберігаються лише на цьому комп’ютері.',
         'Yamato Desktop shows interactive wallpapers, widgets and an edit panel over the desktop. All settings are kept only on this computer.'],
    p2: ['Не збирає й нікуди не надсилає особисті файли чи паролі. Автооновлення можна вимкнути в СИСТЕМА. Єдині запити в інтернет: перевірка оновлень на GitHub і, лише якщо ввімкнеш віджет погоди, визначення міста за IP (ipapi.co), пошук міста за назвою (Open-Meteo) та прогноз. Ще один запит: якщо в системі немає adb, програма один раз завантажить Android platform-tools з dl.google.com (без жодних твоїх даних), щоб показувати заряд телефона по USB. Ще один запит (лише коли ти вставиш посилання YouTube у ВЛАСНІ ШПАЛЕРИ): програма один раз завантажить yt-dlp і ffmpeg з github.com (з перевіркою контрольної суми SHA-256), а yt-dlp візьме саме це відео з YouTube. Ще один запит (лише коли в Медіа-хабі є посилання YouTube, Spotify або SoundCloud): трек грає у віконці самого сервісу (youtube-nocookie.com, open.spotify.com, w.soundcloud.com), а назву й обкладинку програма бере один раз із youtube.com / open.spotify.com / soundcloud.com (oEmbed) і з i.ytimg.com, без жодних твоїх даних. Для треків зі ❤️ без посилання yt-dlp лише шукає відео на YouTube за назвою (нічого не завантажує). Власні віджети з МАЙСТЕРНІ ходять в інтернет лише якщо ти сам дозволив їм «net» (адреси видно в списку віджета), а помічник AI користується тим постачальником AI, якого ти налаштував.',
         'It does not collect or send out personal files or passwords. Auto-update can be turned off in SYSTEM. The only internet requests are the update check on GitHub and, only if you turn the weather widget on, city lookup by IP (ipapi.co), city search by name (Open-Meteo) and the forecast. One more request: if the system has no adb, the program downloads Android platform-tools once from dl.google.com (none of your data is sent) to show the battery level of a phone over USB. One more request (only when you paste a YouTube link in MY WALLPAPERS): the program downloads yt-dlp and ffmpeg once from github.com (checked against their SHA-256 sums) and yt-dlp fetches that one video from YouTube. One more request (only when the Media Hub holds a YouTube, Spotify or SoundCloud link): the track plays in the own frame of the service (youtube-nocookie.com, open.spotify.com, w.soundcloud.com) and the program takes the name and cover once from youtube.com / open.spotify.com / soundcloud.com (oEmbed) and from i.ytimg.com, with none of your data. For a liked track without a link yt-dlp only looks the video up on YouTube by its name (nothing is downloaded). Own widgets from the WORKSHOP go to the internet only if you allowed them "net" (the addresses are listed with the widget) and the AI helper uses the AI provider you set up.'],
    btn: ['Зрозуміло, почати', 'Got it, let’s start'],
    hello: ['Вітаю в Yamato Desktop', 'Welcome to Yamato Desktop'],
    b1: ['Живі шпалери й віджети під іконками робочого столу', 'Living wallpapers and widgets under your desktop icons'],
    b2: ['Усі налаштування лишаються на цьому комп’ютері', 'All settings stay on this computer'],
    b3: ['Без збору даних: в інтернет — лише функції, які ти сам вмикаєш', 'No data collection: only the features you turn on go online'],
    more: ['Детальніше: які запити йдуть в інтернет', 'Details: which requests go online']
  };
  const t = k => TXT[k][lang()];

  if (state.consentSeen === true) return;   // already acknowledged on a previous run (saved in state.json)
  function build() {
    if (window.ydWiz2) return;   // 2.0: the new wizard (wiz2.js) is the first-run screen now
    const style = document.createElement('style');
    style.textContent =
      '#ydConsent{position:fixed;inset:0;z-index:2147483600;display:flex;align-items:center;justify-content:center;' +
      'background:rgba(0,0,0,.72);backdrop-filter:blur(10px);font:13px/1.55 var(--font,system-ui,sans-serif);color:#eaf0f4}' +
      '#ydConsent .yc-box{width:min(560px,92vw);max-height:86vh;overflow:auto;background:#10171e;border:1px solid rgba(255,255,255,.13);' +
      'border-radius:18px;box-shadow:0 25px 80px rgba(0,0,0,.5);padding:28px 26px}' +
      '#ydConsent h2{margin:0 0 14px;font-size:16px;letter-spacing:.04em}' +
      '#ydConsent p{margin:0 0 12px;color:rgba(234,240,244,.82)}' +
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
        '<div class="yc-head"><span class="yc-logo"></span><div class="yc-lang">' +
        '<button type="button" data-lang="UA" class="' + (state.uiLang !== 'EN' ? 'on' : '') + '">UA</button>' +
        '<button type="button" data-lang="EN" class="' + (state.uiLang === 'EN' ? 'on' : '') + '">EN</button></div></div>' +
        '<h2>' + t('hello') + '</h2>' +   // 2.0 stage 4: short and friendly; the full text is one click away
        '<ul class="yc-pts"><li class="i1">' + t('b1') + '</li><li class="i2">' + t('b2') + '</li><li class="i3">' + t('b3') + '</li></ul>' +
        '<details class="yc-more"><summary>' + t('more') + '</summary><p>' + t('p1') + '</p><p>' + t('p2') + '</p></details>' +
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
