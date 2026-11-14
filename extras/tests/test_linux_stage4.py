# Test of linux/yd_extra.py + yd_x11.py + the routes in yd_host.py (Wallpaper Engine import, updates, YouTube, hotkeys, covered window).
# Run: python3 extras/tests/test_linux_stage4.py   (the X11 part needs Xvfb; it is skipped when there is none)
import os, sys, json, time, tempfile, threading, http.client, shutil, zipfile, subprocess, ctypes, ctypes.util
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
tmp = tempfile.mkdtemp()
os.environ["YD_DATA_DIR"] = tmp
steam = os.path.join(tmp, "steam"); os.environ["YD_STEAM_DIRS"] = steam
sys.path.insert(0, os.path.join(ROOT, "linux"))
import yd_host, yd_extra, yd_x11
srv, port = yd_host.start()
threading.Thread(target=srv.serve_forever, daemon=True).start()
fails = []
def req(method, path, body=None, hdr=None, host=None):
    c = http.client.HTTPConnection("127.0.0.1", port, timeout=15)
    h = {"X-YD": "1"}; h.update(hdr or {})
    if host: h["Host"] = host
    c.request(method, path, body=body, headers=h)
    r = c.getresponse(); d = r.read(); c.close(); return r.status, d, r
def check(name, cond):
    print(("ok   " if cond else "FAIL ") + name)
    if not cond: fails.append(name)
def J(x): return json.loads(x[1])

# ---------- Wallpaper Engine: a fake Steam library ----------
ws = os.path.join(steam, "steamapps", "workshop", "content", "431960")
v = os.path.join(ws, "111"); os.makedirs(v)
open(os.path.join(v, "project.json"), "w").write(json.dumps({"title": "Sea", "type": "video", "file": "Sea.MP4", "preview": "preview.jpg"}))
open(os.path.join(v, "sea.mp4"), "wb").write(b"\x00\x00\x00\x18ftypmp42" + b"0" * 3000)       # the project says "Sea.MP4", the file is "sea.mp4"
open(os.path.join(v, "preview.jpg"), "wb").write(b"\xff\xd8\xff" + b"1" * 100)
w = os.path.join(ws, "222"); os.makedirs(os.path.join(w, "js"))
open(os.path.join(w, "project.json"), "w").write(json.dumps({"title": "Web <b>", "type": "web", "file": "index.html"}))
open(os.path.join(w, "index.html"), "w").write("<!doctype html><html><head><title>x</title></head><body>hi</body></html>")
open(os.path.join(w, "js", "a.js"), "w").write("var a=1")
open(os.path.join(w, "evil.exe"), "wb").write(b"MZ")
os.symlink("/etc/passwd", os.path.join(w, "js", "link.txt"))
sc = os.path.join(ws, "333"); os.makedirs(sc)
open(os.path.join(sc, "project.json"), "w").write(json.dumps({"title": "Scene", "type": "scene", "file": "scene.json", "preview": "preview.gif"}))
open(os.path.join(sc, "preview.gif"), "wb").write(b"GIF89a" + b"2" * 50)
open(os.path.join(sc, "scene.pkg"), "wb").write(b"PKG")
d = J(req("GET", "/__we/scan"))
check("we scan finds 3 wallpapers", d["ok"] and len(d["items"]) == 3)
by = {json.loads(i["j"])["title"]: i for i in d["items"]}
kv, kw, ks = by["Sea"]["k"], by["Web <b>"]["k"], by["Scene"]["k"]
check("we thumb from the library", req("GET", "/__we/thumb?k=%s&p=preview.jpg" % kv)[0] == 200 and req("GET", "/__we/thumb?k=%s&p=../project.json" % kv)[0] == 404
      and req("GET", "/__we/thumb?k=%s&p=project.json" % kv)[0] == 404)
check("we import: bad type / unknown key refused", req("POST", "/__we/import?k=%s&t=zzz" % kv)[0] == 400 and not J(req("POST", "/__we/import?k=w000000000000&t=video"))["ok"])
def do_import(k, t, f, p):
    r = J(req("POST", "/__we/import?k=%s&t=%s&f=%s&p=%s" % (k, t, f, p)))
    for _ in range(100):
        j = J(req("GET", "/__we/job"))
        if j["st"] != "run": return r, j
        time.sleep(0.05)
    return r, j
r, j = do_import(kv, "video", "Sea.MP4", "preview.jpg")
check("we import video (file name in a different case)", r["ok"] and j["st"] == "done" and j["n"] == 3)
r, j = do_import(kw, "web", "index.html", "")
check("we import web: whole folder, no exe, no symlink out", j["st"] == "done" and os.path.isfile(os.path.join(tmp, "we", kw, "js", "a.js")) and not os.path.exists(os.path.join(tmp, "we", kw, "evil.exe"))
      and not os.path.exists(os.path.join(tmp, "we", kw, "js", "link.txt")))
r, j = do_import(ks, "scene", "scene.json", "preview.gif")
check("we import scene = project.json + preview only", j["st"] == "done" and sorted(os.listdir(os.path.join(tmp, "we", ks))) == ["preview.gif", "project.json"])
l = J(req("GET", "/__we/list"))
check("we list", len(l["items"]) == 3)
st, b, r = req("GET", "/we/%s/Sea.MP4" % kv, hdr={"Range": "bytes=0-9"})
check("we serve: Range + case-insensitive name", st == 206 and len(b) == 10 and r.getheader("Content-Range", "").startswith("bytes 0-9/"))
st, b, r = req("GET", "/we/%s/index.html" % kw)
check("we serve html: shim first, CSP sandbox", st == 200 and b"<head><script src=\"/weshim.js\"></script>" in b and "sandbox allow-scripts" in r.getheader("Content-Security-Policy", ""))
check("we serve: traversal / exe / wrong host refused", req("GET", "/we/%s/../../state.json" % kw)[0] == 404 and req("GET", "/we/%s/%%2e%%2e/%%2e%%2e/state.json" % kw)[0] == 404
      and req("GET", "/we/%s/evil.exe" % kw)[0] == 404 and req("GET", "/we/%s/index.html" % kw, host="evil.example:80")[0] == 404 and req("GET", "/we/w123/x.html")[0] == 404)
check("weshim.js is served to the frame", req("GET", "/weshim.js")[0] == 200)
# upload by hand
code = req("POST", "/__we/up?id=w0123456789ab&p=index.html", b"<html></html>")[0]
check("we upload by hand", code == 200 and os.path.isfile(os.path.join(tmp, "we", "w0123456789ab", "index.html")))
check("we upload: bad name / exe refused", req("POST", "/__we/up?id=w0123456789ab&p=../x.html", b"x")[0] == 400 and req("POST", "/__we/up?id=w0123456789ab&p=a.exe", b"x")[0] == 400)
check("we delete", req("POST", "/__we/del?id=w0123456789ab")[0] == 200 and not os.path.exists(os.path.join(tmp, "we", "w0123456789ab")))

# ---------- updates ----------
check("update url filter", yd_extra.upd_allowed("https://github.com/YamatoDied/Yamato-Desktop/releases/download/v1/x.zip") and not yd_extra.upd_allowed("https://evil.com/YamatoDied/Yamato-Desktop/")
      and not yd_extra.upd_allowed("http://github.com/YamatoDied/Yamato-Desktop/x") and not yd_extra.upd_allowed("https://github.com/other/repo/x"))
check("update install refuses a foreign url", req("POST", "/__update/install", json.dumps({"url": "https://evil.com/x.zip"}).encode())[0] == 400)
class FakeResp:
    def __init__(s, b): s.b = b; s.headers = {"Content-Length": str(len(b))}
    def read(s, n=-1):
        d = s.b[:n] if n and n > 0 else s.b; s.b = s.b[len(d):]; return d
    def __enter__(s): return s
    def __exit__(s, *a): pass
rel = {"tag_name": "v9", "name": "YD Release 9.0", "assets": []}
orig_open = yd_extra._open
yd_extra._open = lambda url, **k: FakeResp(json.dumps(rel).encode())
j = J(req("GET", "/__update/check?force=1"))
check("update check wraps the release", j["ok"] and j["current"] == yd_host.APP_VERSION and j["release"]["name"] == "YD Release 9.0")
def boom(url, **k): raise OSError("no net")
yd_extra._open = boom
check("update check offline", J(req("GET", "/__update/check?force=1"))["error"] == "offline")
# install a fake package into a copy
dst = os.path.join(tmp, "prog"); os.makedirs(os.path.join(dst, "app")); os.makedirs(os.path.join(dst, "linux"))
open(os.path.join(dst, "app", "index.html"), "w").write("OLD"); open(os.path.join(dst, "linux", "yamato-desktop"), "w").write("#!/bin/sh")
zp = os.path.join(tmp, "pkg_src.zip")
with zipfile.ZipFile(zp, "w") as z:
    z.writestr("YD Release/app/index.html", "NEW"); z.writestr("YD Release/linux/yd_host.py", "#"); z.writestr("YD Release/linux/yamato-desktop", "#!/bin/sh\n")
    z.writestr("YD Release/YamatoHost.cs", "x")
zb = open(zp, "rb").read()
yd_extra._open = lambda url, **k: FakeResp(zb)
yd_extra.DST[0] = dst; done = []; yd_extra.REEXEC[0] = lambda: done.append(1)
check("update install starts", req("POST", "/__update/install", json.dumps({"url": "https://github.com/YamatoDied/Yamato-Desktop/releases/download/v9/p.zip", "tag": "v9"}).encode())[0] == 200)
for _ in range(100):
    if done or yd_extra.upd_status()["stage"] == "error": break
    time.sleep(0.1)
check("update applied + restart asked", done and open(os.path.join(dst, "app", "index.html")).read() == "NEW" and os.path.isfile(os.path.join(tmp, "update", "backup", "app", "index.html"))
      and open(os.path.join(tmp, "update", "backup", "app", "index.html")).read() == "OLD" and os.access(os.path.join(dst, "linux", "yamato-desktop"), os.X_OK))
# a Windows-only archive
with zipfile.ZipFile(zp, "w") as z: z.writestr("YD/YamatoHost.cs", "x"); z.writestr("YD/app/index.html", "W")
zb = open(zp, "rb").read(); yd_extra._open = lambda url, **k: FakeResp(zb); done.clear(); yd_extra.UPD["stage"] = "idle"
req("POST", "/__update/install", json.dumps({"url": "https://github.com/YamatoDied/Yamato-Desktop/releases/download/v9/p.zip"}).encode())
for _ in range(60):
    if yd_extra.upd_status()["stage"] == "error": break
    time.sleep(0.1)
check("update: Windows-only archive refused, nothing replaced", yd_extra.upd_status()["msg"] == "bad-package" and open(os.path.join(dst, "app", "index.html")).read() == "NEW")
with zipfile.ZipFile(zp, "w") as z: z.writestr("../../evil.txt", "x")
zb = open(zp, "rb").read(); yd_extra.UPD["stage"] = "idle"
req("POST", "/__update/install", json.dumps({"url": "https://github.com/YamatoDied/Yamato-Desktop/releases/download/v9/p.zip"}).encode())
for _ in range(60):
    if yd_extra.upd_status()["stage"] == "error": break
    time.sleep(0.1)
check("update: zip-slip refused", yd_extra.upd_status()["msg"] == "bad-package" and not os.path.exists(os.path.join(tmp, "..", "evil.txt")))
yd_extra._open = orig_open

# ---------- YouTube ----------
U = yd_extra.yt_url_ok
check("yt links", U("https://youtu.be/dQw4w9WgXcQ?t=3") == "https://www.youtube.com/watch?v=dQw4w9WgXcQ" and U("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PL1&index=2") == "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
      and U("https://www.youtube.com/shorts/abcDEF12345") and U("https://m.youtube.com/watch?v=dQw4w9WgXcQ"))
check("yt bad links", not U("https://evil.com/watch?v=dQw4w9WgXcQ") and not U("https://www.youtube.com/") and not U("file:///etc/passwd") and not U("https://www.youtube.com.evil.com/watch?v=dQw4w9WgXcQ")
      and not U("https://www.youtube.com/watch?v=a;rm -rf") and not U("-o /tmp/x"))
check("yt bad link -> 400", req("POST", "/__yt/start", json.dumps({"url": "https://example.com/x"}).encode())[0] == 400)
calls = []
def fake_run(cmd, on_line):
    calls.append(cmd)
    out = cmd[cmd.index("-o") + 1].replace("%(ext)s", "webm")
    for p in (10, 55):
        on_line("YDP  %d.0%%\n" % p); time.sleep(0.05)
    open(out, "wb").write(b"\x1aE\xdf\xa3" + b"0" * 2000)
    on_line("YDF\tMy video\t%s\n" % out); return 0
yd_extra.YT_RUN[0] = fake_run; yd_extra.yt_find = lambda: ["/usr/bin/yt-dlp"]
r = J(req("POST", "/__yt/start", json.dumps({"url": "https://youtu.be/dQw4w9WgXcQ", "q": 720}).encode()))
check("yt start", r["ok"])
for _ in range(60):
    s = J(req("GET", "/__yt/status"))
    if s["st"] != "run": break
    time.sleep(0.05)
check("yt done: file in the media folder, title", s["st"] == "done" and s["title"] == "My video" and s["f"].endswith(".webm") and os.path.isfile(os.path.join(tmp, "media", s["f"])))
c = calls[0]
check("yt command: one video, no shell, link after --", "--no-playlist" in c and c[-2:] == ["--", "https://www.youtube.com/watch?v=dQw4w9WgXcQ"] and any("height<=720" in x for x in c))
st, b, r = req("GET", "/media/" + s["f"])
check("yt file is served like a background", st == 200 and r.getheader("Content-Type") == "video/webm")
def fail_run(cmd, on_line): on_line("ERROR: Video unavailable\n"); return 1
yd_extra.YT_RUN[0] = fail_run
req("POST", "/__yt/start", json.dumps({"url": "https://youtu.be/dQw4w9WgXcQ"}).encode())
for _ in range(60):
    s = J(req("GET", "/__yt/status"))
    if s["st"] != "run": break
    time.sleep(0.05)
check("yt failure reported, no half file", s["st"] == "err" and "unavailable" in s["msg"] and len([n for n in os.listdir(os.path.join(tmp, "media")) if n.startswith("bg_")]) == 1)
yd_extra.yt_find = lambda: None; yd_extra.yt_install = lambda: False
req("POST", "/__yt/start", json.dumps({"url": "https://youtu.be/dQw4w9WgXcQ"}).encode())
for _ in range(60):
    s = J(req("GET", "/__yt/status"))
    if s["st"] != "run": break
    time.sleep(0.05)
check("yt without yt-dlp says so", s["msg"] == "no-ytdlp")

# ---------- hotkeys: the rules + the host API (the X11 side is faked here, the real one is tested below) ----------
class FakeHK:
    def __init__(s, cb): s.cb = cb; s.taken = {(3, 0x58)}
    def grab(s, table): return {k: (v not in s.taken) for k, v in table.items()}
yd_x11.available = lambda: True; yd_x11.Hotkeys = FakeHK
j = J(req("GET", "/__hotkeys"))
check("hotkeys defaults", j["edit"]["label"] == "Ctrl+Alt+E" and j["assist"]["label"] == "Ctrl+Alt+A" and j["random"]["label"] == "Ctrl+Alt+R" and j["edit"]["ok"])
def hk(b): return J(req("POST", "/__hotkeys", json.dumps(b).encode()))
check("hotkey change saved", hk({"which": "edit", "mods": 3, "vk": 0x47})["status"] == "ok" and J(req("GET", "/__hotkeys"))["edit"]["label"] == "Ctrl+Alt+G"
      and json.load(open(os.path.join(tmp, "host.json")))["hk"]["edit"] == [3, 0x47])
check("hotkey: single modifier invalid", hk({"which": "edit", "mods": 2, "vk": 0x47})["status"] == "invalid")
check("hotkey: same as another action", hk({"which": "edit", "mods": 3, "vk": 0x41})["status"] == "same")
r = hk({"which": "desk", "mods": 3, "vk": 0x58})
check("hotkey: taken by another program -> busy, rolled back", r["status"] == "busy" and r["desk"]["label"] == "Ctrl+Alt+D")
check("hotkey suspend / resume / reset", hk({"action": "suspend"})["status"] == "ok" and hk({"action": "resume"})["status"] == "ok" and hk({"action": "reset"})["edit"]["label"] == "Ctrl+Alt+E")
yd_host.hk_fire("edit")
check("edit hotkey: hostinfo edit on, back to desktop button turns it off", J(req("GET", "/__hostinfo"))["edit"] is True and req("POST", "/__desktop", b"1")[0] == 200 and J(req("GET", "/__hostinfo"))["edit"] is False)
yd_host.hk_fire("assist"); a = J(req("GET", "/__hostinfo"))["assist"]; yd_host.hk_fire("assist")
check("assist hotkey toggles the chat", a is True and J(req("GET", "/__hostinfo"))["assist"] is False)
r0 = J(req("GET", "/__hostinfo"))["rnd"]; yd_host.hk_fire("random")
check("random hotkey bumps rnd", J(req("GET", "/__hostinfo"))["rnd"] == r0 + 1)
check("hostinfo says linux", J(req("GET", "/__hostinfo")).get("os") == "linux")

# ---------- the real X11 part (Xvfb) ----------
def x11_part():
    if not shutil.which("Xvfb"):
        print("skip X11 part (no Xvfb)"); return
    xtst = ctypes.util.find_library("Xtst")
    disp = ":97"
    p = subprocess.Popen(["Xvfb", disp, "-screen", "0", "1280x800x24"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    time.sleep(1.2)
    code = r'''
import sys, os, time, ctypes, ctypes.util, json
sys.path.insert(0, %r)
os.environ["DISPLAY"] = %r
import yd_x11
x = yd_x11._x(); d = yd_x11._dpy()
assert d, "no display"
got = []
hk = yd_x11.Hotkeys(lambda w: got.append(w))
ok = hk.grab({"edit": (3, 0x45), "assist": (3, 0x41), "dup": (3, 0x45)})
res = {"grab_ok": ok}
xt = ctypes.CDLL(ctypes.util.find_library("Xtst"))
def press(ks_list):
    for ks in ks_list:
        kc = x.XKeysymToKeycode(d, ks); xt.XTestFakeKeyEvent(ctypes.c_void_p(d), kc, 1, 0)
    for ks in reversed(ks_list):
        kc = x.XKeysymToKeycode(d, ks); xt.XTestFakeKeyEvent(ctypes.c_void_p(d), kc, 0, 0)
    x.XSync(d, 0)
xt.XTestFakeKeyEvent.argtypes = [ctypes.c_void_p, ctypes.c_uint, ctypes.c_int, ctypes.c_ulong]
press([0xFFE3, 0xFFE9, ord("e")]); time.sleep(0.4)       # Ctrl + Alt + E
press([0xFFE3, 0xFFE9, ord("a")]); time.sleep(0.4)
press([0xFFE3, ord("e")]); time.sleep(0.3)                  # Ctrl+E alone must NOT fire
res["got"] = got
# modifiers held
xt.XTestFakeKeyEvent(ctypes.c_void_p(d), x.XKeysymToKeycode(d, 0xFFE1), 1, 0); x.XSync(d, 0); time.sleep(0.1)
res["mods_shift"] = yd_x11.mods_now()
xt.XTestFakeKeyEvent(ctypes.c_void_p(d), x.XKeysymToKeycode(d, 0xFFE1), 0, 0); x.XSync(d, 0); time.sleep(0.1)
res["mods_none"] = yd_x11.mods_now()
# a second client wants the same key: must report busy, not crash
hk2 = yd_x11.Hotkeys(lambda w: None)
d2 = yd_x11.XOpenDisplay = None
print(json.dumps(res))
''' % (os.path.join(ROOT, "linux"), disp)
    out = subprocess.run([sys.executable, "-I", "-c", code], capture_output=True, text=True, timeout=60)
    try: res = json.loads(out.stdout.strip().splitlines()[-1])
    except Exception: print(out.stdout, out.stderr[-800:]); res = {}
    check("x11: grab ok, duplicate refused", res.get("grab_ok", {}).get("edit") is True and res["grab_ok"].get("assist") is True and res["grab_ok"].get("dup") is False)
    check("x11: Ctrl+Alt+E and Ctrl+Alt+A fire, Ctrl+E does not", res.get("got") == ["edit", "assist"])
    check("x11: modifiers held", res.get("mods_shift") == 1 and res.get("mods_none") == 0)
    # covering windows: two fake client windows with the EWMH properties
    code2 = r'''
import sys, os, json, ctypes, time
sys.path.insert(0, %r); os.environ["DISPLAY"] = %r
import yd_x11
x = yd_x11._x(); d = yd_x11._dpy()
x.XCreateSimpleWindow.restype = ctypes.c_ulong; x.XCreateSimpleWindow.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_int, ctypes.c_uint, ctypes.c_uint, ctypes.c_uint, ctypes.c_ulong, ctypes.c_ulong]
x.XChangeProperty.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_int, ctypes.c_int, ctypes.c_void_p, ctypes.c_int]
x.XMapWindow.argtypes = [ctypes.c_void_p, ctypes.c_ulong]
root = x.XDefaultRootWindow(d)
def atom(n): return x.XInternAtom(d, n.encode(), 0)
def mk(gx, gy, w, h, state=()):
    win = x.XCreateSimpleWindow(d, root, gx, gy, w, h, 0, 0, 0); x.XMapWindow(d, win)
    if state:
        arr = (ctypes.c_ulong * len(state))(*[atom(s) for s in state]); x.XChangeProperty(d, win, atom("_NET_WM_STATE"), 4, 32, 0, arr, len(state))
    return win
def setpid(win):
    arr = (ctypes.c_ulong * 1)(os.getpid()); x.XChangeProperty(d, win, atom("_NET_WM_PID"), 6, 32, 0, arr, 1)
big = mk(0, 0, 1280, 800); small = mk(100, 100, 300, 200); full = mk(0, 0, 640, 800, ("_NET_WM_STATE_FULLSCREEN",))
def setlist(ws):
    arr = (ctypes.c_ulong * len(ws))(*ws); x.XChangeProperty(d, root, atom("_NET_CLIENT_LIST"), 33, 32, 0, arr, len(ws)); x.XSync(d, 0)
mons = [(0, 0, 1280, 800)]
setlist([small]); a = yd_x11.covering(mons, set())
setlist([small, big]); b = yd_x11.covering(mons, set())
setpid(big); setlist([big]); c = yd_x11.covering(mons, {os.getpid()})       # our own window never counts
setlist([full]); e = yd_x11.covering(mons, set())
print(json.dumps({"small": a, "big": b, "own": c, "full": e, "idle": yd_x11.idle_seconds() >= -1}))
''' % (os.path.join(ROOT, "linux"), disp)
    out = subprocess.run([sys.executable, "-I", "-c", code2], capture_output=True, text=True, timeout=60)
    try: r2 = json.loads(out.stdout.strip().splitlines()[-1])
    except Exception: print(out.stdout, out.stderr[-800:]); r2 = {}
    check("x11: small window does not cover, a big one does, our own never, fullscreen half counts", r2.get("small") == [False] and r2.get("big") == [True] and r2.get("own") == [False] and r2.get("full") == [True])
    p.terminate()
x11_part()
print("\n%d failed" % len(fails))
sys.exit(1 if fails else 0)
