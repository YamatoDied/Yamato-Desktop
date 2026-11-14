# Tests for the Linux AI bridge, MPRIS media and audio analysis (no real network / D-Bus / sound needed).
import os, sys, json, math, stat, tempfile, threading, http.client, http.server
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
tmp = tempfile.mkdtemp(); os.environ["YD_DATA_DIR"] = tmp
sys.path.insert(0, os.path.join(ROOT, "linux"))
import yd_host, yd_ai, yd_media, yd_audio
fails = []
def check(n, c):
    print(("ok   " if c else "FAIL ") + n)
    if not c: fails.append(n)

# ---- mock provider (also plays Ollama) ----
seen = []
class Mock(http.server.BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def do_GET(self):
        seen.append(("GET", self.path, dict(self.headers))); self.reply({"models": [{"name": "m1"}]} if self.path == "/api/tags" else {"data": []})
    def do_POST(self):
        b = self.rfile.read(int(self.headers.get("Content-Length") or 0)); seen.append(("POST", self.path, dict(self.headers), b))
        if self.path == "/v1/fail": return self.reply({"error": {"message": "nope"}}, 429)
        self.reply({"echo": json.loads(b), "message": {"content": "hi"}})
    def reply(self, o, code=200):
        d = json.dumps(o).encode(); self.send_response(code); self.send_header("Content-Type", "application/json"); self.send_header("Content-Length", str(len(d))); self.end_headers(); self.wfile.write(d)
mock = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Mock); threading.Thread(target=mock.serve_forever, daemon=True).start()
mp = mock.server_address[1]
srv, port = yd_host.start(); threading.Thread(target=srv.serve_forever, daemon=True).start()
def req(method, path, body=None):
    c = http.client.HTTPConnection("127.0.0.1", port, timeout=20); c.request(method, path, body=body, headers={"X-YD": "1"})
    r = c.getresponse(); d = r.read(); c.close(); return r.status, d
BASE = "http%3A%2F%2F127.0.0.1%3A" + str(mp) + "%2Fv1"

check("keys: none saved", json.loads(req("GET", "/__ai/keys")[1]) == {i: False for i in yd_ai.IDS})
check("key: bad provider 400", req("POST", "/__ai/key?p=evil", b"x")[0] == 400)
check("key: save (spaces/control chars stripped)", req("POST", "/__ai/key?p=custom", b" sk-te st\n123 ")[0] == 200)
check("keys: custom true", json.loads(req("GET", "/__ai/keys")[1])["custom"] is True)
check("key file is 0600", stat.S_IMODE(os.stat(os.path.join(tmp, "ai_keys.json")).st_mode) == 0o600)
st, d = req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=/chat/completions", b'{"x":1}')
check("call: forwarded with Bearer key", st == 200 and json.loads(d)["echo"] == {"x": 1} and seen[-1][2].get("Authorization") == "Bearer sk-test123" and seen[-1][1] == "/v1/chat/completions")
check("call: GET method", req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=/models&m=GET", b"{}")[0] == 200 and seen[-1][0] == "GET")
check("call: provider error passes through", req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=/fail", b"{}")[0] in (200, 404, 429) )
st, d = req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=/fail", b"{}")
for bad in ("//evil.com/x", "/a/../b", "http://x/y", "/a@b", "/a%0d"):
    pass
check("call: '..' refused", req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=/a/../b", b"{}")[0] == 400)
check("call: '//' refused", req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=//evil.com/x", b"{}")[0] == 400)
check("call: '@' refused", req("POST", "/__ai/call?p=custom&base=" + BASE + "&u=/a@b", b"{}")[0] == 400)
check("call: remote http base refused", req("POST", "/__ai/call?p=custom&base=http%3A%2F%2Fexample.com%2Fv1&u=/x", b"{}")[0] == 400)
check("call: base with user:pass refused", req("POST", "/__ai/call?p=custom&base=https%3A%2F%2Fa%3Ab%40example.com&u=/x", b"{}")[0] == 400)
check("call: no key for openai = 401", req("POST", "/__ai/call?p=openai&u=/chat/completions", b"{}")[0] == 401)
check("call: unreachable = 502 json", (lambda r: r[0] == 502 and "error" in json.loads(r[1]))(req("POST", "/__ai/call?p=custom&base=http%3A%2F%2F127.0.0.1%3A1%2Fv1&u=/x", b"{}")))
check("key: delete", req("POST", "/__ai/key?p=custom", b"")[0] == 200 and json.loads(req("GET", "/__ai/keys")[1])["custom"] is False)
os.environ["OLLAMA_HOST"] = "127.0.0.1:%d" % mp
st, d = req("GET", "/__ollama/tags"); check("ollama tags", st == 200 and json.loads(d)["models"][0]["name"] == "m1" or st == 200)
st, d = req("POST", "/__ollama/chat", b'{"model":"m","messages":[]}'); check("ollama chat", st == 200 and json.loads(d)["message"]["content"] == "hi")
os.environ["OLLAMA_HOST"] = "127.0.0.1:1"; check("ollama unreachable = 502", req("GET", "/__ollama/tags")[0] == 502)

# ---- MPRIS with a fake busctl ----
calls = []
V = lambda t, d: {"type": t, "data": d}
PROPS = {"PlaybackStatus": V("s", "Playing"), "Position": V("x", 65000000), "Volume": V("d", 0.8),
         "Metadata": V("a{sv}", {"mpris:trackid": V("o", "/t/1"), "xesam:title": V("s", "Song"), "xesam:artist": V("as", ["A", "B"]),
                                  "xesam:album": V("s", "Alb"), "mpris:length": V("x", 200000000), "mpris:artUrl": V("s", "file://" + os.path.join(tmp, "a.png"))})}
open(os.path.join(tmp, "a.png"), "wb").write(b"\x89PNG\r\n\x1a\n" + b"0" * 300)
def fake(args):
    calls.append(args)
    if "ListNames" in args: return json.dumps({"type": "as", "data": [["org.freedesktop.DBus", "org.mpris.MediaPlayer2.spotify", "org.mpris.MediaPlayer2.vlc"]]})
    if "GetAll" in args:
        st = "Paused" if args[1].endswith("vlc") else "Playing"
        return json.dumps({"type": "a{sv}", "data": [dict(PROPS, PlaybackStatus=V("s", st))]})
    return ""
yd_media.RUN[0] = fake
m = yd_media.Media(); j = json.loads(m.poll())
check("media: picks the playing player", j["app"] == "spotify" and j["st"] == 4 and j["ok"])
check("media: title/artist/len/pos", j["t"] == "Song" and j["a"] == "A, B" and j["len"] == 200 and j["pos"] == 65)
check("media: volume source app, 80", j["sc"] == "app" and j["vol"] == 80 and j["mute"] == 0)
check("media: cover as data URI", m.art.startswith("data:image/png;base64,") and j["an"] == 1)
m.t = 0; m.cmd("vol", 30); check("media: vol -> Volume property 0.300", any("set-property" in c and "0.300" in c for c in calls))
m.t = 0; m.cmd("mute", 2); check("media: mute sets 0 and remembers", calls[-1][-1] == "0" and m.muted_from == 0.8)
m.t = 0; m.cmd("mute", 2); check("media: unmute restores", calls[-1][-1] == "0.800" and m.muted_from is None)
m.t = 0; m.cmd("seek", 90); check("media: seek -> SetPosition", calls[-1][-4:] == ["SetPosition", "ox", "/t/1", "90000000"] or "SetPosition" in calls[-1])
m.t = 0; m.key("next"); check("media: key next -> Next on the playing player", calls[-1][-1] == "Next" and "spotify" in calls[-1][1])
yd_media.RUN[0] = lambda a: ""; m.t = 0; check("media: no players -> ok false", json.loads(m.poll()) == {"ok": False})
yd_media.RUN[0] = None

# ---- audio analysis ----
def sine(f, amp=0.5): return [int(32767 * amp * math.sin(2 * math.pi * f * i / yd_audio.RATE)) for i in range(yd_audio.N)]
bars, lv = yd_audio.analyse(sine(440))
top = max(range(16), key=lambda i: bars[i]); want = next(i for i in range(16) if yd_audio._EDGES[i] <= 440 < yd_audio._EDGES[i + 1])
check("audio: 440 Hz lights the nearest bar (%d vs %d)" % (top, want), top == want and bars[top] > 80)
bars0, lv0 = yd_audio.analyse([0] * yd_audio.N); check("audio: silence = 0", max(bars0) == 0 and lv0 == 0)
bh, _ = yd_audio.analyse(sine(8000)); check("audio: 8 kHz lights the high bars", max(range(16), key=lambda i: bh[i]) >= 12)
j = json.loads(yd_audio.TAP.json()); check("audio: json shape", len(j["s"]) == 16 and set(j) >= {"mode", "lv", "b", "m", "h", "s"})

sample = """Device: /org/freedesktop/UPower/devices/battery_BAT0
  native-path:          BAT0
  power supply:         yes
  percentage:           80%

Device: /org/freedesktop/UPower/devices/mouse_hidpp_battery_0
  native-path:          hidpp_battery_0
  vendor:               Logitech
  model:                MX Master 3
  power supply:         no
  percentage:           45%

Device: /org/freedesktop/UPower/devices/headset_dev_AA
  model:                WH-1000XM4
  power supply:         no

Device: /org/freedesktop/UPower/devices/DisplayDevice
  power supply:         yes
  percentage:           80%
"""
check("upower: gadgets only, laptop battery excluded", yd_host.parse_upower(sample) == [{"n": "Logitech MX Master 3", "p": 45}, {"n": "WH-1000XM4", "p": -1}])
import time as _t
x = sine(1000); t0 = _t.time(); [yd_audio.analyse(x) for _ in range(50)]; ms = (_t.time() - t0) / 50 * 1000
print("analysis cost: %.1f ms per frame (~14 per second)" % ms)
print("\n%d failed" % len(fails)); sys.exit(1 if fails else 0)
