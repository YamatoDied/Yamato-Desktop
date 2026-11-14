# Test of linux/yd_host.py (stage 1). Run: python3 extras/tests/test_linux_host.py
import os, sys, json, time, tempfile, threading, http.client
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
tmp = tempfile.mkdtemp()
os.environ["YD_DATA_DIR"] = tmp
sys.path.insert(0, os.path.join(ROOT, "linux"))
import yd_host
srv, port = yd_host.start()
threading.Thread(target=srv.serve_forever, daemon=True).start()
fails = []
def req(method, path, body=None, hdr=None, host=None):
    c = http.client.HTTPConnection("127.0.0.1", port, timeout=10)
    h = {"X-YD": "1"}; h.update(hdr or {})
    if host: h["Host"] = host
    c.request(method, path, body=body, headers=h)
    r = c.getresponse(); d = r.read(); c.close(); return r.status, d, r
def check(name, cond):
    print(("ok   " if cond else "FAIL ") + name)
    if not cond: fails.append(name)

check("static index.html", req("GET", "/")[0] == 200)
check("static script.js mime", "javascript" in req("GET", "/script.js")[2].getheader("Content-Type"))
check("static png refused like Windows host", req("GET", "/extras/icon.ico")[0] == 404)
check("path traversal refused", req("GET", "/../linux/yd_host.py")[0] == 404 and req("GET", "/%2e%2e/linux/yd_host.py")[0] == 404)
check("/__ without X-YD = 403", http.client.HTTPConnection("127.0.0.1", port).request("GET", "/__sysinfo") is None and req("GET", "/__sysinfo", hdr={"X-YD": "0"})[0] == 403)
check("/__ with foreign Host = 403", req("GET", "/__sysinfo", host="evil.example:80")[0] == 403)
check("state: first run 404", req("GET", "/__state")[0] == 404)
check("state: bad body 400", req("POST", "/__state", b'{"a":1')[0] == 400)
check("state: save ok", req("POST", "/__state", b'{"a":1}', {"X-YD-T": "100"})[0] == 200)
check("state: read back", json.loads(req("GET", "/__state")[1]) == {"a": 1})
check("state: stale refused", req("POST", "/__state", b'{"a":2}', {"X-YD-T": "50"})[1] == b"stale" and json.loads(req("GET", "/__state")[1]) == {"a": 1})
check("state: newer saved + .bak", req("POST", "/__state", b'{"a":3}', {"X-YD-T": "200"})[0] == 200 and json.loads(req("GET", "/__state?bak=1")[1]) == {"a": 1})
check("state: rolling backup exists", json.loads(req("GET", "/__state?bak=2")[1]) in ({"a": 1}, {"a": 3}))
st, d, _ = req("POST", "/__bg/up?ext=png", b"\x89PNG" + b"0" * 5000)
j = json.loads(d); name = j["f"]
check("bg upload", st == 200 and j["ok"] and name.startswith("bg_"))
check("bg bad type refused", req("POST", "/__bg/up?ext=exe", b"MZ")[0] == 400)
st, d, r = req("GET", "/media/" + name, host=None, hdr={})
check("media serve", st == 200 and len(d) == 5004 and r.getheader("Content-Type") == "image/png")
st, d, r = req("GET", "/media/" + name, hdr={"Range": "bytes=10-19"})
check("media range 206", st == 206 and len(d) == 10 and r.getheader("Content-Range") == "bytes 10-19/5004")
check("media bad name 404", req("GET", "/media/../state.json")[0] == 404)
req("POST", "/__bg/del?f=" + name)
check("bg delete", req("GET", "/media/" + name)[0] == 404)
s = json.loads(req("GET", "/__sysinfo")[1])
check("sysinfo shape", s["ok"] and all(k in s for k in ("cpu", "ram", "gpu", "disk", "net")) and s["ram"]["totalGb"] > 0)
check("hwinfo", "cpu" in json.loads(req("GET", "/__hwinfo")[1]))
b = json.loads(req("GET", "/__battery")[1])
check("battery shape", "lap" in b and b["dev"] == [])
check("hostinfo shape", set(json.loads(req("GET", "/__hostinfo")[1])) >= {"assist", "wi", "mi", "edit", "full", "kf", "tk", "flush", "rnd"})
check("mega switch persists", json.loads(req("POST", "/__mega", b'{"on":true}')[1])["on"] is True and json.loads(req("GET", "/__mega")[1])["on"] is True)
check("deskopts", "embed" in json.loads(req("POST", "/__deskopts", b'{"embed":true}')[1]))
os.environ["XDG_CONFIG_HOME"] = tmp
check("autostart on/off", json.loads(req("POST", "/__autostart", b'{"on":true}')[1])["on"] is True and json.loads(req("POST", "/__autostart", b'{"on":false}')[1])["on"] is False)
check("restart event", req("POST", "/__restart")[0] == 200 and yd_host.EVENTS["restart"] == 1)
check("unknown /__ = 404", req("GET", "/__nope")[0] == 404)
print("\n%d failed" % len(fails)); sys.exit(1 if fails else 0)
