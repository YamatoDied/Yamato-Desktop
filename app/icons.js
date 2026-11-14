/* icons.js - Release 1.4 part 19: one small set of line icons (the same look as the player widget buttons) instead of emoji in the wallpaper / music / Media Hub UI.
   ydIco(name) -> an inline <svg> string that takes the colour of the text (currentColor). Use it inside innerHTML. */
(function () {
  'use strict';
  if (typeof window === 'undefined') return;
  const F = ' fill="currentColor" stroke="none"';   // a filled shape
  const P = {
    play: '<path d="M8 5v14l11-7z"' + F + '/>',
    pause: '<path d="M6.5 5h4v14h-4zM13.5 5h4v14h-4z"' + F + '/>',
    note: '<circle cx="6.5" cy="18" r="2.5"/><circle cx="17.5" cy="16" r="2.5"/><path d="M9 18V5l11-2v13"/>',
    film: '<rect x="3" y="5" width="18" height="14" rx="2.5"/><path d="M10 9.4v5.2l4.4-2.6z"' + F + '/>',
    out: '<path d="M7 17L17 7M9 7h8v8"/>',
    x: '<path d="M6 6l12 12M18 6L6 18"/>',
    loopAll: '<path d="M4 12a6 6 0 0 1 6-6h8M15 3l3 3-3 3M20 12a6 6 0 0 1-6 6H6M9 15l-3 3 3 3"/>',
    loopOne: '<path d="M4 12a6 6 0 0 1 6-6h8M15 3l3 3-3 3M20 12a6 6 0 0 1-6 6H6M9 15l-3 3 3 3M11.3 10.4l1.4-.9v5"/>',
    link: '<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"/>',
    search: '<circle cx="11" cy="11" r="6"/><path d="M20 20l-4.5-4.5"/>',
    plus: '<path d="M12 5v14M5 12h14"/>',
    trash: '<path d="M5 7h14M10 7V4h4v3M7 7l1 13h8l1-13"/>',
    heart: '<path d="M12 20.5C6 15.6 3 12.6 3 9a4.5 4.5 0 0 1 9-1.2A4.5 4.5 0 0 1 21 9c0 3.6-3 6.6-9 11.5z"/>',
    heartFill: '<path d="M12 20.5C6 15.6 3 12.6 3 9a4.5 4.5 0 0 1 9-1.2A4.5 4.5 0 0 1 21 9c0 3.6-3 6.6-9 11.5z"' + F + '/>',
    sp: '<path d="M5 9c5-1.6 10-1.1 14 1.6M6 13c4-1.1 8-.8 11 1.3M7 17c3-.8 6-.5 8.4 1"/>',
    sc: '<path d="M7 18a4 4 0 0 1-.6-7.9A6 6 0 0 1 18 11.2 3.4 3.4 0 0 1 17.6 18z"/>',
    list: '<path d="M4 7h12M4 12h12M4 17h8"/>',
    chevron: '<path d="M7 10l5 5 5-5"/>'
  };
  window.ydIco = (name, cls) => P[name] ? '<svg class="yd-ico' + (cls ? ' ' + cls : '') + '" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + P[name] + '</svg>' : '';
  window.ydIcoNames = Object.keys(P);
})();
