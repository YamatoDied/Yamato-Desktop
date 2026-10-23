'use strict';
/* Yamato Desktop 1.1 - CALCULATOR WIDGET (calc.js).
   Installed/uninstalled via Edit -> LAYOUT -> WIDGETS.
   Clean technical look matching Yamato themes with history, operations and keyboard support. */

const CALC_SIZES = [.75, .88, 1, 1.2, 1.45], CALC_SIZE_NAMES = ['XS', 'S', 'M', 'L', 'XL'];

Object.assign(i18n.EN, {
  elCalc: 'Calculator', calcTitle: '// CALCULATOR',
  calcAddLabel: 'Calculator widget', calcAddSub: 'Show a technical calculator on the desktop',
  calcInstallBtn: 'INSTALL CALCULATOR', calcUninstallBtn: 'UNINSTALL WIDGET',
  calcInstalled: 'INSTALLED', calcNotInstalled: 'NOT INSTALLED',
  calcSizeLabel: 'Calculator size',
  calcMsgInstalled: 'Calculator installed', calcMsgUninstalled: 'Calculator uninstalled'
});

Object.assign(i18n.UA, {
  elCalc: 'Калькулятор', calcTitle: '// КАЛЬКУЛЯТОР',
  calcAddLabel: 'Віджет «Калькулятор»', calcAddSub: 'Показати технічний калькулятор на робочому столі',
  calcInstallBtn: 'ВСТАНОВИТИ КАЛЬКУЛЯТОР', calcUninstallBtn: 'ДЕІНСТАЛЮВАТИ ВІДЖЕТ',
  calcInstalled: 'ВСТАНОВЛЕНО', calcNotInstalled: 'НЕ ВСТАНОВЛЕНО',
  calcSizeLabel: 'Розмір калькулятора',
  calcMsgInstalled: 'Калькулятор встановлено', calcMsgUninstalled: 'Калькулятор деінстальовано'
});

let calcExpr = '', calcVal = '0', calcNewNum = true;

function calcSanitize(s) {
  if (!s.calc || typeof s.calc !== 'object') s.calc = {};
  if (![0, 1, 2, 3, 4].includes(s.calc.size)) s.calc.size = 2;
  if (typeof s.hidden.calc !== 'boolean') s.hidden.calc = true;
}

function calcApplyLook() {
  const w = $('calcWidget'); if (!w) return;
  const sz = (state.calc && state.calc.size !== undefined) ? state.calc.size : 2;
  w.style.setProperty('--cls', CALC_SIZES[sz] ?? 1);
}

function calcCycleSize(d) {
  if (SECONDARY) return;
  if (!state.calc) state.calc = { size: 2 };
  const v = Math.max(0, Math.min(4, state.calc.size + d));
  if (v === state.calc.size) return;
  state.calc.size = v; save(); calcApplyLook(); calcRenderEditor();
  if (typeof refreshChip === 'function') refreshChip('calc');
  if (typeof followChips === 'function') followChips(750);
}

function calcRenderDisplay() {
  const d = $('calcDisplay'), h = $('calcHist');
  if (d) d.textContent = calcVal;
  if (h) h.textContent = calcExpr || '\u00a0';
}

function calcInput(k) {
  if (SECONDARY) return;
  if (k >= '0' && k <= '9') {
    if (calcNewNum) {
      calcVal = k;
      calcNewNum = false;
    } else {
      if (calcVal.replace('-', '').length < 12) calcVal = calcVal === '0' ? k : calcVal + k;
    }
  } else if (k === '.') {
    if (calcNewNum) { calcVal = '0.'; calcNewNum = false; }
    else if (!calcVal.includes('.')) calcVal += '.';
  } else if (k === 'C') {
    calcExpr = ''; calcVal = '0'; calcNewNum = true;
  } else if (k === 'CE') {
    calcVal = '0'; calcNewNum = true;
  } else if (k === 'BS') {
    if (!calcNewNum && calcVal.length > 0) {
      calcVal = calcVal.slice(0, -1);
      if (!calcVal || calcVal === '-') { calcVal = '0'; calcNewNum = true; }
    }
  } else if (k === '±') {
    if (calcVal !== '0') calcVal = calcVal.startsWith('-') ? calcVal.slice(1) : '-' + calcVal;
  } else if (['+', '-', '*', '/'].includes(k)) {
    calcExpr = (calcExpr ? calcExpr + ' ' : '') + calcVal + ' ' + (k === '*' ? '×' : k === '/' ? '÷' : k);
    calcNewNum = true;
  } else if (k === '=') {
    if (calcExpr) {
      try {
        const formula = (calcExpr + ' ' + calcVal).replace(/×/g, '*').replace(/÷/g, '/');
        if (/^[0-9+\-*/.\s()]+$/.test(formula)) {
          // evaluate clean arithmetic
          let res = Function('"use strict";return (' + formula + ')')();
          if (!Number.isFinite(res)) res = 'Error';
          else res = parseFloat(Number(res).toPrecision(10)).toString();
          calcExpr = formula.replace(/\*/g, '×').replace(/\//g, '÷') + ' =';
          calcVal = String(res);
          calcNewNum = true;
        }
      } catch (_) {
        calcVal = 'Error';
        calcNewNum = true;
      }
    }
  }
  calcRenderDisplay();
}

function calcBuildWidget() {
  const g = $('calcKeys'); if (!g) return;
  g.innerHTML = '';
  const btns = [
    { k: 'C', c: 'op' }, { k: 'CE', c: 'op' }, { k: 'BS', l: '⌫', c: 'op' }, { k: '/', l: '÷', c: 'act' },
    { k: '7' }, { k: '8' }, { k: '9' }, { k: '*', l: '×', c: 'act' },
    { k: '4' }, { k: '5' }, { k: '6' }, { k: '-', l: '−', c: 'act' },
    { k: '1' }, { k: '2' }, { k: '3' }, { k: '+', c: 'act' },
    { k: '±' }, { k: '0' }, { k: '.' }, { k: '=', c: 'eq' }
  ];
  btns.forEach(b => {
    const el = document.createElement('button');
    el.type = 'button';
    el.className = 'cl-btn' + (b.c ? ' ' + b.c : '');
    el.textContent = b.l || b.k;
    el.onclick = e => { e.stopPropagation(); calcInput(b.k); };
    g.appendChild(el);
  });
  calcRenderDisplay();
}

function calcInstall() {
  if (SECONDARY) return;
  state.hidden.calc = false;
  setOffsetStyle('calc');
  save();
  calcApplyLook();
  calcRenderDisplay();
  calcRenderEditor();
  toast(t('calcMsgInstalled'));
}

function calcUninstall() {
  if (SECONDARY) return;
  state.hidden.calc = true;
  calcExpr = ''; calcVal = '0'; calcNewNum = true;
  setOffsetStyle('calc');
  save();
  calcRenderEditor();
  toast(t('calcMsgUninstalled'));
}

function calcRenderEditor() {
  const on = !state.hidden.calc;
  const st = $('calcStatus'); if (st) st.textContent = on ? t('calcInstalled') : t('calcNotInstalled');
  const bInst = $('calcInstallBtn'); if (bInst) bInst.style.display = on ? 'none' : 'block';
  const bUn = $('calcUninstallBtn'); if (bUn) bUn.style.display = on ? 'block' : 'none';
  const ed = $('calcEditBox'); if (ed) ed.classList.toggle('on', on);
  const sz = (state.calc && state.calc.size !== undefined) ? state.calc.size : 2;
  const szVal = $('calcSizeVal'); if (szVal) szVal.textContent = CALC_SIZE_NAMES[sz];
  const szDn = $('calcSizeDown'); if (szDn) szDn.disabled = sz <= 0;
  const szUp = $('calcSizeUp'); if (szUp) szUp.disabled = sz >= 4;
}

function calcWireEditor() {
  const bInst = $('calcInstallBtn'); if (bInst) bInst.onclick = calcInstall;
  const bUn = $('calcUninstallBtn'); if (bUn) bUn.onclick = calcUninstall;
  const szDn = $('calcSizeDown'); if (szDn) szDn.onclick = () => calcCycleSize(-1);
  const szUp = $('calcSizeUp'); if (szUp) szUp.onclick = () => calcCycleSize(1);
}

// Global live receiver for secondary screens
window.calcLive = function (txt) {
  try {
    const o = JSON.parse(txt);
    if (o.hidden && typeof o.hidden.calc === 'boolean') state.hidden.calc = o.hidden.calc;
    if (o.calc) state.calc = o.calc;
    setOffsetStyle('calc'); calcApplyLook();
    return true;
  } catch (_) { return false; }
};

(function calcInit() {
  calcSanitize(state);
  calcBuildWidget();
  calcWireEditor();
  setOffsetStyle('calc');
  calcApplyLook();
  new MutationObserver(() => { if ($('editorOverlay').classList.contains('open')) calcRenderEditor(); }).observe($('editorOverlay'), {attributes: true, attributeFilter: ['class']});
  document.querySelectorAll('.editor-tab').forEach(b => b.addEventListener('click', () => setTimeout(calcRenderEditor, 0)));
  const origTr = applyTranslations;
  applyTranslations = function () {
    origTr();
    calcApplyLook();
    calcRenderDisplay();
    calcRenderEditor();
  };
  calcRenderEditor();
})();
