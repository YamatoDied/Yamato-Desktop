# Real page in headless Chromium + the Linux backend: the SOUND switch (own video, YouTube result, Wallpaper Engine video and web wallpaper),
# the YouTube card, small-picture smoothing. Run: python3 extras/tests/test_linux_sound.py   (needs playwright and ffmpeg)
import os, sys, json, time, tempfile, threading, subprocess, http.client
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
tmp = tempfile.mkdtemp(); os.environ["YD_DATA_DIR"] = tmp
sys.path.insert(0, os.path.join(ROOT, "linux"))
import yd_host, yd_extra
from playwright.sync_api import sync_playwright
srv, port = yd_host.start(); threading.Thread(target=srv.serve_forever, daemon=True).start()
fails = []
def check(n, c):
    print(("ok   " if c else "FAIL ") + n)
    if not c: fails.append(n)
def post(path, body=b"", q=""):
    c = http.client.HTTPConnection("127.0.0.1", port); c.request("POST", path, body=body, headers={"X-YD": "1"}); r = c.getresponse(); d = r.read(); c.close(); return r.status, d

vid = os.path.join(tmp, "t.webm")
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc=size=160x90:rate=10:duration=2", "-f", "lavfi", "-i", "sine=frequency=440:duration=2", "-c:v", "libvpx", "-c:a", "libopus", vid], check=True)
st, d = post("/__bg/up?ext=webm", open(vid, "rb").read()); fname = json.loads(d)["f"]
# a Wallpaper Engine WEB wallpaper that reports what it hears
web = os.path.join(tmp, "we", "w00000000000a"); os.makedirs(web)
open(os.path.join(web, "project.json"), "w").write(json.dumps({"title": "W", "type": "web", "file": "index.html"}))
open(os.path.join(web, "index.html"), "w").write("""<!doctype html><html><head></head><body><audio id=a loop src="a.wav"></audio><script>
var ctx = new AudioContext(); var osc = ctx.createOscillator(); osc.connect(ctx.destination); osc.start();
var au = document.getElementById('a');
setInterval(function(){ var a = document.createElement('audio'); a.muted = false; a.volume = 1; parent.postMessage({t: 'rep', am: au.muted, av: au.volume, nm: a.muted, dest: ctx.destination.constructor.name}, '*'); }, 200);
</script></body></html>""")
# a video wallpaper (WE type video)
vd = os.path.join(tmp, "we", "w00000000000b"); os.makedirs(vd)
open(os.path.join(vd, "project.json"), "w").write(json.dumps({"title": "V", "type": "video", "file": "v.webm"}))
open(os.path.join(vd, "v.webm"), "wb").write(open(vid, "rb").read())
# a small scene preview picture
sc = os.path.join(tmp, "we", "w00000000000c"); os.makedirs(sc)
open(os.path.join(sc, "project.json"), "w").write(json.dumps({"title": "S", "type": "scene", "file": "scene.json", "preview": "p.png"}))
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc=size=200x120", "-frames:v", "1", os.path.join(sc, "p.png")], check=True)

errs = []
with sync_playwright() as p:
    b = p.chromium.launch(args=["--no-sandbox", "--autoplay-policy=no-user-gesture-required"])
    pg = b.new_page(viewport={"width": 1920, "height": 1080})
    pg.on("pageerror", lambda e: errs.append(str(e)[:200]))
    pg.goto("http://127.0.0.1:%d/?mon=0" % port, wait_until="load"); time.sleep(3)
    pg.evaluate("""() => { window.__rep = []; addEventListener('message', e => { if (e.data && e.data.t === 'rep') window.__rep.push(e.data); }); }""")
    ev = lambda js: pg.evaluate(js)
    # --- own video ---
    ev("(f) => { Object.assign(state.mybg, {on: 1, f: '%s', w: '', wt: '', wf: '', snd: 0, vol: 40}); save(); ydMyBgApply(); }".replace("(f) =>", "() =>") % fname); time.sleep(1.2)
    v = lambda: ev("(() => { const v = document.querySelector('#myBg video'); return v ? {m: v.muted, v: +v.volume.toFixed(2), p: !v.paused} : null; })()")
    r = v(); check("own video: muted by default, plays", r and r["m"] and r["p"])
    ev("() => { state.mybg.snd = 1; save(); ydMyBgApply(); }"); time.sleep(0.5); r = v()
    check("own video: sound on, volume 40%, still playing", r and not r["m"] and r["v"] == 0.4 and r["p"])
    ev("() => { state.mybg.vol = 80; ydMyBgApply(); }"); check("own video: volume follows the slider", v()["v"] == 0.8)
    ev("() => { state.mybg.snd = 0; ydMyBgApply(); }"); check("own video: sound off again", v()["m"])
    # --- the card has the switch and the slider ---
    card = ev("() => { const c = document.querySelector('.mb-card'); return c ? c.innerText : ''; }")
    check("card: sound switch, volume, YouTube field", ("Звук шпалер" in card or "Wallpaper sound" in card) and ("YOUTUBE" in card) and ev("() => !!document.querySelector('.mb-yt-in')"))
    # --- WE web wallpaper ---
    ev("() => { Object.assign(state.mybg, {on: 1, f: '', w: 'w00000000000a', wt: 'web', wf: 'index.html', wp: {}, snd: 0}); save(); ydMyBgApply(); }"); time.sleep(2.5)
    last = lambda: ev("() => window.__rep[window.__rep.length - 1] || null")
    r = last(); check("WE web: reports, <audio> forced muted, new audio elements muted too, Web Audio goes through the master gain", r and r["am"] and r["nm"] and r["dest"] == "GainNode")
    ev("() => { window.__rep = []; state.mybg.snd = 1; state.mybg.vol = 30; ydMyBgApply(); }"); time.sleep(1.2); r = last()
    check("WE web: sound on -> unmuted, volume 0.3", r and not r["am"] and abs(r["av"] - 0.3) < 0.01 and not r["nm"])
    ev("() => { window.__rep = []; state.mybg.snd = 0; ydMyBgApply(); }"); time.sleep(1.2); r = last()
    check("WE web: sound off -> muted again", r and r["am"])
    # --- WE video ---
    ev("() => { Object.assign(state.mybg, {on: 1, f: '', w: 'w00000000000b', wt: 'video', wf: 'v.webm', snd: 1, vol: 55}); save(); ydMyBgApply(); }"); time.sleep(1.2); r = v()
    check("WE video: same switch (on, 55%)", r and not r["m"] and r["v"] == 0.55)
    # --- a small preview picture is smoothed ---
    ev("() => { Object.assign(state.mybg, {on: 1, f: '', w: 'w00000000000c', wt: 'img', wf: 'p.png', bl: 0}); save(); ydMyBgApply(); }"); time.sleep(1.5)
    info = ev("() => { const c = document.querySelector('#myBg > canvas.mb-m'); return c ? {w: c.width, h: c.height, f: c.style.filter} : null; }")
    check("small scene preview (200 px on a 1920 screen) becomes a smoothly enlarged canvas with only a light blur", info and info["w"] >= 1900 and info["f"].startswith("blur(") and float(info["f"][5:-3]) <= 2.6)
    # --- YouTube through the card ---
    calls = []
    def fake_run(cmd, on_line):
        out = cmd[cmd.index("-o") + 1].replace("%(ext)s", "webm"); import shutil; shutil.copy(vid, out)
        on_line("YDP 40.0%\n"); time.sleep(0.4); on_line("YDF\tTest clip\t%s\n" % out); return 0
    yd_extra.YT_RUN[0] = fake_run; yd_extra.yt_find = lambda: ["yt-dlp"]
    ev("() => { setEditor(true); document.querySelector('.editor-tab[data-tab=style]').click(); document.querySelector('.subtab[data-sub=mybg]').click(); }"); time.sleep(0.6)
    pg.fill(".mb-yt-in", "https://youtu.be/dQw4w9WgXcQ"); ev("() => document.querySelector('.mb-yt-row .wide-btn').click()"); time.sleep(2.5)
    got = ev("() => ({f: state.mybg.f, yt: state.mybg.yt, on: state.mybg.on, w: state.mybg.w, st: document.querySelector('.mb-st').textContent})")
    check("YouTube card: downloaded -> becomes the background", got["on"] == 1 and got["f"].endswith(".webm") and got["yt"] == "Test clip" and got["w"] == "" and "Test clip" in got["st"])
    ev("() => { state.mybg.snd = 0; ydMyBgApply(); }"); time.sleep(1); r = v(); check("YouTube video plays, muted while the sound switch is off", r and r["m"] and r["p"])
    ev("() => { state.mybg.snd = 1; ydMyBgApply(); }"); time.sleep(0.5); r = v(); check("YouTube video: sound switch on -> unmuted", r and not r["m"])
    pg.fill(".mb-yt-in", "https://evil.example/x"); ev("() => document.querySelector('.mb-yt-row .wide-btn').click()"); time.sleep(0.8)
    check("YouTube card: a foreign link is refused with a message", "YouTube" in ev("() => document.querySelector('.mb-st').textContent"))
    # state survives a reload (sanitize keeps snd / vol)
    ev("() => { state.mybg.snd = 1; state.mybg.vol = 66; save(); }"); time.sleep(1.5)
    pg.reload(wait_until="load"); time.sleep(3)
    keep = ev("() => ({s: state.mybg.snd, v: state.mybg.vol, yt: state.mybg.yt})")
    check("sound + volume + title are saved and survive a restart", keep["s"] == 1 and keep["v"] == 66 and keep["yt"] == "Test clip")
    b.close()
check("no page errors", not errs)
if errs: print(errs[:5])
print("\n%d failed" % len(fails)); sys.exit(1 if fails else 0)
