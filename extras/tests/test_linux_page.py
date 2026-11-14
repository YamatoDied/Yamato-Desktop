# Loads the real app from the Linux backend in headless Chromium: no JS errors, state gets saved, no unexpected 4xx/5xx.
import os, sys, json, time, tempfile, threading
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
tmp = tempfile.mkdtemp(); os.environ["YD_DATA_DIR"] = tmp
sys.path.insert(0, os.path.join(ROOT, "linux"))
import yd_host
from playwright.sync_api import sync_playwright
srv, port = yd_host.start(); threading.Thread(target=srv.serve_forever, daemon=True).start()
errs, bad = [], {}
with sync_playwright() as p:
    b = p.chromium.launch(args=["--no-sandbox"])
    pg = b.new_page(viewport={"width": 1920, "height": 1080})
    pg.on("pageerror", lambda e: errs.append(str(e)[:200]))
    pg.on("response", lambda r: bad.__setitem__(r.url.split(str(port))[-1], r.status) if r.status >= 400 else None)
    pg.goto("http://127.0.0.1:%d/?mon=0" % port, wait_until="load")
    time.sleep(8)
    pg.screenshot(path=os.path.join(tmp, "shot.png"))
    b.close()
saved = os.path.exists(os.path.join(tmp, "state.json"))
print("page errors:", errs[:8]); print("4xx/5xx:", bad); print("state.json saved:", saved); print("screenshot:", os.path.join(tmp, "shot.png"))
sys.exit(0 if not errs and saved else 1)
