#!/usr/bin/env python3
# Yamato Desktop - Linux window (stage 2). Starts the backend (yd_host.py) in this process and shows the page
# as a borderless window under all other windows, one per screen, with a tray icon.
# Needs PySide6 (Qt 6 WebEngine = Chromium, the same engine family as Edge on Windows). Written for KDE Plasma.
import os, sys, time, shutil, subprocess, threading

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import yd_host, yd_safe, yd_x11

# --- environment BEFORE Qt starts -------------------------------------------------------------------
# Wayland: a normal Qt window cannot put itself below the others, so by default we run through XWayland (xcb), where
# "stays on bottom" works. YD_PLATFORM=wayland tries native Wayland (no layering, only for tests).
if not os.environ.get("QT_QPA_PLATFORM") and os.environ.get("DISPLAY") and os.environ.get("YD_PLATFORM") != "wayland":
    os.environ["QT_QPA_PLATFORM"] = "xcb"
SAFE = yd_safe.safe_on()                    # safe mode = no GPU (YD_SAFE=1, --safe on, tray item, or switched on after repeated crashes)
flags = yd_safe.flags(SAFE)
if not SAFE and yd_host.conf_get().get("gpu", True) is False:
    flags.append("--disable-gpu")            # /__gpu switch off (same meaning as on Windows; applies after a restart)
os.environ["QTWEBENGINE_CHROMIUM_FLAGS"] = (os.environ.get("QTWEBENGINE_CHROMIUM_FLAGS", "") + " " + " ".join(flags)).strip()

try:
    from PySide6.QtCore import Qt, QTimer, QUrl, QLockFile
    from PySide6.QtGui import QIcon, QAction, QColor
    from PySide6.QtWidgets import QApplication, QSystemTrayIcon, QMenu, QMainWindow
    from PySide6.QtWebEngineWidgets import QWebEngineView
    from PySide6.QtWebEngineCore import QWebEngineSettings, QWebEnginePage, QWebEngineProfile
except ImportError as e:
    sys.exit("PySide6 is missing (%s). Run linux/install.sh or: pip install PySide6" % e)

ICON = os.path.join(os.path.dirname(HERE), "extras", "icon.png")
if not os.path.exists(ICON): ICON = os.path.join(os.path.dirname(HERE), "extras", "icon.ico")

def window_type():
    """"desktop" = ask the window manager for _NET_WM_WINDOW_TYPE_DESKTOP (works on GNOME, XFCE, Cinnamon ...),
    "normal" = only the "below" hint (what already worked on KDE). YD_WINTYPE=desktop|normal|auto overrides; auto = desktop except on KDE."""
    if os.environ.get("QT_QPA_PLATFORM") != "xcb": return "normal"
    w = os.environ.get("YD_WINTYPE", "auto").lower()
    if w in ("desktop", "normal"): return w
    return "normal" if "KDE" in os.environ.get("XDG_CURRENT_DESKTOP", "").upper() else "desktop"
WINTYPE = window_type()

class Wall(QMainWindow):
    def __init__(self, screen, idx, base, profile):
        super().__init__()
        self.idx = idx
        self.setWindowTitle("Yamato Desktop")
        self.setWindowFlags(Qt.WindowType.FramelessWindowHint | Qt.WindowType.WindowStaysOnBottomHint)
        self.setScreen(screen)
        self.setGeometry(screen.geometry())
        page = QWebEnginePage(profile, self)
        page.setBackgroundColor(QColor("#05070d"))
        st = page.settings()
        st.setAttribute(QWebEngineSettings.WebAttribute.PlaybackRequiresUserGesture, False)
        st.setAttribute(QWebEngineSettings.WebAttribute.WebGLEnabled, True)
        st.setAttribute(QWebEngineSettings.WebAttribute.LocalStorageEnabled, True)
        st.setAttribute(QWebEngineSettings.WebAttribute.JavascriptCanAccessClipboard, True)
        # the microphone is needed for the voice input of the AI chat: allowed ONLY for our own local page, nothing else (camera, location ... stay refused)
        def perm(*a):
            try:
                if len(a) == 1:      # Qt >= 6.8: permissionRequested(QWebEnginePermission)
                    pr = a[0]
                    if pr.permissionType() == pr.PermissionType.MediaAudioCapture and pr.origin().host() == "127.0.0.1": pr.grant()
                    else: pr.deny()
                else:                # older Qt: featurePermissionRequested(url, feature)
                    url, feat = a
                    ok = feat == QWebEnginePage.Feature.MediaAudioCapture and url.host() == "127.0.0.1"
                    page.setFeaturePermission(url, feat, QWebEnginePage.PermissionPolicy.PermissionGrantedByUser if ok else QWebEnginePage.PermissionPolicy.PermissionDeniedByUser)
            except Exception:
                pass
        try: page.permissionRequested.connect(perm)
        except AttributeError: page.featurePermissionRequested.connect(perm)
        page.renderProcessTerminated.connect(lambda *a: APP[0].on_render_crash(self, *(a[:1])) if APP[0] else QTimer.singleShot(1000, self.reload))
        self.view = QWebEngineView(self)
        self.view.setPage(page)
        self.setCentralWidget(self.view)
        self.url = QUrl("%s?mon=%d" % (base, idx))
        self.view.load(self.url)

    def reload(self):
        self.view.load(self.url)

    def set_type(self):
        # the window type must be set while the window exists but is not shown yet; winId() creates the native window
        if WINTYPE == "desktop":
            yd_x11.set_window_type(int(self.winId()), "NORMAL" if self.up else "DESKTOP")

    def place(self):
        self.up = False
        self.set_type()
        self.show()
        QTimer.singleShot(400, self.x11_tweaks)
        QTimer.singleShot(1500, self.set_type)     # some window managers only notice the property after the first paint

    def raise_up(self, on):
        # Edit mode / AI chat / a field that needs the keyboard: the window comes ABOVE the programs, afterwards it goes back under them
        if on == self.up: return
        self.up = on
        self.setWindowFlag(Qt.WindowType.WindowStaysOnBottomHint, not on)
        self.setWindowFlag(Qt.WindowType.WindowStaysOnTopHint, on)
        self.set_type()
        self.show()
        if on:
            self.raise_(); self.activateWindow(); self.view.setFocus()
        QTimer.singleShot(150, self.x11_tweaks)

    def x11_tweaks(self):
        self.set_type()
        # below + no taskbar / pager + on all desktops; wmctrl is optional, the Qt flag already asks for "below"
        if os.environ.get("QT_QPA_PLATFORM") == "xcb" and shutil.which("wmctrl"):
            try:
                wid = hex(int(self.winId()))
                subprocess.run(["wmctrl", "-i", "-r", wid, "-b", ("remove,below" if self.up else "remove,above")], timeout=3, capture_output=True)
                subprocess.run(["wmctrl", "-i", "-r", wid, "-b", ("add,above" if self.up else "add,below") + ",skip_taskbar,skip_pager,sticky"],
                               timeout=3, capture_output=True)
            except Exception:
                pass

APP = [None]

class App:
    def __init__(self):
        APP[0] = self
        self.crash_t = []          # render-process crashes of this run
        self.last_crash = [0.0, None]
        self.qa = QApplication(sys.argv)
        self.qa.setApplicationName("yamato-desktop")
        self.qa.setDesktopFileName("yamato-desktop")
        self.qa.setQuitOnLastWindowClosed(False)
        os.makedirs(yd_host.DATA_DIR, exist_ok=True)
        self.lock = QLockFile(os.path.join(yd_host.DATA_DIR, "yd.lock"))
        self.lock.setStaleLockTime(0)
        if not self.lock.tryLock(200):
            sys.exit("Yamato Desktop is already running")
        yd_host.yd_extra.REEXEC[0] = lambda: yd_host.bump("reexec")
        self.srv, self.port = yd_host.start()
        threading.Thread(target=yd_host.hk_apply, daemon=True).start()
        threading.Thread(target=self.srv.serve_forever, daemon=True).start()
        yd_host.log("yd-diag.log", "window: %s, platform %s, port %d" % (yd_host.APP_VERSION, os.environ.get("QT_QPA_PLATFORM", "default"), self.port))
        self.base = "http://127.0.0.1:%d/" % self.port
        self.profile = QWebEngineProfile("yamato", self.qa)
        self.profile.setPersistentStoragePath(os.path.join(yd_host.DATA_DIR, "profile"))
        self.profile.setCachePath(os.path.join(yd_host.DATA_DIR, "profile", "cache"))
        self.walls = []
        self.seen = dict(yd_host.EVENTS)
        self.build()
        self.qa.screenAdded.connect(lambda s: QTimer.singleShot(800, self.build))
        self.qa.screenRemoved.connect(lambda s: QTimer.singleShot(800, self.build))
        self.tray()
        t = QTimer(self.qa); t.timeout.connect(self.poll); t.start(400)
        QTimer.singleShot(yd_safe.STABLE * 1000, yd_safe.record_ok)      # running fine for 2 minutes: forget old crashes
        if SAFE: yd_host.log("yd-diag.log", "SAFE MODE: GPU is off (YD_SAFE / --safe on / after crashes). Leave it with: yamato-desktop --safe off")
        yd_host.log("yd-diag.log", "window type: %s" % WINTYPE)

    def build(self):
        for w in self.walls:
            w.close(); w.deleteLater()
        self.walls = []
        prim = self.qa.primaryScreen()
        order = [prim] + [s for s in self.qa.screens() if s is not prim]     # monitor 0 = primary, like on Windows
        for i, s in enumerate(order):
            w = Wall(s, i, self.base, self.profile); self.walls.append(w); w.place()
        g = [s.geometry() for s in order]
        yd_host.MONS[:] = [(r.x(), r.y(), r.width(), r.height()) for r in g]       # /__fs asks which of them is covered by a window

    def tray(self):
        self.ti = QSystemTrayIcon(QIcon(ICON) if os.path.exists(ICON) else QIcon(), self.qa)
        m = QMenu()
        a = QAction("Restart", m); a.triggered.connect(self.restart); m.addAction(a)
        b = QAction("Autostart", m); b.setCheckable(True); b.setChecked(yd_host.is_autostart())
        b.toggled.connect(yd_host.set_autostart); m.addAction(b)
        e = QAction("Edit", m); e.triggered.connect(lambda: yd_host.toggle_edit()); m.addAction(e)
        ai = QAction("AI chat", m); ai.triggered.connect(lambda: yd_host.toggle_assist()); m.addAction(ai)
        sm = QAction("Safe mode (no GPU)", m); sm.setCheckable(True); sm.setChecked(SAFE)
        sm.toggled.connect(self.set_safe); m.addAction(sm)
        m.addSeparator()
        c = QAction("Exit", m); c.triggered.connect(self.quit); m.addAction(c)
        self.menu = m
        self.ti.setContextMenu(m); self.ti.setToolTip("Yamato Desktop"); self.ti.show()

    def flush(self):
        # ask the main page to write its settings and wait up to 1.8 s (same as AskFlush on Windows)
        yd_host.bump("flush"); want = yd_host.EVENTS["flush"]
        end = time.time() + 1.8
        while yd_host.FLUSH_ACK[0] < want and time.time() < end:
            self.qa.processEvents(); time.sleep(0.025)

    def on_render_crash(self, wall, status=None):
        # the page process died (usually a GPU / driver problem). Wait a little longer each time; after SAFE_AFTER
        # crashes in a row start again in safe mode (no GPU). Reloading in a tight loop is what freezes a desktop.
        try:
            if status is not None and int(getattr(status, "value", status)) == 0: return     # NormalTerminationStatus: not a crash
        except Exception:
            pass
        now = time.time()
        if now - self.last_crash[0] < 3 and self.last_crash[1]:
            r = self.last_crash[1]          # another screen of the SAME incident: do not count it twice
        else:
            r = yd_safe.record_crash(); self.last_crash[:] = [now, r]
        yd_host.log("yd-diag.log", "page process crashed (#%d in %d min), wait %ds, safe=%s" % (r["n"], yd_safe.WINDOW // 60, r["wait"], r["safe"]))
        if r["safe"] and not SAFE:
            QTimer.singleShot(500, self.reexec)           # same program again, now with the safe flags
        elif r["give_up"]:
            self.ti.showMessage("Yamato Desktop", "The page keeps crashing. See yd-diag.log, or try: yamato-desktop --browser")
        else:
            QTimer.singleShot(r["wait"] * 1000, wall.reload)

    def set_safe(self, on):
        yd_safe.set_safe(on)
        QTimer.singleShot(200, self.reexec)

    def restart(self):
        self.flush(); self.build()

    def quit(self):
        self.flush(); self.ti.hide(); self.qa.quit()

    def reexec(self):
        # after an update: start the program again so the new Python files are used
        self.flush(); self.ti.hide()
        try: self.lock.unlock()
        except Exception: pass
        os.execv(sys.executable, [sys.executable] + sys.argv)

    def poll(self):
        ev = dict(yd_host.EVENTS)
        if ev["quit"] != self.seen["quit"]: self.seen = ev; return self.quit()
        if ev["reexec"] != self.seen["reexec"]: self.seen = ev; return self.reexec()
        if ev["restart"] != self.seen["restart"]: self.seen = ev; return self.restart()
        self.seen = ev
        rt = yd_host.RUNTIME
        up = bool(rt["edit"] or rt["assist"] or rt["loose"])
        for w in self.walls:
            w.raise_up(up if w.idx == 0 or rt["edit"] else False)      # only the main screen comes up for a text field / chat; Edit lifts all

    def run(self):
        code = self.qa.exec()
        self.srv.shutdown()
        return code

if __name__ == "__main__":
    sys.exit(App().run())
