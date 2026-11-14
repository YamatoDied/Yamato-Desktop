# Now playing + player control through MPRIS (the standard D-Bus interface of Spotify, VLC, mpv, Firefox, Chromium, Elisa, ...).
# Uses the `busctl` tool of systemd (present on KDE distros), so no Python D-Bus package is needed.
import json, shutil, subprocess, time, threading, base64, os, urllib.parse, urllib.request, re

PFX = "org.mpris.MediaPlayer2."
OBJ = "/org/mpris/MediaPlayer2"
IFACE = "org.mpris.MediaPlayer2.Player"
RUN = [None]            # tests put a fake runner here: RUN[0](args) -> stdout text

def run(args, timeout=2):
    if RUN[0]: return RUN[0](args)
    exe = shutil.which("busctl")
    if not exe: return ""
    try: return subprocess.run([exe, "--user", "--json=short"] + args, capture_output=True, text=True, timeout=timeout).stdout
    except Exception: return ""

def unwrap(v):
    if isinstance(v, dict) and set(v) == {"type", "data"}: return unwrap(v["data"])
    if isinstance(v, dict): return {k: unwrap(x) for k, x in v.items()}
    if isinstance(v, list): return [unwrap(x) for x in v]
    return v

def players():
    try:
        d = json.loads(run(["call", "org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "ListNames"]))
        names = d["data"][0]
    except Exception:
        return []
    return [n for n in names if n.startswith(PFX)]

def props(dest):
    try:
        d = json.loads(run(["call", dest, OBJ, "org.freedesktop.DBus.Properties", "GetAll", "s", IFACE]))
        return unwrap(d["data"][0])
    except Exception:
        return None

def app_name(dest):
    n = dest[len(PFX):]
    return re.sub(r"\.instance\d+$", "", n)

class Media:
    def __init__(self):
        self.lock = threading.Lock(); self.t = 0.0; self.json = '{"ok":false}'; self.art = ""; self.an = 0
        self.dest = None; self.trackid = None; self.art_key = None; self.muted_from = None; self.art_cache = {}

    def pick(self):
        best = None; rank = -1
        for n in players():
            p = props(n)
            if not p: continue
            r = {"Playing": 3, "Paused": 2}.get(p.get("PlaybackStatus"), 1)
            if r > rank: best, rank = (n, p), r
        return best

    def poll(self):
        with self.lock:
            now = time.time()
            if now - self.t < 0.8: return self.json
            self.t = now
            b = self.pick()
            if not b:
                self.dest = None; self.json = '{"ok":false}'; self.art = ""; return self.json
            dest, p = b; self.dest = dest
            md = p.get("Metadata") or {}
            title = md.get("xesam:title") or ""
            art = md.get("xesam:artist") or []
            artist = ", ".join(art) if isinstance(art, list) else str(art)
            st = {"Playing": 4, "Paused": 5}.get(p.get("PlaybackStatus"), 3)       # numbers of the Windows media session
            ln = int((md.get("mpris:length") or 0) / 1000000)
            pos = int((p.get("Position") or 0) / 1000000)
            self.trackid = md.get("mpris:trackid")
            vol = p.get("Volume"); has_vol = isinstance(vol, (int, float))
            key = (title, artist, md.get("mpris:artUrl") or "")
            if key != self.art_key:
                self.art_key = key; self.an += 1; self.art = self.load_art(md.get("mpris:artUrl") or "")
            j = {"ok": bool(title or st != 3), "t": title, "a": artist, "al": md.get("xesam:album") or "", "app": app_name(dest),
                 "st": st, "len": ln, "pos": pos, "an": self.an, "sc": "app" if has_vol else "", "vp": app_name(dest) if has_vol else "", "dg": ""}
            if has_vol:
                j["vol"] = 0 if self.muted_from is not None else int(round(vol * 100)); j["mute"] = 1 if self.muted_from is not None else 0
            self.json = json.dumps(j)
            return self.json

    def load_art(self, url):
        if not url: return ""
        if url in self.art_cache: return self.art_cache[url]
        data = b""; mime = "image/jpeg"
        try:
            u = urllib.parse.urlsplit(url)
            if u.scheme == "file":
                path = urllib.parse.unquote(u.path)
                if os.path.getsize(path) < 6291456:
                    with open(path, "rb") as f: data = f.read()
            elif u.scheme in ("http", "https"):
                with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "YamatoDesktop"}), timeout=6) as r:
                    data = r.read(6291457)
                    if len(data) > 6291456: data = b""
        except Exception:
            data = b""
        if data[:8] == b"\x89PNG\r\n\x1a\n": mime = "image/png"
        elif data[:4] == b"RIFF": mime = "image/webp"
        out = ("data:%s;base64,%s" % (mime, base64.b64encode(data).decode())) if data else ""
        if len(self.art_cache) > 8: self.art_cache.clear()
        self.art_cache[url] = out
        return out

    def cmd(self, c, v):
        """c = vol (0..100) | mute (0 off, 1 on, 2 toggle) | seek (seconds)"""
        self.poll()
        d = self.dest
        if not d: return False
        if c == "vol":
            self.muted_from = None
            run(["set-property", d, OBJ, IFACE, "Volume", "d", "%.3f" % (max(0, min(100, v)) / 100.0)])
        elif c == "mute":
            on = (self.muted_from is None) if v == 2 else bool(v)
            if on and self.muted_from is None:
                p = props(d) or {}; self.muted_from = p.get("Volume", 1.0) if isinstance(p.get("Volume"), (int, float)) else 1.0
                run(["set-property", d, OBJ, IFACE, "Volume", "d", "0"])
            elif not on and self.muted_from is not None:
                run(["set-property", d, OBJ, IFACE, "Volume", "d", "%.3f" % self.muted_from]); self.muted_from = None
        elif c == "seek" and self.trackid:
            run(["call", d, OBJ, IFACE, "SetPosition", "ox", self.trackid, str(int(v) * 1000000)])
        self.t = 0.0
        return True

    def key(self, k):
        self.poll()
        m = {"play": "PlayPause", "next": "Next", "prev": "Previous", "stop": "Stop"}.get(k)
        if m:
            if not self.dest: return False
            run(["call", self.dest, OBJ, IFACE, m]); self.t = 0.0; return True
        # volume keys: the system volume (PipeWire first, then PulseAudio)
        if shutil.which("wpctl"):
            a = {"volup": ["set-volume", "@DEFAULT_AUDIO_SINK@", "5%+"], "voldown": ["set-volume", "@DEFAULT_AUDIO_SINK@", "5%-"], "mute": ["set-mute", "@DEFAULT_AUDIO_SINK@", "toggle"]}.get(k)
            if a: subprocess.run(["wpctl"] + a, timeout=3, capture_output=True); return True
        if shutil.which("pactl"):
            a = {"volup": ["set-sink-volume", "@DEFAULT_SINK@", "+5%"], "voldown": ["set-sink-volume", "@DEFAULT_SINK@", "-5%"], "mute": ["set-sink-mute", "@DEFAULT_SINK@", "toggle"]}.get(k)
            if a: subprocess.run(["pactl"] + a, timeout=3, capture_output=True); return True
        return False
MEDIA = Media()
