'use strict';
/* ============================================================
   weather.js — YD Release 1.3 Weather Widget
   • Місце: пошук міста (Open-Meteo geocoding) або авто за IP (ipapi.co, запасний ipwho.is) — IP часто промахується, тому місто можна задати вручну
   • Прогноз погоди через Open-Meteo (без API-ключа)
   • WMO weather-коди → SVG-іконки (тема via var(--accent))
   • Вигляд, розмір, дизайн і замок — як в інших віджетів (style.css, wresize.js)
   • Встановлюється / видаляється через Edit → WIDGETS; запити в інтернет лише коли віджет встановлено
   • Стан: state.weather, схований: state.hidden.weather
   ============================================================ */

/* ---------- i18n ---------- */
Object.assign(i18n.EN, {
  elWeather: 'Weather widget',
  wtTitle: '// WEATHER',
  wtInstallBtn: 'INSTALL WEATHER',
  wtUninstallBtn: 'UNINSTALL WIDGET',
  wtInstalled: 'INSTALLED',
  wtNotInstalled: 'NOT INSTALLED',
  wtAddSub: 'Current weather and a 5-day forecast. Pick your city (or let it guess by IP).',
  wtLoading: 'Fetching weather…',
  wtError: 'Could not load weather. Check your internet connection.',
  wtUnitC: '°C',
  wtUnitF: '°F',
  wtHumidity: 'Humidity',
  wtWind: 'Wind',
  wtFeelsLike: 'Feels like',
  wtToday: 'Today',
  wtTodayShort: 'Today',
  wtCity: 'Location',
  wtCityHint: 'Type a city and press Enter. The guess by IP is often wrong (it shows your provider\u2019s city).',
  wtSearchPh: 'City (e.g. Chernivtsi)',
  wtSearchBtn: 'FIND',
  wtSearching: 'Searching…',
  wtNoResults: 'Nothing found. Try another spelling.',
  wtSearchErr: 'Search failed. Check your internet connection.',
  wtNow: 'Now:',
  wtNowAuto: 'by IP',
  wtLatLon: 'Manual coordinates (leave blank for auto)',
  wtLat: 'Latitude',
  wtLon: 'Longitude',
  wtApply: 'APPLY',
  wtReset: 'RESET TO AUTO',
  wtMsgInstalled: 'Weather installed',
  wtMsgUninstalled: 'Weather uninstalled',
  wtLookT: 'Look of the widget', wtCompact: 'Compact look', wtCompactS: 'Smaller type and tighter spacing. The tile size is changed with the usual size buttons.',
  wtDaysN: 'Forecast days', wtShowFeels: 'Show "feels like"', wtShowHum: 'Show humidity', wtShowWind: 'Show wind',
  wtLayT: 'Layout of the components', wtLayS: 'Arrows change the order, the switch shows or hides. Reset puts everything back.',
  wtP_now: 'Icon and temperature', wtP_line: 'Description and city', wtP_det: 'Details', wtP_fc: 'Forecast', wtLookReset: 'RESET WEATHER LOOK'
});
Object.assign(i18n.UA, {
  elWeather: 'Погода',
  wtTitle: '// ПОГОДА',
  wtInstallBtn: 'ВСТАНОВИТИ ПОГОДУ',
  wtUninstallBtn: 'ДЕІНСТАЛЮВАТИ ВІДЖЕТ',
  wtInstalled: 'ВСТАНОВЛЕНО',
  wtNotInstalled: 'НЕ ВСТАНОВЛЕНО',
  wtAddSub: 'Поточна погода й прогноз на 5 днів. Обери своє місто (або дозволь вгадати за IP).',
  wtLoading: 'Завантажую погоду…',
  wtError: 'Не вдалося завантажити погоду. Перевір підключення до інтернету.',
  wtUnitC: '°C',
  wtUnitF: '°F',
  wtHumidity: 'Вологість',
  wtWind: 'Вітер',
  wtFeelsLike: 'Відчув.',
  wtToday: 'Сьогодні',
  wtTodayShort: 'Сьог.',
  wtCity: 'Місцезнаходження',
  wtCityHint: 'Впиши місто й натисни Enter. Визначення за IP часто помиляється (показує місто провайдера).',
  wtSearchPh: 'Місто (напр. Чернівці)',
  wtSearchBtn: 'ЗНАЙТИ',
  wtSearching: 'Шукаю…',
  wtNoResults: 'Нічого не знайдено. Спробуй інше написання.',
  wtSearchErr: 'Пошук не вдався. Перевір підключення до інтернету.',
  wtNow: 'Зараз:',
  wtNowAuto: 'за IP',
  wtLatLon: 'Координати вручну (залиш порожнім = авто)',
  wtLat: 'Широта',
  wtLon: 'Довгота',
  wtApply: 'ЗАСТОСУВАТИ',
  wtReset: 'СКИНУТИ НА АВТО',
  wtMsgInstalled: 'Погода встановлена',
  wtMsgUninstalled: 'Погода деінстальована',
  wtLookT: 'Вигляд віджета', wtCompact: 'Компактний вигляд', wtCompactS: 'Дрібніший шрифт і менші відступи. Розмір плитки міняється звичайними кнопками розміру.',
  wtDaysN: 'Днів прогнозу', wtShowFeels: 'Показувати «відчувається»', wtShowHum: 'Показувати вологість', wtShowWind: 'Показувати вітер',
  wtLayT: 'Розташування компонентів', wtLayS: 'Стрілками міняй порядок, перемикачем показуй чи ховай. «Скинути» повертає все як було.',
  wtP_now: 'Іконка й температура', wtP_line: 'Опис і місто', wtP_det: 'Деталі', wtP_fc: 'Прогноз', wtLookReset: 'СКИНУТИ ВИГЛЯД ПОГОДИ'
});
Object.assign(i18n.EN, {wtDays: ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat']});
Object.assign(i18n.UA, {wtDays: ['Нд', 'Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб']});
const wt = k => {
  const v = (typeof state !== 'undefined' && state.uiLang === 'UA') ? i18n.UA[k] : i18n.EN[k];
  return v !== undefined ? v : k;
};

/* ---------- state sanitize (called from script.js sanitize()) ---------- */
function sanitizeWeather(s) {
  const w = (s.weather && typeof s.weather === 'object') ? s.weather : {};
  const city = (typeof w.city === 'string') ? w.city.slice(0, 80) : '';
  s.weather = {
    lat:  (typeof w.lat  === 'number' && isFinite(w.lat)  && Math.abs(w.lat)  <= 90)  ? w.lat  : null,
    lon:  (typeof w.lon  === 'number' && isFinite(w.lon)  && Math.abs(w.lon)  <= 180) ? w.lon  : null,
    city: city,
    unit: (w.unit === 'F') ? 'F' : 'C',
    /* auto = the place came from the IP guess (it is checked again at every start); a typed / searched place is never replaced.
       Older saves have no flag: a stored city name means it was the IP guess (a hand-typed place had no name). */
    ok: w.ok ? 1 : 0,   // the user said yes on the weather tile (sq2.js): only then the place may be guessed by IP
    auto: (typeof w.auto === 'boolean') ? w.auto : (city !== '' || w.lat == null),
    /* part 32: look of the tile. cmp = compact, nd = forecast days 1..5, fl / hu / wi = feels like / humidity / wind, o = order of the parts, h = hidden parts */
    cmp: w.cmp === true,
    nd: Number.isFinite(w.nd) ? Math.min(5, Math.max(1, Math.round(w.nd))) : 5,
    fl: w.fl !== false, hu: w.hu !== false, wi: w.wi !== false,
    o: (() => { const P = ['now', 'line', 'det', 'fc'], o = []; (Array.isArray(w.o) ? w.o : []).forEach(x => { if (P.includes(x) && !o.includes(x)) o.push(x); }); P.forEach(x => { if (!o.includes(x)) o.push(x); }); return o; })(),
    h: (Array.isArray(w.h) ? w.h : []).filter((x, i, a) => ['now', 'line', 'det', 'fc'].includes(x) && a.indexOf(x) === i)
  };
  if (s.hidden && typeof s.hidden.weather !== 'boolean') s.hidden.weather = true;
  if (s.offsets && !s.offsets.weather) s.offsets.weather = [0, 0];
}
/* 1.3 part 16: script.js is loaded first and cannot call this at start, so the saved weather block is cleaned here (same function, safe to run twice) */
try { if (typeof state !== 'undefined' && state) sanitizeWeather(state); } catch (_) {}

/* ============================================================
   Main IIFE
   ============================================================ */
(function () {
  const $ = id => document.getElementById(id);
  const W = $('weatherWidget');
  const SEC = typeof SECONDARY !== 'undefined' && SECONDARY;

  sanitizeWeather(state);

  if (!W) return;
  /* Stage 1: an extra monitor shows no big weather widget, but it keeps the data: the SQUARE weather (sq2.js) there was empty for ever ("Loading…").
     It only asks for the forecast of the place the primary page saved (no IP guess, never saves) */
  if (SEC) W.style.display = 'none';

  /* ---- WMO weather-code → SVG icon paths ---- */
  const WMO_ICONS = {
    /* clear */
    0:  '<circle cx="12" cy="12" r="5"/><line x1="12" y1="2" x2="12" y2="4"/><line x1="12" y1="20" x2="12" y2="22"/><line x1="4.22" y1="4.22" x2="5.64" y2="5.64"/><line x1="18.36" y1="18.36" x2="19.78" y2="19.78"/><line x1="2" y1="12" x2="4" y2="12"/><line x1="20" y1="12" x2="22" y2="12"/><line x1="4.22" y1="19.78" x2="5.64" y2="18.36"/><line x1="18.36" y1="5.64" x2="19.78" y2="4.22"/>',
    /* mainly clear / partly cloudy */
    1:  '<circle cx="9" cy="13" r="4"/><path d="M9 9a4 4 0 0 1 7.3-2.2A3.5 3.5 0 0 1 19.5 10.5h-1A3.5 3.5 0 0 1 15 14h-6"/>',
    2:  '<circle cx="9" cy="13" r="4"/><path d="M9 9a4 4 0 0 1 7.3-2.2A3.5 3.5 0 0 1 19.5 10.5h-1A3.5 3.5 0 0 1 15 14h-6"/>',
    /* overcast */
    3:  '<path d="M6 17a4 4 0 0 1 0-8 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11.5 3.5 3.5 0 0 1 17 15H6"/>',
    /* fog */
    45: '<path d="M3 10h18M3 14h18M3 18h18"/>',
    48: '<path d="M3 10h18M3 14h18M3 18h18"/>',
    /* drizzle */
    51: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><line x1="8" y1="19" x2="8" y2="21"/><line x1="12" y1="19" x2="12" y2="21"/><line x1="16" y1="19" x2="16" y2="21"/>',
    53: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><line x1="8" y1="19" x2="8" y2="21"/><line x1="12" y1="19" x2="12" y2="21"/><line x1="16" y1="19" x2="16" y2="21"/>',
    55: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><line x1="8" y1="19" x2="8" y2="21"/><line x1="12" y1="19" x2="12" y2="21"/><line x1="16" y1="19" x2="16" y2="21"/>',
    /* rain */
    61: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><line x1="7" y1="19" x2="5" y2="22"/><line x1="12" y1="19" x2="10" y2="22"/><line x1="17" y1="19" x2="15" y2="22"/>',
    63: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><line x1="7" y1="19" x2="5" y2="22"/><line x1="12" y1="19" x2="10" y2="22"/><line x1="17" y1="19" x2="15" y2="22"/>',
    65: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><line x1="7" y1="19" x2="5" y2="22"/><line x1="12" y1="19" x2="10" y2="22"/><line x1="17" y1="19" x2="15" y2="22"/>',
    /* snow */
    71: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><circle cx="8" cy="20" r="1" fill="currentColor" stroke="none"/><circle cx="12" cy="20" r="1" fill="currentColor" stroke="none"/><circle cx="16" cy="20" r="1" fill="currentColor" stroke="none"/>',
    73: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><circle cx="8" cy="20" r="1" fill="currentColor" stroke="none"/><circle cx="12" cy="20" r="1" fill="currentColor" stroke="none"/><circle cx="16" cy="20" r="1" fill="currentColor" stroke="none"/>',
    75: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><circle cx="8" cy="20" r="1" fill="currentColor" stroke="none"/><circle cx="12" cy="20" r="1" fill="currentColor" stroke="none"/><circle cx="16" cy="20" r="1" fill="currentColor" stroke="none"/>',
    /* thunderstorm */
    95: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><polyline points="13 18 10 22 14 22 11 26"/>',
    96: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><polyline points="13 18 10 22 14 22 11 26"/>',
    99: '<path d="M6 16a4 4 0 0 1 0-7.5 5 5 0 0 1 9.9-1A3.5 3.5 0 0 1 20.5 11 3.5 3.5 0 0 1 17 14.5H6"/><polyline points="13 18 10 22 14 22 11 26"/>'
  };
  const WMO_DESCS_EN = {
    0:'Clear sky',1:'Mainly clear',2:'Partly cloudy',3:'Overcast',
    45:'Fog',48:'Icing fog',51:'Light drizzle',53:'Drizzle',55:'Heavy drizzle',
    61:'Light rain',63:'Rain',65:'Heavy rain',71:'Light snow',73:'Snow',75:'Heavy snow',
    77:'Snow grains',80:'Rain showers',81:'Rain showers',82:'Heavy showers',
    85:'Snow showers',86:'Heavy snow showers',95:'Thunderstorm',96:'Thunderstorm+hail',99:'Thunderstorm+hail'
  };
  const WMO_DESCS_UA = {
    0:'Ясно',1:'Переважно ясно',2:'Хмарно частково',3:'Похмуро',
    45:'Туман',48:'Туман з ожеледдю',51:'Легка мряка',53:'Мряка',55:'Сильна мряка',
    61:'Невеликий дощ',63:'Дощ',65:'Сильний дощ',71:'Невеликий сніг',73:'Сніг',75:'Сильний сніг',
    77:'Снігова крупа',80:'Дощові зливи',81:'Зливи',82:'Сильні зливи',
    85:'Снігові зливи',86:'Сильні снігові зливи',95:'Гроза',96:'Гроза з градом',99:'Гроза з градом'
  };

  const wmoIcon = code => {
    /* find the closest defined code */
    const paths = WMO_ICONS[code] || WMO_ICONS[Math.floor(code / 10) * 10] || WMO_ICONS[3];
    return `<svg viewBox="0 0 24 24" aria-hidden="true">${paths}</svg>`;
  };
  const wmoDesc = code => {
    const ua = typeof state !== 'undefined' && state.uiLang === 'UA';
    const map = ua ? WMO_DESCS_UA : WMO_DESCS_EN;
    return map[code] || map[Math.floor(code / 10) * 10] || (ua ? 'Невідомо' : 'Unknown');
  };

  /* ---- temperature conversion ---- */
  const toDisp = c => (state.weather.unit === 'F') ? Math.round(c * 9 / 5 + 32) : Math.round(c);
  const unitLabel = () => (state.weather.unit === 'F') ? '°F' : '°C';
  const esc = v => String(v).replace(/[&<>"']/g, ch => ({'&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'}[ch]));   // city names come from the internet
  const installed = () => !(state.hidden && state.hidden.weather) || !(state.hidden && state.hidden.wxsq);   // 2.0: the square weather (sq2.js) uses the same data

  /* the square tile is in the ready desktops, so it may stand there without being asked for: online only after a click on it, with the big weather installed, or with a place already chosen */
  const allowed = () => !!state.weather.ok || !(state.hidden && state.hidden.weather) || state.weather.lat !== null;

  /* ---- state cache ---- */
  let _data = null;       // last successful API response {current, daily, city}
  let _fetchT = 0;        // epoch ms of last fetch
  let _req = 0;           // number of the newest forecast request (an older answer never overwrites a newer one)
  let _located = false;   // the IP guess was already made in this run
  const FETCH_INTERVAL = 30 * 60 * 1000;   // 30 min

  /* ---- build skeleton DOM (called once) ---- */
  function buildSkeleton() {
    W.innerHTML = `
      <div class="wt-head">
        <span id="wtTitle">${wt('wtTitle')}</span>
        <button class="wt-unit-btn panel-code" id="wtUnitBtn" type="button" title="°C / °F">${unitLabel()}</button>
      </div>
      <div id="wtBody" class="wt-body"></div>`;
    const btn = $('wtUnitBtn');
    if (btn) btn.onclick = () => {
      state.weather.unit = (state.weather.unit === 'F') ? 'C' : 'F';
      try { save(); } catch (_) {}
      render();
    };
  }

  /* ---- render body from _data ---- */
  function render() {
    const body = $('wtBody');
    if (!body) return;

    const ttl = $('wtTitle'); if (ttl && ttl.textContent !== wt('wtTitle')) ttl.textContent = wt('wtTitle');
    const btn = $('wtUnitBtn');
    if (btn) btn.textContent = unitLabel();

    if (!_data) {
      body.innerHTML = `<div class="wt-msg" id="wtMsg">${wt('wtLoading')}</div>`;
      return;
    }
    if (_data.error) {
      body.innerHTML = `<div class="wt-msg error" id="wtMsg">${wt('wtError')}</div>`;
      return;
    }

    const c = _data.current;
    const days = _data.daily;
    const dayNames = wt('wtDays');

    const WS = state.weather;
    W.classList.toggle('wt-cmp', !!WS.cmp);
    const nowHtml = `
      <div class="wt-now">
        <div class="wt-icon">${wmoIcon(c.weather_code)}</div>
        <div class="wt-temp">${toDisp(c.temperature_2m)}<sup>${unitLabel()}</sup></div>
      </div>`;
    const lineHtml = `
      <div class="wt-line">
        <span class="wt-desc">${wmoDesc(c.weather_code)}</span>
        <span class="wt-city">${esc(_data.city || '')}</span>
      </div>`;

    const feels = Number.isFinite(c.apparent_temperature) ? toDisp(c.apparent_temperature) + '°' : '–';
    const dets = [];
    if (WS.fl) dets.push(`<div class="wt-detail"><span class="wt-detail-lbl">${wt('wtFeelsLike')}</span><span class="wt-detail-val">${feels}</span></div>`);
    if (WS.hu) dets.push(`<div class="wt-detail"><span class="wt-detail-lbl">${wt('wtHumidity')}</span><span class="wt-detail-val">${Math.round(c.relative_humidity_2m)}%</span></div>`);
    if (WS.wi) dets.push(`<div class="wt-detail"><span class="wt-detail-lbl">${wt('wtWind')}</span><span class="wt-detail-val">${Math.round(c.wind_speed_10m)}<small> km/h</small></span></div>`);
    const detHtml = dets.length ? `<div class="wt-details" style="grid-template-columns:repeat(${dets.length},minmax(0,1fr))">${dets.join('')}</div>` : '';

    /* forecast strip (up to 5 days) */
    const fcDays = (days && days.time) ? days.time.slice(0, WS.nd) : [];
    const fcHtml = fcDays.length ? `
      <div class="wt-forecast" style="grid-template-columns:repeat(${fcDays.length},minmax(0,1fr))">
        ${fcDays.map((dateStr, i) => {
          const d = new Date(dateStr + 'T12:00:00');
          const name = (i === 0) ? wt('wtTodayShort') : dayNames[d.getDay()];
          const hi = toDisp(days.temperature_2m_max[i]);
          const lo = toDisp(days.temperature_2m_min[i]);
          const code = days.weather_code[i];
          return `<div class="wt-day">
            <span class="wt-day-name">${name}</span>
            <span class="wt-day-icon">${wmoIcon(code)}</span>
            <span class="wt-day-hi">${hi}°</span>
            <span class="wt-day-lo">${lo}°</span>
          </div>`;
        }).join('')}
      </div>` : '';

    const parts = {now: nowHtml, line: lineHtml, det: detHtml, fc: fcHtml};
    body.innerHTML = WS.o.filter(k => !WS.h.includes(k)).map(k => parts[k]).join('');
  }

  /* ---- fetch weather from Open-Meteo ---- */
  function fetchWeather(lat, lon, city) {
    const my = ++_req;
    const url = `https://api.open-meteo.com/v1/forecast?latitude=${lat}&longitude=${lon}&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m&hourly=temperature_2m,weather_code,precipitation_probability&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset&timezone=auto&forecast_days=7`;
    fetch(url, {cache: 'no-store'})
      .then(r => r.ok ? r.json() : Promise.reject(new Error('api')))
      .then(j => {
        if (my !== _req) return;
        _data = {current: j.current, daily: j.daily, hourly: j.hourly, city};
        _fetchT = Date.now();
        render(); if (window.sqTick) sqTick();
      })
      .catch(() => {
        if (my !== _req) return;
        if (!_data) { _data = {error: true}; render(); }
      });
  }

  /* ---- guess the place by IP (a rough guess: it is often the provider's city, so a searched place always wins) ---- */
  const IP_SOURCES = [
    ['https://ipapi.co/json/', j => [j.latitude, j.longitude, j.city || j.country_name]],
    ['https://ipwho.is/', j => j.success === false ? [NaN, NaN, ''] : [j.latitude, j.longitude, j.city || j.country]]
  ];
  function autoLocate(i) {
    i = i || 0;
    const w = state.weather;
    if (i >= IP_SOURCES.length) {   // no source answered: keep the stored place if there is one
      if (w.lat !== null && w.lon !== null) { if (!_data) fetchWeather(w.lat, w.lon, w.city); }
      else { _data = {error: true}; render(); }
      return;
    }
    const [url, pick] = IP_SOURCES[i];
    fetch(url, {cache: 'no-store'})
      .then(r => r.ok ? r.json() : Promise.reject(new Error('geo')))
      .then(j => {
        const g = pick(j), lat = parseFloat(g[0]), lon = parseFloat(g[1]);
        if (!isFinite(lat) || !isFinite(lon)) throw new Error('bad coords');
        if (!w.auto) return;   // a place was chosen while we were asking: it stays
        const city = String(g[2] || '').slice(0, 80);
        if (w.lat === lat && w.lon === lon && w.city === city) return;   // same as stored: the forecast is already on its way
        w.lat = lat; w.lon = lon; w.city = city;
        try { save(); } catch (_) {}
        fetchWeather(lat, lon, city);
      })
      .catch(() => autoLocate(i + 1));
  }

  /* ---- main kick (no network at all while the widget is not installed) ---- */
  function loadWeather(force) {
    if (!installed() || !allowed()) return;
    const w = state.weather, now = Date.now();
    if (!force && _data && !_data.error && now - _fetchT < FETCH_INTERVAL) return;   // still fresh
    if (SEC) { if (w.lat !== null && w.lon !== null && (!_data || _data.error || now - _fetchT > 60000)) fetchWeather(w.lat, w.lon, w.city); return; }
    if (w.auto && !_located) {   // once per run: check the IP guess again (VPN, new network); the stored place shows meanwhile
      _located = true;
      if (w.lat !== null && w.lon !== null) fetchWeather(w.lat, w.lon, w.city);
      autoLocate();
      return;
    }
    if (w.lat !== null && w.lon !== null) fetchWeather(w.lat, w.lon, w.city);
    else autoLocate();
  }

  /* ---- init ---- */
  buildSkeleton();
  render();
  loadWeather();

  /* refresh every 30 min */
  setInterval(loadWeather, FETCH_INTERVAL);
  /* also refresh after waking from sleep / coming back online */
  document.addEventListener('visibilitychange', () => {
    if (!document.hidden) loadWeather();
  });

  /* ---- public API (editor calls these) ---- */
  window.wtInstall = function () {
    state.hidden.weather = false;
    try { save(); } catch (_) {}
    applyVisibility();
    loadWeather(true);
    try { if (typeof ydNote === 'function') ydNote(wt('wtMsgInstalled')); } catch (_) {}
  };
  window.wtUninstall = function () {
    state.hidden.weather = true;
    try { save(); } catch (_) {}
    applyVisibility();
    try { if (typeof ydNote === 'function') ydNote(wt('wtMsgUninstalled')); } catch (_) {}
  };
  function applyVisibility() {
    const hidden = state.hidden && state.hidden.weather;
    W.classList.toggle('hidden-element', !!hidden);
    if (window.ydDesk && ydDesk.refresh) try { ydDesk.refresh(); } catch (_) {}   // new hot zones for the mouse
  }
  applyVisibility();

  /* re-render on language change */
  const _origApply = window.applyTranslations;
  window.applyTranslations = function () {
    try { if (typeof _origApply === 'function') _origApply.apply(this, arguments); } catch (_) {}
    render();
  };

  /* expose for the widgets2 editor panel */
  window.wtState = () => state.weather;
  window.wtRender = render;
  /* 2.0: for the square weather (sq2.js) */
  window.wtData = () => _data; window.wtIcon = wmoIcon; window.wtDesc = wmoDesc; window.wtTemp = toDisp; window.wtLoad = loadWeather; window.wtAllowed = allowed;
  window.wtAllow = () => { state.weather.ok = 1; try { save(); } catch (_) {} loadWeather(true); };
  /* search a city by name: resolves to [{name, region, lat, lon}] */
  window.wtSearch = q => {
    q = String(q || '').trim().slice(0, 60);
    if (q.length < 2) return Promise.resolve([]);
    const lng = (state.uiLang === 'UA') ? 'uk' : 'en';
    return fetch(`https://geocoding-api.open-meteo.com/v1/search?name=${encodeURIComponent(q)}&count=6&language=${lng}&format=json`, {cache: 'no-store'})
      .then(r => r.ok ? r.json() : Promise.reject(new Error('geo')))
      .then(j => (j.results || []).map(x => ({name: x.name, region: [x.admin1, x.country].filter(Boolean).join(', '), lat: x.latitude, lon: x.longitude}))
        .filter(x => isFinite(x.lat) && isFinite(x.lon)));
  };
  window.wtPick = r => {
    const w = state.weather;
    w.lat = r.lat; w.lon = r.lon; w.city = String(r.name || '').slice(0, 80); w.auto = false;
    _data = null; _fetchT = 0;
    try { save(); } catch (_) {}
    render();
    loadWeather(true);
  };
  window.wtSetLatLon = (lat, lon) => {
    const la = parseFloat(lat), lo = parseFloat(lon);
    if (isFinite(la) && isFinite(lo) && Math.abs(la) <= 90 && Math.abs(lo) <= 180) {
      state.weather.lat = la; state.weather.lon = lo;
      state.weather.city = ''; state.weather.auto = false;
      _data = null; _fetchT = 0;
      try { save(); } catch (_) {}
      render();
      loadWeather(true);
    }
  };
  window.wtResetAuto = () => {
    state.weather.lat = null; state.weather.lon = null; state.weather.city = ''; state.weather.auto = true; state.weather.ok = 1;
    _data = null; _fetchT = 0; _located = false;
    try { save(); } catch (_) {}
    render();
    loadWeather(true);
  };
})();
