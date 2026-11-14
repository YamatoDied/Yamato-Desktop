# Test of part 2 (stability): linux/yd_safe.py (crash guard), the restart loop of linux/yamato-desktop, and the window type in yd_x11.py.
# Run: python3 extras/tests/test_linux_stage5.py   (the X11 part needs Xvfb; it is skipped when they are missing)
import os, sys, json, time, shutil, tempfile, subprocess, signal
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LIN = os.path.join(ROOT, "linux")
fails = []
def check(name, cond):
    print(("ok   " if cond else "FAIL ") + name)
    if not cond: fails.append(name)

# ---------- yd_safe: the decisions ----------
data = tempfile.mkdtemp(); os.environ["YD_DATA_DIR"] = data
os.environ.pop("YD_SAFE", None); os.environ["YD_BACKOFF_MAX"] = "30"
sys.path.insert(0, LIN)
import yd_safe
check("fresh start: safe mode off", not yd_safe.safe_on())
r1 = yd_safe.record_crash(1000.0)
check("1st crash: wait 1 s, still normal mode", r1["n"] == 1 and r1["wait"] == 1 and not r1["safe"] and not r1["give_up"])
r2 = yd_safe.record_crash(1010.0)
check("2nd crash in 10 min: wait 2 s, safe mode ON", r2["n"] == 2 and r2["wait"] == 2 and r2["safe"])
check("safe flag survives (saved on disk)", yd_safe.safe_on() and yd_safe.load()["auto"])
for i in range(3): r = yd_safe.record_crash(1020.0 + i)
check("5th crash: wait 16 s, not giving up yet", r["n"] == 5 and r["wait"] == 16 and not r["give_up"])
r6 = yd_safe.record_crash(1030.0)
check("6th crash: give up (browser mode), wait capped at 30", r6["give_up"] and r6["wait"] <= 30)
r = yd_safe.record_crash(1030.0 + yd_safe.WINDOW + 5)
check("old crashes are forgotten after 10 min", r["n"] == 1 and r["wait"] == 1)
yd_safe.record_ok(); check("record_ok clears the list", yd_safe.load()["crashes"] == [])
yd_safe.record_crash(5000.0); yd_safe.record_ok(5000.0 + 60)
check("record_ok keeps a crash that is younger than 2 min", len(yd_safe.load()["crashes"]) == 1)
r = yd_safe.record_crash(5000.0 + 121)
check("page crashing every minute: 2nd crash still switches safe mode on", r["n"] == 2 and r["safe"])
yd_safe.record_ok(5000.0 + 121 + yd_safe.STABLE + 1); check("record_ok clears them once they are old", yd_safe.load()["crashes"] == [])
yd_safe.set_safe(False)
yd_safe.set_safe(False); check("--safe off turns it off", not yd_safe.safe_on() and not yd_safe.load()["auto"])
os.environ["YD_SAFE"] = "1"; check("YD_SAFE=1 forces it on for one run", yd_safe.safe_on())
yd_safe.set_safe(True); os.environ["YD_SAFE"] = "0"; check("YD_SAFE=0 forces it off", not yd_safe.safe_on()); os.environ.pop("YD_SAFE")
check("saved 'on' is used without the variable", yd_safe.safe_on())
f = yd_safe.flags(True)
check("safe flags: no GPU, no blocklist override", "--disable-gpu" in f and "--ignore-gpu-blocklist" not in f and "--enable-gpu-rasterization" not in f)
f = yd_safe.flags(False)
check("normal flags unchanged", "--ignore-gpu-blocklist" in f and "--enable-gpu-rasterization" in f and "--disable-gpu" not in f)
open(os.path.join(data, "yd-crash.json"), "w").write("{broken"); check("broken state file does not crash it", yd_safe.load()["crashes"] == [] and not yd_safe.safe_on())
out = subprocess.run([sys.executable, "-I", os.path.join(LIN, "yd_safe.py"), "status"], capture_output=True, text=True, env=dict(os.environ)).stdout
check("CLI status prints", "safe mode:" in out)

# ---------- launcher: a window that keeps crashing ----------
def sandbox(window_py, browser_py):
    d = tempfile.mkdtemp(prefix="YD Release "); L = os.path.join(d, "linux"); os.makedirs(L)
    shutil.copy(os.path.join(LIN, "yamato-desktop"), L); shutil.copy(os.path.join(LIN, "yd_safe.py"), L)
    open(os.path.join(L, "yd_window.py"), "w").write(window_py)
    open(os.path.join(L, "yd_browser.py"), "w").write(browser_py)
    os.chmod(os.path.join(L, "yamato-desktop"), 0o755)
    home = os.path.join(d, "home"); os.makedirs(home)
    env = dict(os.environ, HOME=home, XDG_DATA_HOME=os.path.join(home, "d"), YD_BACKOFF_MAX="0", PATH=os.environ["PATH"])
    env.pop("YD_DATA_DIR", None); env.pop("YD_SAFE", None)
    return L, env, os.path.join(home, "d", "YamatoDesktop")
# a stand-in for the Qt window: counts its starts, remembers whether safe mode was on, then dies by SIGSEGV
STUB = '''import os, sys, signal
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import yd_safe
d = os.environ["XDG_DATA_HOME"]
open(os.path.join(d, "starts.txt"), "a").write("safe=%d\\n" % (1 if yd_safe.safe_on() else 0))
sys.stderr.write("QWebEngine: GPU process crashed\\n")
os.kill(os.getpid(), signal.SIGSEGV)
'''
BROWSER = 'import os; open(os.path.join(os.environ["XDG_DATA_HOME"], "browser.txt"), "w").write("browser mode")\n'
L, env, DATA = sandbox(STUB, BROWSER)
os.makedirs(os.path.dirname(DATA), exist_ok=True)
# python needs the stub to import PySide6 successfully for the launcher's step 1: fake a PySide6 package
fake = os.path.join(os.path.dirname(L), "fakepy", "PySide6"); os.makedirs(fake)
open(os.path.join(fake, "__init__.py"), "w").write("__version__='0'\n"); open(os.path.join(fake, "QtWebEngineWidgets.py"), "w").write("")
env["PYTHONPATH"] = os.path.dirname(fake)
t = time.time()
p = subprocess.run([os.path.join(L, "yamato-desktop")], env=env, capture_output=True, text=True, timeout=90)
starts = open(os.path.join(os.path.dirname(DATA), "starts.txt")).read().split()
check("launcher restarted the crashing window %d times, then gave up" % len(starts), len(starts) == 6)
check("1st start normal, 2nd normal, from the 3rd start safe mode is ON", starts[:2] == ["safe=0", "safe=0"] and all(x == "safe=1" for x in starts[2:]))
check("after giving up the browser mode was started", os.path.exists(os.path.join(os.path.dirname(DATA), "browser.txt")))
log = open(os.path.join(DATA, "yd-launch.log")).read()
check("log says crash number, safe mode and give-up", "crash #1" in log and "Safe mode is ON" in log and "keeps crashing" in log.replace("Too many crashes", "keeps crashing"))

# a GPU crash with a harmless xcb warning above it must NOT be taken for a missing library
STUB3 = 'import os, sys, signal\nsys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))\nimport yd_safe\nopen(os.path.join(os.environ["XDG_DATA_HOME"], "starts.txt"), "a").write("safe=%d\\n" % (1 if yd_safe.safe_on() else 0))\nsys.stderr.write("qt.qpa.xcb: QXcbConnection: XCB error: 3 (BadWindow), sequence: 1, resource id: 7\\n")\nos.kill(os.getpid(), signal.SIGSEGV)\n'
L, env, DATA = sandbox(STUB3, BROWSER); env["PYTHONPATH"] = os.path.dirname(fake); os.makedirs(os.path.dirname(DATA), exist_ok=True)
subprocess.run([os.path.join(L, "yamato-desktop")], env=env, capture_output=True, text=True, timeout=90)
st = open(os.path.join(os.path.dirname(DATA), "starts.txt")).read().split()
check("xcb warning + crash: restarted %d times (not sent to the browser at once), safe mode from the 3rd" % len(st), len(st) == 6 and st[2:] == ["safe=1"] * 4)

# a window that dies at once because of a missing library goes to the browser WITHOUT looping
STUB2 = 'import os, sys\nopen(os.path.join(os.environ["XDG_DATA_HOME"], "starts.txt"), "a").write("x\\n")\nsys.stderr.write("qt.qpa.plugin: Could not load the Qt platform plugin xcb\\n")\nsys.exit(134)\n'
L, env, DATA = sandbox(STUB2, BROWSER); env["PYTHONPATH"] = os.path.dirname(fake)
subprocess.run([os.path.join(L, "yamato-desktop")], env=env, capture_output=True, text=True, timeout=60)
check("missing xcb plugin: ONE start, then browser mode (no crash loop)", open(os.path.join(os.path.dirname(DATA), "starts.txt")).read().split() == ["x"] and os.path.exists(os.path.join(os.path.dirname(DATA), "browser.txt")))

# a normal exit (code 0) and an "already running" exit are not crashes
L, env, DATA = sandbox("import sys; sys.exit(0)\n", BROWSER); env["PYTHONPATH"] = os.path.dirname(fake)
p = subprocess.run([os.path.join(L, "yamato-desktop")], env=env, capture_output=True, text=True, timeout=30)
check("exit 0: launcher ends with 0, no browser", p.returncode == 0 and not os.path.exists(os.path.join(os.path.dirname(DATA), "browser.txt")))
L, env, DATA = sandbox("import sys; sys.exit('Yamato Desktop is already running')\n", BROWSER); env["PYTHONPATH"] = os.path.dirname(fake)
p = subprocess.run([os.path.join(L, "yamato-desktop")], env=env, capture_output=True, text=True, timeout=30)
check("already running: quiet exit 0", p.returncode == 0 and not os.path.exists(os.path.join(os.path.dirname(DATA), "browser.txt")))
p = subprocess.run([os.path.join(L, "yamato-desktop"), "--safe", "on"], env=env, capture_output=True, text=True)
p2 = subprocess.run([os.path.join(L, "yamato-desktop"), "--safe", "status"], env=env, capture_output=True, text=True)
check("--safe on / status through the launcher", "ON" in p2.stdout)
p3 = subprocess.run([os.path.join(L, "yamato-desktop"), "--diag"], env=env, capture_output=True, text=True)
check("--diag shows safe mode and window type", "safe:" in p3.stdout and "wintype:" in p3.stdout)

# ---------- window type through X11 (Xvfb) ----------
if shutil.which("Xvfb"):
    import ctypes
    xv = subprocess.Popen(["Xvfb", ":97", "-screen", "0", "800x600x24"], stderr=subprocess.DEVNULL); time.sleep(1.5)
    os.environ["DISPLAY"] = ":97"
    import yd_x11
    x = yd_x11._x(); d = yd_x11._dpy()
    x.XCreateSimpleWindow.restype = ctypes.c_ulong
    x.XCreateSimpleWindow.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_int, ctypes.c_uint, ctypes.c_uint, ctypes.c_uint, ctypes.c_ulong, ctypes.c_ulong]
    w = x.XCreateSimpleWindow(d, x.XDefaultRootWindow(d), 0, 0, 100, 100, 0, 0, 0)
    def ty():
        v, _ = yd_x11._prop(d, w, "_NET_WM_WINDOW_TYPE", 4)
        names = {x.XInternAtom(d, n.encode(), 0): n for n in ("_NET_WM_WINDOW_TYPE_DESKTOP", "_NET_WM_WINDOW_TYPE_NORMAL")}
        return " ".join(names.get(a, "?") for a in (v or []))
    check("set_window_type DESKTOP", yd_x11.set_window_type(w, "DESKTOP") and "_NET_WM_WINDOW_TYPE_DESKTOP" in ty())
    check("set_window_type NORMAL (edit mode)", yd_x11.set_window_type(w, "NORMAL") and "_NET_WM_WINDOW_TYPE_NORMAL" in ty() and "DESKTOP" not in ty())
    check("bad window id does not crash", yd_x11.set_window_type(0, "DESKTOP") is False)
    yd_x11.set_window_type(123456789, "DESKTOP"); check("nonexistent window does not crash", True)
    xv.terminate()
else:
    print("skip X11 window type test (no Xvfb / xprop)")
print("\n%d failed" % len(fails) if fails else "\nall passed")
sys.exit(1 if fails else 0)
