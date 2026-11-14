# Yamato Desktop - Linux, X11 helpers through ctypes (libX11 only, no Python packages):
#   * global hotkeys (XGrabKey)            -> Edit / AI chat / Play-Pause / Boss key / Random style
#   * Shift / Ctrl / Alt held right now    -> /__mods
#   * "is a window covering this monitor"  -> /__fs (the wallpaper sleeps under a maximized / fullscreen window)
#   * keyboard / mouse idle time (libXss)  -> AFK mode
# Works on X11 and on XWayland (the window runs through XWayland, see yd_window.py). A native Wayland session
# only gives hotkeys while an XWayland window has focus: that is a limit of Wayland, not of this file.
# Every function fails soft (returns "nothing") when there is no display or no libX11.
import ctypes, ctypes.util, os, threading, time

_lib = [None]; _tried = [False]
DPY = [None]; LOCK = threading.RLock()

def _x():
    if _tried[0]: return _lib[0]
    _tried[0] = True
    if not os.environ.get("DISPLAY"): return None
    name = ctypes.util.find_library("X11")
    if not name: return None
    try:
        x = ctypes.CDLL(name)
        x.XOpenDisplay.restype = ctypes.c_void_p; x.XOpenDisplay.argtypes = [ctypes.c_char_p]
        x.XDefaultRootWindow.restype = ctypes.c_ulong; x.XDefaultRootWindow.argtypes = [ctypes.c_void_p]
        x.XKeysymToKeycode.restype = ctypes.c_ubyte; x.XKeysymToKeycode.argtypes = [ctypes.c_void_p, ctypes.c_ulong]
        x.XGrabKey.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_uint, ctypes.c_ulong, ctypes.c_int, ctypes.c_int, ctypes.c_int]
        x.XUngrabKey.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_uint, ctypes.c_ulong]
        x.XPending.argtypes = [ctypes.c_void_p]
        x.XNextEvent.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
        x.XSync.argtypes = [ctypes.c_void_p, ctypes.c_int]
        x.XInternAtom.restype = ctypes.c_ulong; x.XInternAtom.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int]
        x.XGetWindowProperty.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_long, ctypes.c_long, ctypes.c_int, ctypes.c_ulong,
                                         ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_ulong),
                                         ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_void_p)]
        x.XFree.argtypes = [ctypes.c_void_p]
        x.XQueryPointer.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_ulong),
                                    ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int),
                                    ctypes.POINTER(ctypes.c_uint)]
        x.XGetGeometry.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int),
                                   ctypes.POINTER(ctypes.c_uint), ctypes.POINTER(ctypes.c_uint), ctypes.POINTER(ctypes.c_uint), ctypes.POINTER(ctypes.c_uint)]
        x.XTranslateCoordinates.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_int, ctypes.c_int,
                                            ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_ulong)]
        x.XSetErrorHandler.argtypes = [ctypes.c_void_p]
        # a failed XGrabKey (key taken by someone else) must not kill the process: the default handler calls exit()
        ERR = ctypes.CFUNCTYPE(ctypes.c_int, ctypes.c_void_p, ctypes.c_void_p)
        _lib.append(ERR(_on_error)); x.XSetErrorHandler(_lib[-1])
        _lib[0] = x
    except Exception:
        _lib[0] = None
    return _lib[0]

def set_window_type(wid, kind):
    """Set _NET_WM_WINDOW_TYPE of a window to DESKTOP or NORMAL. Call it BEFORE the window is shown (the window manager
    reads the type when the window is mapped); calling it again afterwards helps on managers that watch the property.
    This is what makes "under all windows" work on GNOME / XFCE, where the plain "below" hint is not enough. Returns True if sent."""
    x = _x(); d = _dpy()
    if not x or not d or not wid: return False
    try:
        x.XChangeProperty.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_ulong, ctypes.c_int, ctypes.c_int,
                                      ctypes.c_void_p, ctypes.c_int]
        x.XFlush.argtypes = [ctypes.c_void_p]
        with LOCK:
            prop = x.XInternAtom(d, b"_NET_WM_WINDOW_TYPE", 0)
            val = x.XInternAtom(d, b"_NET_WM_WINDOW_TYPE_DESKTOP" if kind == "DESKTOP" else b"_NET_WM_WINDOW_TYPE_NORMAL", 0)
            arr = (ctypes.c_long * 1)(val)                       # format 32 = array of C long
            GRAB_ERR[0] = 0
            x.XChangeProperty(d, int(wid), prop, 4, 32, 0, ctypes.cast(arr, ctypes.c_void_p), 1)     # 4 = XA_ATOM, 0 = PropModeReplace
            x.XSync(d, 0)
            return GRAB_ERR[0] == 0
    except Exception:
        return False

GRAB_ERR = [0]
def _on_error(d, e):
    GRAB_ERR[0] += 1
    return 0

def _dpy():
    x = _x()
    if not x: return None
    if DPY[0] is None:
        DPY[0] = x.XOpenDisplay(None)
    return DPY[0]

def available():
    return _dpy() is not None

# ---- Windows virtual-key codes (what the page sends) -> X keysyms ----
def vk_to_keysym(vk):
    if 0x41 <= vk <= 0x5A: return vk + 0x20
    if 0x30 <= vk <= 0x39: return vk
    if 0x60 <= vk <= 0x69: return 0xFFB0 + (vk - 0x60)
    if 0x70 <= vk <= 0x87: return 0xFFBE + (vk - 0x70)
    m = {0x20: 0x20, 0x0D: 0xFF0D, 0x09: 0xFF09, 0x08: 0xFF08, 0x2D: 0xFF63, 0x2E: 0xFFFF, 0x24: 0xFF50, 0x23: 0xFF57, 0x21: 0xFF55, 0x22: 0xFF56,
         0x25: 0xFF51, 0x26: 0xFF52, 0x27: 0xFF53, 0x28: 0xFF54, 0x13: 0xFF13, 0x2C: 0xFF61, 0x91: 0xFF14,
         0xC0: 0x60, 0xBD: 0x2D, 0xBB: 0x3D, 0xDB: 0x5B, 0xDD: 0x5D, 0xDC: 0x5C, 0xBA: 0x3B, 0xDE: 0x27, 0xBC: 0x2C, 0xBE: 0x2E, 0xBF: 0x2F,
         0x6A: 0xFFAA, 0x6B: 0xFFAB, 0x6D: 0xFFAD, 0x6E: 0xFFAE, 0x6F: 0xFFAF}
    return m.get(vk, 0)

def mods_to_x(m):   # page bits: Alt 1, Ctrl 2, Shift 4, Win 8  ->  X masks: Shift 1, Ctrl 4, Mod1 8, Mod4 0x40
    return (1 if m & 4 else 0) | (4 if m & 2 else 0) | (8 if m & 1 else 0) | (0x40 if m & 8 else 0)

_EXTRA = (0, 2, 0x10, 0x12)     # Caps Lock / Num Lock must not break a hotkey

class Hotkeys:
    """grab(which -> (mods, vk)); callback(which) runs on the listener thread. grab() returns {which: ok}."""
    def __init__(self, cb):
        self.cb = cb; self.keys = {}; self.thread = None; self.stop = False

    def grab(self, table):
        d = _dpy(); x = _x()
        if not d:
            return {k: False for k in table}
        with LOCK:
            root = x.XDefaultRootWindow(d)
            for (kc, xm) in list(self.keys.keys()):
                for ex in _EXTRA: x.XUngrabKey(d, kc, xm | ex, root)
            self.keys = {}; ok = {}
            for which, (mods, vk) in table.items():
                ks = vk_to_keysym(vk); kc = x.XKeysymToKeycode(d, ks) if ks else 0
                if not kc: ok[which] = False; continue
                xm = mods_to_x(mods)
                if (kc, xm) in self.keys: ok[which] = False; continue
                GRAB_ERR[0] = 0
                for ex in _EXTRA: x.XGrabKey(d, kc, xm | ex, root, 0, 1, 1)
                x.XSync(d, 0)
                if GRAB_ERR[0]:          # BadAccess: another program owns this combination
                    for ex in _EXTRA: x.XUngrabKey(d, kc, xm | ex, root)
                    ok[which] = False; continue
                self.keys[(kc, xm)] = which; ok[which] = True
        if not self.thread:
            self.thread = threading.Thread(target=self.loop, daemon=True); self.thread.start()
        return ok

    def loop(self):
        d = _dpy(); x = _x(); buf = ctypes.create_string_buffer(192)
        last = {}
        while not self.stop:
            try:
                with LOCK:
                    n = x.XPending(d)
                    ev = []
                    while n > 0:
                        x.XNextEvent(d, buf); n -= 1
                        # XKeyEvent: type at 0; state at offset 80, keycode at 84 on 64-bit
                        if ctypes.c_int.from_buffer(buf, 0).value == 2:
                            ev.append((ctypes.c_uint.from_buffer(buf, 84).value, ctypes.c_uint.from_buffer(buf, 80).value & 0x4D))
                for kc, st in ev:
                    which = self.keys.get((kc, st))
                    if which and time.time() - last.get(which, 0) > 0.25:
                        last[which] = time.time()
                        try: self.cb(which)
                        except Exception: pass
            except Exception:
                pass
            time.sleep(0.03)

def label(mods, vk):
    s = ("Ctrl+" if mods & 2 else "") + ("Alt+" if mods & 1 else "") + ("Shift+" if mods & 4 else "") + ("Win+" if mods & 8 else "")
    if 0x41 <= vk <= 0x5A or 0x30 <= vk <= 0x39: k = chr(vk)
    elif 0x60 <= vk <= 0x69: k = "Num%d" % (vk - 0x60)
    elif 0x70 <= vk <= 0x87: k = "F%d" % (vk - 0x6F)
    else:
        k = {0xC0: "`", 0xBD: "-", 0xBB: "=", 0xDB: "[", 0xDD: "]", 0xDC: "\\", 0xBA: ";", 0xDE: "'", 0xBC: ",", 0xBE: ".", 0xBF: "/",
             0x20: "Space", 0x0D: "Enter", 0x09: "Tab", 0x08: "Back", 0x2D: "Insert", 0x2E: "Delete", 0x24: "Home", 0x23: "End", 0x21: "PageUp",
             0x22: "Next", 0x25: "Left", 0x26: "Up", 0x27: "Right", 0x28: "Down", 0x13: "Pause", 0x2C: "PrintScreen", 0x91: "Scroll"}.get(vk, "VK%d" % vk)
    return s + k

def valid(mods, vk):
    if mods & 0xF == 0 or mods & ~0xF: return False
    if bin(mods).count("1") < 2 and not mods & 8: return False   # a lone Ctrl / Alt / Shift would hijack ordinary shortcuts
    return vk_to_keysym(vk) != 0

# ---- modifiers held now ----
def mods_now():
    d = _dpy(); x = _x()
    if not d: return 0
    try:
        with LOCK:
            r = ctypes.c_ulong(); c = ctypes.c_ulong(); a = [ctypes.c_int() for _ in range(4)]; m = ctypes.c_uint()
            x.XQueryPointer(d, x.XDefaultRootWindow(d), ctypes.byref(r), ctypes.byref(c), *[ctypes.byref(v) for v in a], ctypes.byref(m))
        return (1 if m.value & 1 else 0) | (2 if m.value & 4 else 0) | (4 if m.value & 8 else 0)   # page bits: Shift 1, Ctrl 2, Alt 4
    except Exception:
        return 0

# ---- windows: which one covers a monitor ----
def _prop(d, win, name, typ=0, length=4096):
    x = _x(); a = x.XInternAtom(d, name.encode(), 1)
    if not a: return None, 0
    t = ctypes.c_ulong(); f = ctypes.c_int(); n = ctypes.c_ulong(); after = ctypes.c_ulong(); data = ctypes.c_void_p()
    if x.XGetWindowProperty(d, win, a, 0, length, 0, typ, ctypes.byref(t), ctypes.byref(f), ctypes.byref(n), ctypes.byref(after), ctypes.byref(data)) != 0 or not data.value:
        return None, 0
    try:
        if f.value == 32: vals = [ctypes.c_ulong.from_address(data.value + 8 * i).value for i in range(n.value)]
        elif f.value == 8: vals = ctypes.string_at(data.value, n.value)
        else: vals = None
    finally:
        x.XFree(data)
    return vals, f.value

def _atom_name_set(d, names):
    x = _x(); return {n: x.XInternAtom(d, n.encode(), 0) for n in names}

def covering(mons, own_pids):
    """mons = [(x, y, w, h)]. Returns a list of bools: is this monitor covered by a normal window (maximized / fullscreen / as big as the screen)."""
    d = _dpy(); x = _x(); out = [False] * len(mons)
    if not d or not mons: return out
    try:
        with LOCK:
            root = x.XDefaultRootWindow(d)
            wins, _ = _prop(d, root, "_NET_CLIENT_LIST", 33)   # XA_WINDOW
            if not wins: return out
            cur, _ = _prop(d, root, "_NET_CURRENT_DESKTOP", 6)
            cur = cur[0] if cur else None
            at = _atom_name_set(d, ["_NET_WM_STATE_HIDDEN", "_NET_WM_STATE_FULLSCREEN", "_NET_WM_STATE_MAXIMIZED_VERT", "_NET_WM_STATE_MAXIMIZED_HORZ",
                                    "_NET_WM_WINDOW_TYPE_NORMAL", "_NET_WM_STATE_BELOW", "_NET_WM_STATE_SKIP_TASKBAR"])
            for w in wins:
                st, _ = _prop(d, w, "_NET_WM_STATE", 4)
                st = set(st or [])
                if at["_NET_WM_STATE_HIDDEN"] in st or at["_NET_WM_STATE_BELOW"] in st: continue
                pid, _ = _prop(d, w, "_NET_WM_PID", 6)
                if pid and pid[0] in own_pids: continue
                ds, _ = _prop(d, w, "_NET_WM_DESKTOP", 6)
                if ds and cur is not None and ds[0] not in (cur, 0xFFFFFFFF): continue
                ty, _ = _prop(d, w, "_NET_WM_WINDOW_TYPE", 4)
                if ty and at["_NET_WM_WINDOW_TYPE_NORMAL"] not in ty: continue      # desktop, dock, menu, splash ...
                rr = ctypes.c_ulong(); gx = ctypes.c_int(); gy = ctypes.c_int(); gw = ctypes.c_uint(); gh = ctypes.c_uint(); bw = ctypes.c_uint(); dp = ctypes.c_uint()
                if not x.XGetGeometry(d, w, ctypes.byref(rr), ctypes.byref(gx), ctypes.byref(gy), ctypes.byref(gw), ctypes.byref(gh), ctypes.byref(bw), ctypes.byref(dp)): continue
                tx = ctypes.c_int(); ty2 = ctypes.c_int(); ch = ctypes.c_ulong()
                x.XTranslateCoordinates(d, w, root, 0, 0, ctypes.byref(tx), ctypes.byref(ty2), ctypes.byref(ch))
                full = at["_NET_WM_STATE_FULLSCREEN"] in st or (at["_NET_WM_STATE_MAXIMIZED_VERT"] in st and at["_NET_WM_STATE_MAXIMIZED_HORZ"] in st)
                for i, (mx, my, mw, mh) in enumerate(mons):
                    ox = max(0, min(tx.value + gw.value, mx + mw) - max(tx.value, mx)); oy = max(0, min(ty2.value + gh.value, my + mh) - max(ty2.value, my))
                    if ox * oy >= 0.9 * mw * mh or (full and ox * oy >= 0.5 * mw * mh): out[i] = True
    except Exception:
        pass
    return out

# ---- idle time ----
_xss = [None]
def idle_seconds():
    d = _dpy(); x = _x()
    if not d: return -1.0
    try:
        if _xss[0] is None:
            nm = ctypes.util.find_library("Xss")
            if not nm: _xss[0] = False
            else:
                s = ctypes.CDLL(nm)
                class Info(ctypes.Structure):
                    _fields_ = [("window", ctypes.c_ulong), ("state", ctypes.c_int), ("kind", ctypes.c_int), ("til_or_since", ctypes.c_ulong), ("idle", ctypes.c_ulong), ("eventMask", ctypes.c_ulong)]
                s.XScreenSaverAllocInfo.restype = ctypes.POINTER(Info)
                s.XScreenSaverQueryInfo.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_void_p]
                _xss[0] = (s, s.XScreenSaverAllocInfo())
        if not _xss[0]: return -1.0
        s, info = _xss[0]
        with LOCK:
            if not s.XScreenSaverQueryInfo(d, x.XDefaultRootWindow(d), info): return -1.0
        return info.contents.idle / 1000.0
    except Exception:
        return -1.0
