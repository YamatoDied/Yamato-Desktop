'use strict';
/* KidFx & AudioFx: Arcade sounds, star particle bursts, and frenzy combo mode */

const AudioFx = (function() {
  let ctx = null;
  let enabled = true;
  try {
    enabled = localStorage.getItem('ydSnd') !== '0';
  } catch (_) {}

  function getCtx() {
    if (!ctx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (AC) ctx = new AC();
    }
    if (ctx && ctx.state === 'suspended') {
      ctx.resume().catch(() => {});
    }
    return ctx;
  }

  function playTone(freq, type, duration, startGain, endFreq) {
    if (!enabled) return;
    try {
      const c = getCtx();
      if (!c) return;
      const osc = c.createOscillator();
      const gain = c.createGain();
      osc.type = type || 'sine';
      osc.frequency.setValueAtTime(freq, c.currentTime);
      if (endFreq) {
        osc.frequency.exponentialRampToValueAtTime(Math.max(10, endFreq), c.currentTime + duration);
      }
      gain.gain.setValueAtTime(startGain || 0.15, c.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.001, c.currentTime + duration);
      osc.connect(gain);
      gain.connect(c.destination);
      osc.start();
      osc.stop(c.currentTime + duration);
    } catch (_) {}
  }

  return {
    isEnabled: () => enabled,
    toggle: function() {
      enabled = !enabled;
      try { localStorage.setItem('ydSnd', enabled ? '1' : '0'); } catch (_) {}
      return enabled;
    },
    pop: function() {
      playTone(520, 'sine', 0.05, 0.18, 120);
    },
    coin: function() {
      if (!enabled) return;
      try {
        const c = getCtx();
        if (!c) return;
        const now = c.currentTime;
        const osc1 = c.createOscillator();
        const osc2 = c.createOscillator();
        const gain = c.createGain();
        osc1.type = 'triangle'; osc2.type = 'sine';
        osc1.frequency.setValueAtTime(987, now);
        osc2.frequency.setValueAtTime(1318, now + 0.06);
        gain.gain.setValueAtTime(0.12, now);
        gain.gain.exponentialRampToValueAtTime(0.001, now + 0.22);
        osc1.connect(gain); osc2.connect(gain);
        gain.connect(c.destination);
        osc1.start(now); osc1.stop(now + 0.06);
        osc2.start(now + 0.06); osc2.stop(now + 0.22);
      } catch (_) {}
    },
    crit: function() {
      if (!enabled) return;
      try {
        const c = getCtx();
        if (!c) return;
        const notes = [523, 659, 784, 1046, 1318];
        notes.forEach((freq, i) => {
          setTimeout(() => playTone(freq, 'triangle', 0.18, 0.15, freq * 1.05), i * 45);
        });
      } catch (_) {}
    },
    upgrade: function() {
      if (!enabled) return;
      const notes = [440, 554, 659, 880];
      notes.forEach((freq, i) => {
        setTimeout(() => playTone(freq, 'sine', 0.2, 0.15), i * 55);
      });
    },
    combo: function(stage) {
      const base = 400 + Math.min(800, stage * 90);
      playTone(base, 'triangle', 0.12, 0.16, base * 1.3);
    }
  };
})();

const KidParticles = { burst: function() {} };
const FrenzyCombo = { hit: function() {}, multiplier: function() { return 1.0; }, count: function() { return 0; } };

window.AudioFx = AudioFx;
window.KidParticles = KidParticles;
window.FrenzyCombo = FrenzyCombo;
