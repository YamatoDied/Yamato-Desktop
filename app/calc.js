'use strict';
/* calc.js - the CALCULATOR: only the arithmetic and the settings. The widget and its card are in wd6.js.
   state.calc = {h: [[sum, result], ...] the last sums, hs: show them, cp: copy the result on "="} */
Object.assign(i18n.EN, {elCalc: 'Calculator'});
Object.assign(i18n.UA, {elCalc: 'Калькулятор'});

/* "12,5 × (3 + 2)", "200 + 10%" (= 220, like on a phone), "2^10". NaN = not a finished sum */
function calcEval(text) {
  const s = String(text).replace(/\s/g, '').replace(/,/g, '.').replace(/×/g, '*').replace(/÷/g, '/').replace(/[−–]/g, '-').replace(/:/g, '/'); let i = 0, pct = false;
  const fail = () => { throw 0; };
  function atom() {
    pct = false; let v;
    if (s[i] === '-') { i++; return -power(); } if (s[i] === '+') { i++; return power(); }
    if (s[i] === '(') { i++; v = sum(); if (s[i] === ')') i++; else if (i < s.length) fail(); pct = false; }   // the last bracket may be missing
    else { const m = /^(\d+\.?\d*|\.\d+)/.exec(s.slice(i)); if (!m) fail(); i += m[0].length; v = +m[0]; }
    while (s[i] === '%') { i++; v /= 100; pct = true; }
    return v;
  }
  function power() { const a = atom(); if (s[i] !== '^') return a; i++; const b = power(); pct = false; return Math.pow(a, b); }
  function product() { let a = power(); while (s[i] === '*' || s[i] === '/') { const o = s[i++], b = power(); a = o === '*' ? a * b : a / b; pct = false; } return a; }
  function sum() { let a = product(); while (s[i] === '+' || s[i] === '-') { const o = s[i++]; let b = product(); if (pct) b *= a; a = o === '+' ? a + b : a - b; pct = false; } return a; }
  try { const v = s ? sum() : NaN; return i === s.length && Number.isFinite(v) ? +v.toPrecision(12) : NaN; } catch (_) { return NaN; }
}

/* the other monitors: only the calculator changed in the settings file */
window.calcLive = function (txt) {
  try {
    const o = JSON.parse(txt); if (o.hidden && typeof o.hidden.calc === 'boolean') state.hidden.calc = o.hidden.calc;
    if (o.calc) { const x = {calc: o.calc}; sanitizeCalc(x); state.calc = x.calc; }
    setOffsetStyle('calc'); if (window.ydW6) ydW6.draw('calc'); return true;
  } catch (_) { return false; }
};