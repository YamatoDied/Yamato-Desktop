#!/usr/bin/env python3
# Yamato Desktop - Linux "browser mode". No Qt and no PySide6 needed: starts the same backend (yd_host.py) and opens the page
# in the browser that is installed (Firefox, Chromium family, or xdg-open). Used by `yamato-desktop --browser` and as the
# automatic fallback when the Qt window cannot start.
# Limits: the page is a normal browser window (not under the other windows) and the browser decides about microphone / sound.
import os, sys, time, shutil, subprocess, threading

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import yd_host

CHROMIUM = ("chromium", "chromium-browser", "google-chrome-stable", "google-chrome", "brave", "brave-browser", "vivaldi", "microsoft-edge-stable")

def open_page(url, kiosk=False):
    """Returns a short name of what was used, or '' when nothing could be started (the URL is printed anyway)."""
    prof = os.path.join(yd_host.DATA_DIR, "browser-profile")
    ff = shutil.which("firefox") or shutil.which("firefox-esr")
    if ff:
        cmd = [ff, "--new-window", url]
        if kiosk:      # own profile + --no-remote, so full screen works even when your normal Firefox is already open
            os.makedirs(prof + "-ff", exist_ok=True)
            cmd = [ff, "--no-remote", "--profile", prof + "-ff", "--kiosk", url]
        subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
        return "firefox"
    for name in CHROMIUM:
        p = shutil.which(name)
        if p:
            cmd = [p, "--app=" + url, "--user-data-dir=" + prof + "-cr", "--autoplay-policy=no-user-gesture-required"]
            if kiosk: cmd.append("--start-fullscreen")
            subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
            return name
    if shutil.which("xdg-open"):
        subprocess.Popen(["xdg-open", url], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
        return "xdg-open"
    return ""

def main(argv):
    kiosk = "--kiosk" in argv or os.environ.get("YD_KIOSK") == "1"
    no_open = "--no-open" in argv or os.environ.get("YD_NO_OPEN") == "1"
    if not os.path.isfile(os.path.join(yd_host.APP_DIR, "index.html")):
        sys.exit("app/index.html not found in " + yd_host.APP_DIR)
    os.makedirs(yd_host.DATA_DIR, exist_ok=True)
    try:
        from fcntl import flock, LOCK_EX, LOCK_NB
        lock = open(os.path.join(yd_host.DATA_DIR, "yd-browser.lock"), "w")
        flock(lock, LOCK_EX | LOCK_NB)
    except ImportError:
        pass
    except OSError:
        sys.exit("Yamato Desktop (browser mode) is already running")
    yd_host.yd_extra.REEXEC[0] = lambda: yd_host.bump("reexec")
    srv, port = yd_host.start()
    threading.Thread(target=yd_host.hk_apply, daemon=True).start()
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    url = "http://127.0.0.1:%d/?mon=0" % port
    yd_host.log("yd-diag.log", "browser mode: %s on port %d" % (yd_host.APP_VERSION, port))
    print("Yamato Desktop %s, browser mode: %s" % (yd_host.APP_VERSION, url), flush=True)
    if not no_open:
        used = open_page(url, kiosk)
        print("Opened with: %s" % used if used else "No browser found: open the address above yourself", flush=True)
        if used and not kiosk: print("Tip: press F11 in the window for full screen. Close this terminal / press Ctrl+C to stop.", flush=True)
    seen = dict(yd_host.EVENTS)
    try:
        while True:
            time.sleep(0.5)
            ev = dict(yd_host.EVENTS)
            if ev["quit"] != seen["quit"]: break
            if ev["reexec"] != seen["reexec"]:      # after an update: start again so the new Python files are used
                yd_host.bump("flush"); time.sleep(1.2)
                try: srv.shutdown()
                except Exception: pass
                os.execv(sys.executable, [sys.executable] + sys.argv)
            seen = ev
    except KeyboardInterrupt:
        pass
    srv.shutdown()

if __name__ == "__main__":
    main(sys.argv[1:])
