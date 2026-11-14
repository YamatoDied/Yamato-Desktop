#!/usr/bin/env python3
# Yamato Desktop - Linux backend (stage 1).
# Same job as the local server inside YamatoHost.cs: serves app/, keeps state.json, user backgrounds,
# system / battery info. Python 3.8+, standard library only. Window / desktop layer = linux/yd_window.py (stage 2).
import os, sys, re, json, time, shutil, threading, subprocess, socket
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import yd_ai, yd_audio, yd_media, yd_extra, yd_x11
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from urllib.parse import urlparse, parse_qs

APP_VERSION = "Release 1.4"
HERE = os.path.dirname(os.path.abspath(__file__))
APP_DIR = os.environ.get("YD_APP_DIR") or os.path.join(os.path.dirname(HERE), "app")
DATA_DIR = os.environ.get("YD_DATA_DIR") or os.path.join(
    os.environ.get("XDG_DATA_HOME") or os.path.expanduser("~/.local/share"), "YamatoDesktop")
yd_ai.DATA_DIR[0] = DATA_DIR
yd_extra.DATA_DIR[0] = DATA_DIR
yd_extra.APP_VERSION[0] = APP_VERSION
STATE_FILE = os.path.join(DATA_DIR, "state.json")
BACKUP_DIR = os.path.join(DATA_DIR, "backups")
MEDIA_DIR = os.path.join(DATA_DIR, "media")
yd_extra.MEDIA_DIR[0] = MEDIA_DIR
CONF_FILE = os.path.join(DATA_DIR, "host.json")          # small host switches (mega, gpu, deskopts, ...)
PORT_FIRST, PORT_LAST = 38417, 38436                    # same range as the Windows host

STATE_LOCK = threading.Lock()
LAST_STATE_T = 0
LAST_ROLL = 0.0
EVENTS = {"restart": 0, "quit": 0, "desktop": 0, "flush": 0, "reexec": 0, "rnd": 0, "edit": 0}   # polled by yd_window.py
FLUSH_ACK = [0]                                                   # the page answers a flush request with /__flushed
EV_LOCK = threading.Lock()
RUNTIME = {"assist": False, "loose": False, "typing": False, "rects": "", "last_hb": {}, "edit": False}
MONS = []          # [(x, y, w, h)] of the wallpaper windows, set by yd_window.py (monitor 0 = primary)

MIME_APP = {".html": "text/html; charset=utf-8", ".css": "text/css; charset=utf-8",
            ".js": "application/javascript; charset=utf-8"}       # like the Windows host: only these are served from app/
MIME_BG = {".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".png": "image/png", ".webp": "image/webp",
           ".gif": "image/gif", ".bmp": "image/bmp", ".mp4": "video/mp4", ".m4v": "video/mp4",
           ".webm": "video/webm", ".ogv": "video/ogg"}
BG_RE = re.compile(r"^bg_\d+\.[a-z0-9]{2,5}$")

def log(name, text):
    try:
        os.makedirs(DATA_DIR, exist_ok=True)
        p = os.path.join(DATA_DIR, name)
        if os.path.exists(p) and os.path.getsize(p) > 400000:
            os.replace(p, p + ".old")
        with open(p, "a", encoding="utf-8") as f:
            f.write(time.strftime("%Y-%m-%d %H:%M:%S ") + text + "\n")
    except Exception:
        pass

def tail(name, n):
    try:
        with open(os.path.join(DATA_DIR, name), "rb") as f:
            f.seek(0, 2); size = f.tell(); f.seek(max(0, size - n))
            return f.read().decode("utf-8", "replace")
    except Exception:
        return ""

# ---------------- host switches ----------------
def conf_get():
    try:
        with open(CONF_FILE, "r", encoding="utf-8") as f:
            d = json.load(f)
            return d if isinstance(d, dict) else {}
    except Exception:
        return {}

def conf_set(**kw):
    d = conf_get(); d.update(kw)
    try:
        os.makedirs(DATA_DIR, exist_ok=True)
        tmp = CONF_FILE + ".tmp"
        with open(tmp, "w", encoding="utf-8") as f:
            json.dump(d, f)
        os.replace(tmp, CONF_FILE)
    except Exception as e:
        log("yd-diag.log", "conf save failed: %s" % e)

# ---------------- state.json (atomic, .bak, rolling backups) ----------------
def newest_backup():
    try:
        names = sorted(n for n in os.listdir(BACKUP_DIR) if re.match(r"^state_.*\.json$", n))
        return os.path.join(BACKUP_DIR, names[-1]) if names else None
    except Exception:
        return None

def roll_backup():
    global LAST_ROLL
    try:
        if not os.path.exists(STATE_FILE) or os.path.getsize(STATE_FILE) < 2:
            return
        now = time.time()
        if LAST_ROLL and now - LAST_ROLL < 600:
            return
        os.makedirs(BACKUP_DIR, exist_ok=True)
        shutil.copyfile(STATE_FILE, os.path.join(BACKUP_DIR, "state_" + time.strftime("%Y%m%d_%H%M%S") + ".json"))
        LAST_ROLL = now
        names = sorted(n for n in os.listdir(BACKUP_DIR) if re.match(r"^state_.*\.json$", n))
        for n in names[:-12]:
            try: os.remove(os.path.join(BACKUP_DIR, n))
            except Exception: pass
    except Exception:
        pass

def write_state(data):
    tmp = STATE_FILE + ".tmp"
    last = None
    for attempt in range(6):
        try:
            os.makedirs(DATA_DIR, exist_ok=True)
            with open(tmp, "wb") as f:
                f.write(data); f.flush(); os.fsync(f.fileno())
            roll_backup()
            if os.path.exists(STATE_FILE):
                try: shutil.copyfile(STATE_FILE, STATE_FILE + ".bak")
                except Exception: pass      # the settings themselves matter more than the .bak
            os.replace(tmp, STATE_FILE)
            return True
        except Exception as e:
            last = e; time.sleep(0.06 * (attempt + 1))
    log("yd-save.log", "SAVE FAILED: %s" % last)
    return False

def looks_like_json_object(b):
    s = b.strip(b" \t\r\n\x00")
    return len(s) > 1 and s[:1] == b"{" and s[-1:] == b"}"

# ---------------- system info (/proc, no extra packages) ----------------
SYS = {"t": 0.0, "cache": None, "cpu0": None, "net0": None, "cpu": 0.0, "gpu_t": 0.0, "gpu": -1.0}
SYS_LOCK = threading.Lock()

def read_cpu():
    with open("/proc/stat") as f:
        p = f.readline().split()
    v = [int(x) for x in p[1:9]]
    idle = v[3] + v[4]
    return idle, sum(v)

def read_net():
    rx = tx = 0
    with open("/proc/net/dev") as f:
        for line in f.read().splitlines()[2:]:
            name, _, rest = line.partition(":")
            if name.strip() == "lo": continue
            c = rest.split()
            rx += int(c[0]); tx += int(c[8])
    return rx, tx

def read_mem():
    m = {}
    with open("/proc/meminfo") as f:
        for line in f:
            k, _, v = line.partition(":")
            m[k] = int(v.split()[0]) * 1024
    tot = m.get("MemTotal", 0); avail = m.get("MemAvailable", m.get("MemFree", 0))
    return tot, avail

def drm_util():
    # AMD (and some Intel) GPUs show the load in sysfs
    try:
        base = "/sys/class/drm"
        for n in sorted(os.listdir(base)):
            p = os.path.join(base, n, "device", "gpu_busy_percent")
            if re.match(r"^card\d+$", n) and os.path.isfile(p):
                with open(p) as f: return float(f.read().strip())
    except Exception: pass
    return -1.0

def nvidia_util():
    exe = shutil.which("nvidia-smi")
    if not exe: return drm_util()
    try:
        o = subprocess.run([exe, "--query-gpu=utilization.gpu", "--format=csv,noheader,nounits"],
                           capture_output=True, text=True, timeout=2).stdout.strip().splitlines()
        return float(o[0]) if o else -1.0
    except Exception:
        return -1.0

def sys_json():
    with SYS_LOCK:
        now = time.time()
        if SYS["cache"] and now - SYS["t"] < 0.9:
            return SYS["cache"]
        dt = max(0.001, now - SYS["t"]) if SYS["t"] else 1.0
        SYS["t"] = now
        try:
            idle, tot = read_cpu()
            if SYS["cpu0"]:
                di, dtot = idle - SYS["cpu0"][0], tot - SYS["cpu0"][1]
                if dtot > 0: SYS["cpu"] = max(0.0, min(100.0, 100.0 * (dtot - di) / dtot))
            SYS["cpu0"] = (idle, tot)
        except Exception: pass
        down = up = 0
        try:
            rx, tx = read_net()
            if SYS["net0"]:
                down = max(0, int((rx - SYS["net0"][0]) / dt)); up = max(0, int((tx - SYS["net0"][1]) / dt))
            SYS["net0"] = (rx, tx)
        except Exception: pass
        if now - SYS["gpu_t"] > 3.0:           # nvidia-smi is slow: not more often than every 3 s
            SYS["gpu_t"] = now; SYS["gpu"] = nvidia_util()
        ram_tot = ram_avail = 0
        try: ram_tot, ram_avail = read_mem()
        except Exception: pass
        gb = 1073741824.0
        ram_used = ram_tot - ram_avail
        ram_pct = 100.0 * ram_used / ram_tot if ram_tot else 0.0
        d_pct, d_used, d_tot, d_name = -1.0, 0.0, 0.0, "/"
        try:
            du = shutil.disk_usage("/")
            d_tot = du.total / gb; d_used = (du.total - du.free) / gb
            d_pct = 100.0 * (du.total - du.free) / du.total if du.total else -1.0
        except Exception: pass
        proc_mb = 0.0
        try:
            with open("/proc/self/statm") as f:
                proc_mb = int(f.read().split()[1]) * os.sysconf("SC_PAGE_SIZE") / 1048576.0
        except Exception: pass
        j = {"ok": True, "cpu": round(SYS["cpu"], 1),
             "ram": {"pct": round(ram_pct, 1), "usedGb": round(ram_used / gb, 1), "totalGb": round(ram_tot / gb, 1)},
             "gpu": SYS["gpu"],
             "disk": {"pct": round(d_pct, 1), "usedGb": round(d_used, 1), "totalGb": round(d_tot, 1), "drive": d_name},
             "net": {"down": down, "up": up},
             "ramTot": round(ram_tot / gb, 1), "ramUsed": round(ram_used / gb, 1), "ramAvail": round(ram_avail / gb, 1),
             "ramPct": int(ram_pct), "diskTot": round(d_tot, 1), "diskUsed": round(d_used, 1),
             "diskFree": round(d_tot - d_used, 1), "diskPct": int(d_pct) if d_pct >= 0 else 0, "diskName": d_name,
             "procMb": round(proc_mb, 1), "procPrivMb": round(proc_mb, 1), "cpus": os.cpu_count() or 1}
        SYS["cache"] = json.dumps(j)
        return SYS["cache"]

HW_CACHE = None
def hw_json():
    global HW_CACHE
    if HW_CACHE: return HW_CACHE
    cpu = gpu = ""
    try:
        with open("/proc/cpuinfo") as f:
            for line in f:
                if line.lower().startswith("model name"):
                    cpu = line.split(":", 1)[1].strip(); break
    except Exception: pass
    try:
        exe = shutil.which("nvidia-smi")
        if exe:
            o = subprocess.run([exe, "--query-gpu=name", "--format=csv,noheader"], capture_output=True, text=True, timeout=3).stdout.strip().splitlines()
            if o: gpu = o[0].strip()
        if not gpu and shutil.which("lspci"):
            o = subprocess.run(["lspci"], capture_output=True, text=True, timeout=3).stdout.splitlines()
            vga = [l.split(": ", 2)[-1] for l in o if re.search(r"VGA|3D controller|Display controller", l)]
            nonint = [v for v in vga if not re.search(r"Intel", v)]
            pick = (nonint or vga or [""])[0]
            gpu = re.sub(r"\s*\(rev [0-9a-f]+\)$", "", pick).strip()
    except Exception: pass
    j = json.dumps({"cpu": cpu, "gpu": gpu})
    if cpu and gpu: HW_CACHE = j
    return j

# ---------------- battery: gadgets (mouse, keyboard, headphones, phone...) through UPower, scanned in the background ----------------
DEVS = {"list": [], "t": -1e9, "busy": False, "scanned": False}

def parse_upower(text):
    out = []
    for block in re.split(r"\n\s*\n", text):
        if not block.strip().startswith("Device:"): continue
        f = {}
        for line in block.splitlines()[1:]:
            k, _, v = line.partition(":")
            f[k.strip()] = v.strip()
        path = block.splitlines()[0]
        if "DisplayDevice" in path or f.get("power supply", "yes") != "no": continue      # laptop battery / AC: handled elsewhere
        m = re.match(r"(\d+(?:\.\d+)?)%", f.get("percentage", ""))
        name = (f.get("model") or f.get("native-path") or path.rsplit("/", 1)[-1]).strip()
        if f.get("vendor") and not name.lower().startswith(f["vendor"].lower()): name = (f["vendor"] + " " + name).strip()
        out.append({"n": name, "p": int(round(float(m.group(1)))) if m else -1})
    return out

def scan_devs():
    try:
        if shutil.which("upower"):
            t = subprocess.run(["upower", "--dump"], capture_output=True, text=True, timeout=8).stdout
            DEVS["list"] = parse_upower(t)
    except Exception: pass
    DEVS["scanned"] = True; DEVS["t"] = time.time(); DEVS["busy"] = False

# ---------------- battery: laptop ----------------
def battery_json(force=False):
    lap = None
    base = "/sys/class/power_supply"
    try:
        for n in sorted(os.listdir(base)):
            p = os.path.join(base, n)
            if not os.path.exists(os.path.join(p, "capacity")): continue
            with open(os.path.join(p, "type")) as f:
                if f.read().strip() != "Battery": continue
            with open(os.path.join(p, "capacity")) as f: cap = int(f.read().strip())
            st = ""
            try:
                with open(os.path.join(p, "status")) as f: st = f.read().strip()
            except Exception: pass
            lap = {"p": cap, "c": st in ("Charging", "Full"), "e": -1}
            break
    except Exception: pass
    if not DEVS["busy"] and (time.time() - DEVS["t"] > 60 or (force and time.time() - DEVS["t"] > 8)):
        DEVS["busy"] = True; threading.Thread(target=scan_devs, daemon=True).start()
    return json.dumps({"lap": lap, "dev": DEVS["list"], "scan": DEVS["scanned"], "busy": DEVS["busy"]})

# ---------------- autostart (XDG) ----------------
def autostart_path():
    return os.path.join(os.environ.get("XDG_CONFIG_HOME") or os.path.expanduser("~/.config"), "autostart", "yamato-desktop.desktop")

def is_autostart():
    return os.path.exists(autostart_path())

def set_autostart(on):
    p = autostart_path()
    try:
        if on:
            os.makedirs(os.path.dirname(p), exist_ok=True)
            launcher = os.path.join(HERE, "yamato-desktop")
            with open(p, "w", encoding="utf-8") as f:
                f.write("[Desktop Entry]\nType=Application\nName=Yamato Desktop\nExec=\"%s\"\nTerminal=false\n"
                        "X-GNOME-Autostart-enabled=true\n" % launcher)
        elif os.path.exists(p):
            os.remove(p)
    except Exception as e:
        log("yd-diag.log", "autostart failed: %s" % e)

# ---------------- global hotkeys (X11 / XWayland through yd_x11) ----------------
HK_NAMES = ("edit", "assist", "media", "desk", "random")
HK_DEF = {"edit": (3, 0x45), "assist": (3, 0x41), "media": (3, 0x4D), "desk": (3, 0x44), "random": (3, 0x52)}   # Ctrl+Alt + E / A / M / D / R, as on Windows
HK = {"table": None, "ok": {}, "susp": False, "obj": None}
HK_LOCK = threading.RLock()

def hk_load():
    t = dict(HK_DEF)
    saved = conf_get().get("hk", {})
    for k in HK_NAMES:
        v = saved.get(k)
        if isinstance(v, list) and len(v) == 2 and all(isinstance(i, int) for i in v) and yd_x11.valid(v[0], v[1]): t[k] = (v[0], v[1])
    return t

def toggle_edit(on=None):
    RUNTIME["edit"] = (not RUNTIME["edit"]) if on is None else bool(on)
    if RUNTIME["edit"]: RUNTIME["assist"] = False
    bump("edit")

def toggle_assist(on=None):
    RUNTIME["assist"] = (not RUNTIME["assist"]) if on is None else bool(on)
    if RUNTIME["assist"]: RUNTIME["edit"] = False
    bump("edit")

def to_desktop():
    RUNTIME["edit"] = False; RUNTIME["assist"] = False; bump("edit")

def hk_fire(which):
    if which == "edit": toggle_edit()
    elif which == "assist": toggle_assist()
    elif which == "media": yd_media.MEDIA.key("play")
    elif which == "desk": to_desktop()
    elif which == "random": bump("rnd")

def hk_apply():
    with HK_LOCK:
        if HK["table"] is None: HK["table"] = hk_load()
        if HK["obj"] is None: HK["obj"] = yd_x11.Hotkeys(hk_fire)
        HK["ok"] = HK["obj"].grab({} if HK["susp"] else HK["table"]) if yd_x11.available() else {k: False for k in HK_NAMES}
        if HK["susp"]: HK["ok"] = {k: True for k in HK_NAMES}      # while the page listens for a new combination nothing is "broken"

def hk_json(status):
    with HK_LOCK:
        if HK["table"] is None: hk_apply()
        o = {}
        for k in HK_NAMES:
            m, v = HK["table"][k]
            o[k] = {"mods": m, "vk": v, "label": yd_x11.label(m, v), "ok": bool(HK["ok"].get(k))}
        o["status"] = status
        return json.dumps(o)

def hk_request(body):
    try: d = json.loads(body.decode("utf-8") or "{}")
    except Exception: return hk_json("error")
    with HK_LOCK:
        if HK["table"] is None: hk_apply()
        a = d.get("action")
        if a == "suspend": HK["susp"] = True; hk_apply(); return hk_json("ok")
        if a == "resume": HK["susp"] = False; hk_apply(); return hk_json("ok")
        if a == "reset":
            HK["susp"] = False; HK["table"] = dict(HK_DEF); conf_set(hk={}); hk_apply()
            return hk_json("ok" if all(HK["ok"].values()) else "busy")
        which = d.get("which"); mods = d.get("mods"); vk = d.get("vk")
        HK["susp"] = False
        if which not in HK_NAMES or not isinstance(mods, int) or not isinstance(vk, int) or not yd_x11.valid(mods, vk):
            hk_apply(); return hk_json("invalid")
        if any(k != which and HK["table"][k] == (mods, vk) for k in HK_NAMES):
            hk_apply(); return hk_json("same")
        old = HK["table"][which]; HK["table"][which] = (mods, vk); hk_apply()
        if not HK["ok"].get(which):
            HK["table"][which] = old; hk_apply(); return hk_json("busy")     # somebody else owns this combination: roll back
        conf_set(hk={k: list(v) for k, v in HK["table"].items() if v != HK_DEF[k]})
        return hk_json("ok")

# ---------------- which monitor is covered by a window, idle time ----------------
FS = {"t": 0.0, "cov": [], "afk": False}
def fs_state(mon):
    now = time.time()
    if now - FS["t"] > 0.9:
        FS["t"] = now
        FS["cov"] = yd_x11.covering(MONS, {os.getpid()}) if MONS else []
        idle = yd_x11.idle_seconds()
        FS["afk"] = idle >= 120
    cov = FS["cov"][mon] if 0 <= mon < len(FS["cov"]) else False
    return {"cov": bool(cov) and not RUNTIME["edit"] and not RUNTIME["assist"], "afk": FS["afk"]}

# ---------------- HTTP ----------------
def bump(name):
    with EV_LOCK: EVENTS[name] += 1

class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    server_version = "YamatoHost"

    def log_message(self, *a): pass

    def send_bytes(self, code, mime, data, extra=None):
        self.send_response(code)
        self.send_header("Content-Type", mime)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        for k, v in (extra or {}).items(): self.send_header(k, v)
        self.end_headers()
        if self.command != "HEAD": self.wfile.write(data)

    def send_file(self, full, mime, extra=None):
        size = os.path.getsize(full); start, end, part = 0, size - 1, False
        m = re.match(r"bytes=(\d*)-(\d*)$", self.headers.get("Range", "") or "")
        if m and (m.group(1) or m.group(2)):
            if m.group(1):
                start = int(m.group(1)); end = int(m.group(2)) if m.group(2) else size - 1
            else:
                start = max(0, size - int(m.group(2)))
            end = min(end, size - 1); part = True
            if start > end or start >= size:
                self.send_response(416); self.send_header("Content-Range", "bytes */%d" % size); self.send_header("Content-Length", "0"); self.end_headers(); return
        length = end - start + 1
        self.send_response(206 if part else 200)
        self.send_header("Content-Type", mime); self.send_header("Accept-Ranges", "bytes"); self.send_header("Content-Length", str(length))
        if part: self.send_header("Content-Range", "bytes %d-%d/%d" % (start, end, size))
        self.send_header("Cache-Control", "max-age=3600")
        for k, v in (extra or {}).items(): self.send_header(k, v)
        self.end_headers()
        if self.command == "HEAD": return
        with open(full, "rb") as f:
            f.seek(start); left = length
            while left > 0:
                chunk = f.read(min(65536, left))
                if not chunk: break
                self.wfile.write(chunk); left -= len(chunk)

    def text(self, code, t): self.send_bytes(code, "text/plain; charset=utf-8", t.encode("utf-8"))
    def jsn(self, obj, code=200): self.send_bytes(code, "application/json; charset=utf-8", (obj if isinstance(obj, str) else json.dumps(obj)).encode("utf-8"))

    def host_ok(self):
        h = self.headers.get("Host", "")
        return h.startswith("127.0.0.1:") or h.startswith("localhost:")

    def body(self, limit):
        n = int(self.headers.get("Content-Length") or 0)
        if n > limit:
            self.close_connection = True      # the body stays unread: do not reuse this connection
            return None
        self._read = True
        return self.rfile.read(n) if n else b""

    def drain(self):
        # a POST that no handler read (404 / 405 / refused): throw the body away, else it is parsed as the next request
        if getattr(self, "_read", False): return
        n = int(self.headers.get("Content-Length") or 0)
        if n <= 0: return
        if n > 4194304: self.close_connection = True; return
        self.rfile.read(n)

    def do_HEAD(self): self.route()
    def do_GET(self): self.route()
    def do_POST(self): self.route()

    def route(self):
        self._read = False
        try:
            self._route()
        finally:
            try: self.drain()
            except Exception: self.close_connection = True

    def _route(self):
        try:
            u = urlparse(self.path)
            q = {k: v[0] for k, v in parse_qs(u.query).items()}
            path = u.path
            if path.startswith("/__"):
                if not self.host_ok() or self.headers.get("X-YD") != "1":
                    return self.text(403, "forbidden")
                return self.api(path, q, self.command == "POST")
            if path.startswith("/we/"):
                return yd_extra.we_serve(self, path[4:])
            if path.startswith("/media/"):
                return self.media(path[7:])
            return self.static(path)
        except (BrokenPipeError, ConnectionResetError):
            pass
        except Exception as e:
            log("yd-diag.log", "handler error %s: %s" % (self.path, e))
            try: self.text(500, "error")
            except Exception: pass

    def static(self, path):
        rel = path.lstrip("/") or "index.html"
        mime = MIME_APP.get(os.path.splitext(rel)[1].lower())
        full = os.path.realpath(os.path.join(APP_DIR, rel))
        root = os.path.realpath(APP_DIR) + os.sep
        if not mime or not full.startswith(root) or not os.path.isfile(full):
            return self.text(404, "not found")
        with open(full, "rb") as f: self.send_bytes(200, mime, f.read())

    def media(self, name):
        mime = MIME_BG.get(os.path.splitext(name)[1].lower()) if BG_RE.match(name) else None
        p = os.path.join(MEDIA_DIR, name)
        if not self.host_ok() or not mime or not os.path.isfile(p):
            return self.text(404, "not found")
        size = os.path.getsize(p); start, end, part = 0, size - 1, False
        m = re.match(r"bytes=(\d*)-(\d*)$", self.headers.get("Range", "") or "")
        if m and (m.group(1) or m.group(2)):
            if m.group(1):
                start = int(m.group(1)); end = int(m.group(2)) if m.group(2) else size - 1
            else:
                start = max(0, size - int(m.group(2)))
            end = min(end, size - 1); part = True
            if start > end: 
                self.send_response(416); self.send_header("Content-Range", "bytes */%d" % size); self.send_header("Content-Length", "0"); self.end_headers(); return
        length = end - start + 1
        self.send_response(206 if part else 200)
        self.send_header("Content-Type", mime); self.send_header("Accept-Ranges", "bytes")
        self.send_header("Content-Length", str(length))
        if part: self.send_header("Content-Range", "bytes %d-%d/%d" % (start, end, size))
        self.send_header("Cache-Control", "no-store"); self.end_headers()
        if self.command == "HEAD": return
        with open(p, "rb") as f:
            f.seek(start); left = length
            while left > 0:
                chunk = f.read(min(65536, left))
                if not chunk: break
                self.wfile.write(chunk); left -= len(chunk)

    def api(self, path, q, post):
        global LAST_STATE_T
        if path == "/__state":
            if not post:
                bq = q.get("bak")
                with STATE_LOCK:
                    src = STATE_FILE + ".bak" if bq == "1" else newest_backup() if bq == "2" else STATE_FILE
                    if src and os.path.isfile(src):
                        with open(src, "rb") as f: return self.send_bytes(200, "application/json; charset=utf-8", f.read())
                return self.text(404, "none")
            data = self.body(1048576)
            if data is None: return self.text(413, "too big")
            if not looks_like_json_object(data): return self.text(400, "bad")
            try: tt = int(self.headers.get("X-YD-T") or 0)
            except ValueError: tt = 0
            with STATE_LOCK:
                if tt > 0 and tt < LAST_STATE_T: return self.text(200, "stale")
                ok = write_state(data)
                if ok and tt > 0: LAST_STATE_T = tt
            return self.text(200 if ok else 500, "ok" if ok else "fail")

        if path == "/__bg/up":
            if not post: return self.text(405, "post only")
            ext = (q.get("ext") or "").lower().lstrip(".")
            if ("x." + ext) and os.path.splitext("x." + ext)[1] not in MIME_BG: return self.text(400, "bad type")
            name = "bg_%d.%s" % (time.time_ns() // 100, ext); p = os.path.join(MEDIA_DIR, name)
            n = int(self.headers.get("Content-Length") or 0)
            if n > 1610612736: self.close_connection = True; return self.text(413, "too big")
            if n == 0: return self.text(400, "empty")
            self._read = True
            try:
                os.makedirs(MEDIA_DIR, exist_ok=True)
                with open(p, "wb") as f:
                    left = n
                    while left > 0:
                        chunk = self.rfile.read(min(65536, left))
                        if not chunk: break
                        f.write(chunk); left -= len(chunk)
                if left > 0: raise IOError("short body")
            except Exception:
                try: os.remove(p)
                except Exception: pass
                return self.text(500, "fail")
            return self.jsn({"ok": True, "f": name, "size": n})
        if path == "/__bg/del":
            f = q.get("f") or ""
            try:
                if f == "*":
                    for n in os.listdir(MEDIA_DIR):
                        if n.startswith("bg_"): os.remove(os.path.join(MEDIA_DIR, n))
                elif BG_RE.match(f) and os.path.isfile(os.path.join(MEDIA_DIR, f)):
                    os.remove(os.path.join(MEDIA_DIR, f))
            except Exception: pass
            return self.text(200, "ok")

        if path in ("/__quit", "/__desktop"):
            if not post: return self.text(405, "post only")
            if path == "/__desktop": to_desktop()
            bump("quit" if path == "/__quit" else "desktop"); self.text(200, "ok"); return
        if path == "/__restart":
            if not post: return self.text(405, "post only")
            bump("restart"); self.text(200, "ok"); return
        if path == "/__diag":
            if post:
                b = self.body(2048) or b""
                log("yd-diag.log", "page: " + b.decode("utf-8", "replace")[:600].replace("\r", " ").replace("\n", " "))
                return self.text(200, "ok")
            return self.send_bytes(200, "text/plain; charset=utf-8", ("== yd-diag.log ==\n" + tail("yd-diag.log", 12000)).encode("utf-8"))
        if path == "/__note":
            if post:
                b = self.body(1024) or b""
                log("restart.log", "page: " + b.decode("utf-8", "replace")[:300].replace("\r", " ").replace("\n", " "))
            return self.text(200, "ok")
        if path == "/__hb":
            RUNTIME["last_hb"][q.get("mon", "0")] = time.time(); return self.text(200, "ok")
        if path == "/__mons":     # Release 1.4 part 11: which monitors have a live wallpaper page (heartbeat in the last 40 s) - for the MONITORS card
            now = time.time(); ids = sorted({0} | {int(k) for k, v in RUNTIME["last_hb"].items() if str(k).isdigit() and now - v < 40})
            return self.jsn({"mons": [{"id": i, "gone": False} for i in ids]})
        if path == "/__hostinfo":
            # wi / mi = the host injects wheel / mouse: not needed on Linux (the window gets real input)
            return self.jsn({"assist": RUNTIME["assist"], "wi": False, "mi": False, "edit": RUNTIME["edit"], "full": False,
                             "kf": 0, "tk": 0, "flush": EVENTS["flush"], "rnd": EVENTS["rnd"], "os": "linux"})
        if path == "/__flushed":
            if not post: return self.text(405, "post only")
            m = re.search(rb"\d+", self.body(256) or b"")
            if m and int(m.group()) > FLUSH_ACK[0]: FLUSH_ACK[0] = int(m.group())
            return self.text(200, "ok")
        if path in ("/__assist", "/__loose", "/__typing"):
            if not post: return self.text(405, "post only")
            on = b"true" in (self.body(256) or b"").lower()
            RUNTIME[path[3:]] = on; return self.text(200, "ok")
        if path == "/__rects":
            if not post: return self.text(405, "post only")
            RUNTIME["rects"] = (self.body(16384) or b"").decode("utf-8", "replace"); return self.text(200, "ok")
        if path in ("/__wheel", "/__mouse"):    # real input reaches the Linux window: nothing to forward
            time.sleep(12 if q.get("since", "-1") != "-1" else 0)
            return self.jsn({"s": int(q.get("since") or 0), "d": 0, "x": 0, "y": 0, "k": 0} if path == "/__wheel" else {"s": int(q.get("since") or 0), "q": ""})
        if path == "/__sysinfo": return self.jsn(sys_json())
        if path == "/__hwinfo": return self.jsn(hw_json())
        if path == "/__battery": return self.jsn(battery_json(q.get("force") == "1"))
        if path == "/__fs":
            try: mon = int(q.get("mon") or 0)
            except ValueError: mon = 0
            return self.jsn(fs_state(mon))
        if path == "/__mods": return self.jsn({"m": yd_x11.mods_now()})         # Shift / Ctrl / Alt held now, also while the wallpaper has no focus
        if path == "/__hotkeys":
            if not post: return self.jsn(hk_json("ok"))
            return self.jsn(hk_request(self.body(1024) or b"{}"))
        # ---- Wallpaper Engine import ----
        if path.startswith("/__we/"):
            if path == "/__we/scan": return self.jsn(yd_extra.we_scan())
            if path == "/__we/list": return self.jsn(yd_extra.we_list())
            if path == "/__we/job": return self.jsn(yd_extra.we_job())
            if path == "/__we/thumb":
                b, m = yd_extra.we_thumb(q.get("k"), q.get("id"), q.get("p"))
                return self.send_bytes(200, m, b) if b else self.text(404, "none")
            if not post: return self.text(405, "post only")
            if path == "/__we/import":
                t = q.get("t") or ""
                if not re.match(r"^(video|web|scene|application|other)$", t): return self.text(400, "bad type")
                return self.jsn(yd_extra.we_import(q.get("k") or "", t, q.get("f") or "", q.get("p") or ""))
            if path == "/__we/up":
                n = int(self.headers.get("Content-Length") or 0)
                if n > yd_extra.MAX_FILE: self.close_connection = True; return self.text(413, "too big")
                self._read = True
                c = yd_extra.we_upload(q.get("id"), q.get("p") or "", self.rfile, n)
                if c != 200: self.close_connection = True       # the body may be unread
                return self.text(c, "ok" if c == 200 else "too big" if c == 413 else "bad" if c == 400 else "fail")
            if path == "/__we/del": return self.text(200 if yd_extra.we_delete(q.get("id")) else 400, "ok")
            return self.text(404, "not found")
        # ---- updates from GitHub ----
        if path == "/__update/check": return self.jsn(yd_extra.upd_check(q.get("force") == "1"))
        if path == "/__update/status": return self.jsn(yd_extra.upd_status())
        if path in ("/__update/install", "/__update/open"):
            if not post: return self.text(405, "post only")
            try: d = json.loads((self.body(4096) or b"{}").decode("utf-8"))
            except Exception: d = {}
            u = d.get("url") if isinstance(d, dict) else ""
            if not isinstance(u, str) or not yd_extra.upd_allowed(u): return self.text(400, "bad url")
            if path == "/__update/open": yd_extra.open_url(u); return self.text(200, "ok")
            if not yd_extra.upd_start(u, str(d.get("tag") or "")): return self.text(409, "busy")
            return self.text(200, "ok")
        # ---- YouTube as the wallpaper ----
        if path == "/__yt/status": return self.jsn(yd_extra.yt_status())
        if path == "/__yt/start":
            if not post: return self.text(405, "post only")
            try: d = json.loads((self.body(2048) or b"{}").decode("utf-8"))
            except Exception: d = {}
            if not isinstance(d, dict): d = {}
            r = yd_extra.yt_start(str(d.get("url") or ""), d.get("q") if isinstance(d.get("q"), int) else 1080)
            return self.jsn(r, 200 if r.get("ok") else 409 if r.get("err") == "busy" else 400)
        if path in ("/__sys/mouse", "/__sys/brightness"):   # part 28: Workshop widgets; not available in the Linux version yet
            return self.jsn({"ok": False, "err": "unsupported"})
        if path == "/__yt/find":   # part 22: a liked track (a name) -> the YouTube video id for the Media Hub
            if not post: return self.text(405, "post only")
            try: d = json.loads((self.body(1024) or b"{}").decode("utf-8"))
            except Exception: d = {}
            if not isinstance(d, dict): d = {}
            return self.jsn(yd_extra.yt_find_track(str(d.get("q") or "")))
        if path in ("/__mega", "/__gpu"):
            key = path[3:]
            if post: conf_set(**{key: b"true" in (self.body(1024) or b"").lower()})
            return self.jsn({"on": bool(conf_get().get(key, key == "gpu"))})     # GPU is on by default (as on Windows), mega is off
        if path == "/__deskopts":
            if post:
                try: conf_set(deskopts=dict(conf_get().get("deskopts", {}), **json.loads((self.body(1024) or b"{}").decode("utf-8"))))
                except Exception: pass
            d = conf_get().get("deskopts", {})
            return self.jsn({"embed": bool(d.get("embed", False)), "fx": bool(d.get("fx", True)), "wt": "page", "wf": 0, "mt": "page", "mf": 0})
        if path == "/__autostart":
            if post: set_autostart(b"true" in (self.body(1024) or b"").lower())
            return self.jsn({"on": is_autostart()})
        # ---- AI (keys never reach the page) ----
        if path == "/__ai/keys": return self.jsn(yd_ai.keys_json())
        if path in ("/__ai/key", "/__ai/call"):
            p = (q.get("p") or "").lower()
            if p not in yd_ai.KIND: return self.text(400, "bad provider")
            if not post: return self.text(405, "post only")
            if path == "/__ai/key":
                b = self.body(2048)
                if b is None: return self.text(400, "too long")
                code, t = yd_ai.set_key(p, b); return self.text(code, t)
            b = self.body(4194304)
            if b is None: return self.text(400, "bad")
            code, data = yd_ai.call(p, q, b)
            return self.send_bytes(code, "application/json; charset=utf-8" if code != 400 or data[:1] == b"{" else "text/plain; charset=utf-8", data)
        if path in ("/__ollama/tags", "/__ollama/chat"):
            chat = path.endswith("chat")
            if chat and not post: return self.text(405, "post only")
            b = self.body(2097152) if chat else None
            if chat and not b: return self.text(400, "bad")
            code, data = yd_ai.ollama(chat, b)
            return self.send_bytes(200 if code == 200 else 502, "application/json; charset=utf-8" if code == 200 else "text/plain; charset=utf-8", data)
        # ---- sound + media ----
        if path == "/__audio": return self.jsn(yd_audio.TAP.json())
        if path == "/__media": return self.jsn(yd_media.MEDIA.poll())
        if path == "/__mediaart":
            yd_media.MEDIA.poll(); return self.send_bytes(200, "text/plain; charset=utf-8", yd_media.MEDIA.art.encode())
        if path == "/__mediacmd":
            if not post: return self.text(405, "post only")
            c, v = q.get("c"), q.get("v")
            if c not in ("vol", "mute", "seek") or v is None or not re.match(r"^[0-9]{1,6}$", v): return self.text(400, "bad")
            n = int(v); n = min(n, 100) if c == "vol" else n
            yd_media.MEDIA.cmd(c, n); return self.text(200, "ok")
        if path == "/__mediakey":
            if not post: return self.text(405, "post only")
            if q.get("k") not in ("play", "next", "prev", "stop", "volup", "voldown", "mute"): return self.text(400, "bad key")
            yd_media.MEDIA.key(q["k"]); return self.text(200, "ok")
        # not yet: Bluetooth batteries of Xbox gamepads
        return self.text(404, "not found")

def start(preferred=None):
    for p in range(PORT_FIRST, PORT_LAST + 1):
        try:
            srv = ThreadingHTTPServer(("127.0.0.1", p), Handler)
            srv.daemon_threads = True
            return srv, p
        except OSError:
            continue
    raise SystemExit("no free port in %d-%d" % (PORT_FIRST, PORT_LAST))

def main():
    if not os.path.isfile(os.path.join(APP_DIR, "index.html")):
        raise SystemExit("app/index.html not found in " + APP_DIR)
    srv, port = start()
    threading.Thread(target=hk_apply, daemon=True).start()
    log("yd-diag.log", "Yamato Desktop %s (Linux host) on 127.0.0.1:%d" % (APP_VERSION, port))
    print("http://127.0.0.1:%d/" % port, flush=True)
    try: srv.serve_forever()
    except KeyboardInterrupt: pass

if __name__ == "__main__":
    main()
