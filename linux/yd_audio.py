# What the computer plays -> loudness, bass / mid / high and 16 bars (0..100) for /__audio. Nothing is recorded or stored:
# `parec` reads the "monitor" of the default output (what goes to the speakers, NOT the microphone); the samples are
# analysed in memory and thrown away. Works with PulseAudio and PipeWire (pipewire-pulse). Stops when the page stops asking.
import subprocess, threading, time, math, cmath, struct, shutil

RATE, N, BARS = 22050, 512, 16
_WIN = [0.5 - 0.5 * math.cos(2 * math.pi * i / (N - 1)) for i in range(N)]
_BITS = N.bit_length() - 1
_REV = [int(format(i, "0%db" % _BITS)[::-1], 2) for i in range(N)]
_TW = [cmath.exp(-2j * math.pi * k / N) for k in range(N // 2)]
_EDGES = [40 * (10000 / 40.0) ** (i / float(BARS)) for i in range(BARS + 1)]      # 40 Hz .. 10 kHz, log spaced
_BAND = []
for _i in range(BARS):                      # FFT bins of every bar (at least the nearest one)
    lo = int(_EDGES[_i] * N / RATE); hi = int(_EDGES[_i + 1] * N / RATE)
    _BAND.append(range(max(1, lo), max(lo, hi) + 1))

def _fft(x):
    a = [x[_REV[i]] for i in range(N)]
    size = 2
    while size <= N:
        half = size // 2; step = N // size
        for start in range(0, N, size):
            k = 0
            for j in range(start, start + half):
                t = a[j + half] * _TW[k]; u = a[j]
                a[j] = u + t; a[j + half] = u - t; k += step
        size *= 2
    return a

def analyse(samples):
    """samples: N ints (s16) -> (bars 0..100 x16, level 0..100)"""
    spec = _fft([s * w for s, w in zip(samples, _WIN)])
    bars = []
    for rng in _BAND:
        mag = max(abs(spec[k]) for k in rng if k < N // 2) * 4.0 / N / 32768.0      # a full-scale sine ~ 1.0 (Hann gain 0.5, x2 one-sided)
        bars.append(max(0.0, min(100.0, (20 * math.log10(mag + 1e-9) + 66.0) / 66.0 * 100.0)))
    rms = math.sqrt(sum(s * s for s in samples) / len(samples)) / 32768.0
    return bars, max(0.0, min(100.0, (20 * math.log10(rms + 1e-9) + 60.0) / 60.0 * 100.0))

class Tap:
    def __init__(self):
        self.lock = threading.Lock(); self.thread = None; self.touch = 0.0
        self.bars = [0.0] * BARS; self.lv = 0.0; self.mode = 0

    def json(self):
        self.touch = time.time()
        with self.lock:
            if (self.thread is None or not self.thread.is_alive()) and shutil.which("parec"):
                self.thread = threading.Thread(target=self.run, daemon=True); self.thread.start()
            b = self.bars
            return '{"mode":%d,"lv":%d,"b":%d,"m":%d,"h":%d,"s":[%s]}' % (
                self.mode, self.lv, sum(b[0:4]) / 4, sum(b[4:10]) / 6, sum(b[10:16]) / 6, ",".join(str(int(v)) for v in b))

    def publish(self, bars, lv):
        with self.lock:                  # fast up, slower down
            for i in range(BARS):
                self.bars[i] = bars[i] if bars[i] > self.bars[i] else self.bars[i] + (bars[i] - self.bars[i]) * 0.35
            self.lv = lv if lv > self.lv else self.lv + (lv - self.lv) * 0.35

    def idle(self): return time.time() - self.touch > 5.0

    def run(self):
        while not self.idle():
            p = None
            try:
                p = subprocess.Popen(["parec", "-d", "@DEFAULT_MONITOR@", "--rate=%d" % RATE, "--format=s16le", "--channels=1",
                                      "--latency-msec=40"], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
                self.mode = 1
                need = N * 2; buf = b""
                while not self.idle():
                    chunk = p.stdout.read(need - len(buf))
                    if not chunk: break
                    buf += chunk
                    if len(buf) < need: continue
                    bars, lv = analyse(struct.unpack("<%dh" % N, buf)); buf = b""
                    self.publish(bars, lv)
                    p.stdout.read(need * 2)        # throw away the next two frames: ~14 analyses a second are enough (CPU)
            except Exception:
                pass
            finally:
                self.mode = 0
                if p:
                    try: p.kill(); p.wait(timeout=2)
                    except Exception: pass
                self.publish([0.0] * BARS, 0.0)
            if not self.idle(): time.sleep(1.5)       # no sound device / switched: try again in a moment
TAP = Tap()
