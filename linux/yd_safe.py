#!/usr/bin/env python3
# Yamato Desktop - crash guard (Linux). No Qt, no third-party packages: the launcher and the window both use it.
#   * remembers when the window crashed (state file yd-crash.json in the data folder)
#   * decides how long to wait before the next start (1, 2, 4, 8 ... up to 30 s) and when to give up
#   * safe mode = Chromium without GPU: it is switched on by itself after SAFE_AFTER crashes in WINDOW seconds,
#     or by hand: YD_SAFE=1 (one run), `yamato-desktop --safe on|off|status`, tray item "Safe mode".
#     YD_SAFE=0 forces it off for one run.
# CLI (used by the launcher):  yd_safe.py crash | ok | status | on | off | flags
import os, sys, json, time

def _data_dir():
    return os.environ.get("YD_DATA_DIR") or os.path.join(
        os.environ.get("XDG_DATA_HOME") or os.path.join(os.path.expanduser("~"), ".local", "share"), "YamatoDesktop")

WINDOW = 600          # seconds: crashes older than this are forgotten
SAFE_AFTER = 2        # this many crashes inside WINDOW -> safe mode
GIVE_UP = 6           # this many crashes inside WINDOW -> stop restarting (the launcher opens the browser instead)
STABLE = 120          # a run longer than this is "fine": the crash list is cleared

def _path(): return os.path.join(_data_dir(), "yd-crash.json")

def load():
    try:
        d = json.load(open(_path(), encoding="utf-8"))
        if isinstance(d, dict):
            d["crashes"] = [float(t) for t in d.get("crashes", []) if isinstance(t, (int, float))]
            d["safe"] = bool(d.get("safe", False)); d["auto"] = bool(d.get("auto", False))
            return d
    except Exception:
        pass
    return {"crashes": [], "safe": False, "auto": False}

def save(d):
    try:
        os.makedirs(_data_dir(), exist_ok=True)
        tmp = _path() + ".tmp"
        json.dump(d, open(tmp, "w", encoding="utf-8")); os.replace(tmp, _path())
    except Exception:
        pass

def recent(d=None, now=None):
    d = d or load(); now = now or time.time()
    return [t for t in d["crashes"] if now - t <= WINDOW]

def safe_on(d=None):
    """Is safe mode on for THIS run? The environment wins over the saved flag."""
    e = os.environ.get("YD_SAFE")
    if e == "1": return True
    if e == "0": return False
    return (d or load())["safe"]

def record_crash(now=None):
    """Remember a crash. Returns dict(n=crashes in the window, wait=seconds to wait, safe=bool, give_up=bool)."""
    now = now or time.time(); d = load()
    d["crashes"] = recent(d, now) + [now]
    n = len(d["crashes"])
    if n >= SAFE_AFTER and not d["safe"]:
        d["safe"] = True; d["auto"] = True        # "auto" = we switched it on, not the user
    save(d)
    return {"n": n, "wait": backoff(n), "safe": safe_on(d), "give_up": n >= GIVE_UP}

def backoff(n):
    return min(int(os.environ.get("YD_BACKOFF_MAX", "30")), 2 ** max(0, n - 1))

def record_ok(now=None):
    """The run was stable for STABLE seconds: forget crashes OLDER than that. Younger ones stay, otherwise the 2-minute
    timer of a window that crashes its page every minute would reset the counter and safe mode would never switch on."""
    d = load(); now = now or time.time()
    keep = [t for t in d["crashes"] if now - t < STABLE]
    if len(keep) != len(d["crashes"]):
        d["crashes"] = keep; save(d)

def set_safe(on):
    d = load(); d["safe"] = bool(on); d["auto"] = False
    if not on: d["crashes"] = []
    save(d)

def flags(safe):
    """Chromium flags. Normal: as before. Safe: no GPU at all, software rendering only."""
    if safe:
        return ["--autoplay-policy=no-user-gesture-required", "--disable-gpu", "--disable-gpu-compositing",
                "--disable-features=Vulkan,VaapiVideoDecoder"]
    return ["--autoplay-policy=no-user-gesture-required", "--ignore-gpu-blocklist", "--enable-gpu-rasterization"]

def main(a):
    cmd = a[0] if a else "status"
    if cmd == "crash":
        r = record_crash(); print("%d %d %d %d" % (r["n"], r["wait"], 1 if r["safe"] else 0, 1 if r["give_up"] else 0))
    elif cmd == "ok": record_ok()
    elif cmd in ("on", "off"):
        set_safe(cmd == "on"); print("safe mode: " + cmd)
    elif cmd == "flags": print(" ".join(flags(safe_on())))
    else:
        d = load()
        print("safe mode: %s%s   crashes in the last %d min: %d" % (
            "ON" if safe_on(d) else "off", " (switched on automatically after crashes)" if d["safe"] and d["auto"] else "",
            WINDOW // 60, len(recent(d))))
    return 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
