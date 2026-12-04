"""Mock of YamatoHost for looking at the wallpaper page in a normal browser, without touching the real app.

    py -I extras/tests/mock_host.py [port]        (default port 8765) -> open http://127.0.0.1:8765/

- serves app/ with Cache-Control: no-store (so every edit shows after a reload)
- /__state GET/POST keeps the settings in memory (the page saves them there)
- a few read-only routes answer with test data; every other /__ route answers 404 like an old host
- the same checks as the real host: header X-YD: 1 and a local Host, else 403
"""
import json, os, random, re, sys, tempfile, threading, time
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler

APP = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'app')
STATE = {'v': None}
OWN = {}          # the own settings of the extra monitors (?own=N)
VER = {'v': 1, 'by': 0}
COND = threading.Condition()
BG = tempfile.mkdtemp(prefix='yd_mock_bg_')   # own wallpapers (list / up / del / media) live here, not in the repo
BGRE = re.compile(r'^bg_\d+\.[a-z0-9]{2,5}$')
FAKE = {
    '/__sysinfo': {'ok': True, 'cpu': 37, 'gpu': 12, 'ram': {'pct': 55, 'usedGb': 8.8, 'totalGb': 16}, 'disk': {'pct': 70, 'usedGb': 350, 'totalGb': 500, 'drive': 'C:'}, 'net': {'down': 2048, 'up': 512}},
    '/__media': {'ok': True, 't': 'Test Song', 'a': 'Test Artist', 'al': '', 'st': 4, 'app': 'Spotify', 'pos': 10, 'len': 200, 'n': 1, 'an': 0, 'vol': 55, 'mute': 0},
    '/__battery': {'lap': {'p': 76, 'c': True, 'e': 4200}, 'dev': [{'n': 'OPPO Enco Buds2', 'p': 60}, {'n': 'MX Master 3S Mouse', 'p': 15}, {'n': 'Galaxy Phone', 'p': 88}], 'scan': True, 'busy': False, 'bt': True},
    '/__fs': {'fs': 0, 'part': 0, 'busy': 0},
    '/__sys/brightness': {'ok': True, 'v': 70},
    '/__hostinfo': {'edit': False, 'full': False, 'kf': 0, 'tk': 0, 'rnd': 0},
    '/__apps/list': [{'id': 'a%d' % i, 'n': n, 'k': 'start'} for i, n in enumerate(['File Explorer', 'Google Chrome', 'Telegram', 'Steam', 'Discord', 'OBS Studio', 'Visual Studio Code', 'Paint', 'Notepad', 'Spotify', 'Blender', 'VLC', 'GIMP', 'Audacity'])],
}
LOG = []


class H(SimpleHTTPRequestHandler):
    def __init__(self, *a, **k):
        super().__init__(*a, directory=APP, **k)

    def log_message(self, *a):
        pass

    def end_headers(self):
        self.send_header('Cache-Control', 'no-store')
        super().end_headers()

    def _api(self):
        host = self.headers.get('Host', '')
        if not (host.startswith('127.0.0.1:') or host.startswith('localhost:')) or self.headers.get('X-YD') != '1':
            self.send_response(403); self.end_headers(); self.wfile.write(b'forbidden'); return
        p = self.path.split('?')[0]
        n = int(self.headers.get('Content-Length') or 0)
        body = self.rfile.read(n) if n else b''
        if p == '/__statewait':
            v = int((re.search(r'v=(-?\d+)', self.path) or [0, -1])[1])
            with COND:
                if v == VER['v']: COND.wait(20)
                return self._send(200, json.dumps({'v': VER['v'], 'by': VER['by'], 'n': 2}).encode(), 'application/json')
        own = re.search(r'own=(\d)', self.path)
        if p == '/__state' and own:
            if self.command == 'POST':
                OWN[own[1]] = body; return self._send(200, b'ok', 'text/plain')
            return self._send(200, OWN[own[1]], 'application/json') if own[1] in OWN else self._send(404, b'none', 'text/plain')
        if p == '/__mons':
            return self._send(200, b'{"mons":[{"id":0},{"id":1}]}', 'application/json')
        if p == '/__state':
            if self.command == 'POST':
                STATE['v'] = body
                with COND:
                    VER['v'] += 1; VER['by'] = int((re.search(r'by=(\d)', self.path) or [0, 0])[1]); COND.notify_all()
                return self._send(200, b'ok', 'text/plain')
            if STATE['v']:
                return self._send(200, STATE['v'], 'application/json')
            return self._send(404, b'none', 'text/plain')
        q = self.path.split('?', 1)[1] if '?' in self.path else ''
        if p == '/__bg/list':
            items = [{'f': f, 'size': os.path.getsize(os.path.join(BG, f)), 't': 0} for f in sorted(os.listdir(BG)) if BGRE.match(f)]
            return self._send(200, json.dumps({'ok': True, 'items': items}).encode(), 'application/json')
        if p == '/__bg/up' and self.command == 'POST':
            ext = re.sub(r'[^a-z0-9]', '', q.split('ext=')[-1].lower())[:5] or 'png'
            name = 'bg_%d.%s' % (time.time_ns() // 1000000, ext)
            with open(os.path.join(BG, name), 'wb') as fh:
                fh.write(body)
            return self._send(200, json.dumps({'ok': True, 'f': name}).encode(), 'application/json')
        if p == '/__bg/del' and self.command == 'POST':
            f = q.split('f=')[-1]
            if BGRE.match(f) and os.path.exists(os.path.join(BG, f)):
                os.remove(os.path.join(BG, f))
            return self._send(200, b'ok', 'text/plain')
        if p == '/__sys/brightness' and self.command == 'POST':
            FAKE[p]['v'] = json.loads(body)['v']
        if p == '/__apps/icon':
            return self._send(200, b'', 'text/plain')
        if p in ('/__mediacmd', '/__mediakey', '/__apps/run', '/__restart', '/__quit', '/__rects', '/__typing', '/__loose', '/__deskopts', '/__desktop', '/__apps/remove', '/__cursor'):   # what the page asked last: GET /__log
            if p == '/__rects': LOG[:] = [x for x in LOG if x[0] != p]   # only the last hot zones
            LOG.append([self.path, body.decode('utf-8', 'replace')[:2000]]); del LOG[:-50]
            return self._send(200, b'ok', 'text/plain')
        if p == '/__log':
            return self._send(200, json.dumps(LOG).encode(), 'application/json')
        if p == '/__apps/cfg' and self.command == 'POST':   # GET answers 404 until the page saves its first list, like a new install
            FAKE[p] = json.loads(body); return self._send(200, b'ok', 'text/plain')
        if p == '/__sysinfo':   # values that move, for the charts
            s = FAKE[p]; s['cpu'] = min(95, max(4, s['cpu'] + random.randint(-12, 12))); s['gpu'] = min(95, max(2, s['gpu'] + random.randint(-9, 10)))
        if p in FAKE:
            return self._send(200, json.dumps(FAKE[p]).encode(), 'application/json')
        self._send(404, b'no', 'text/plain')

    def _send(self, code, data, ct):
        self.send_response(code)
        self.send_header('Content-Type', ct)
        self.send_header('Content-Length', str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        if self.path.startswith('/media/') and BGRE.match(self.path[7:].split('?')[0]):   # files the mock got through /__bg/up
            fp = os.path.join(BG, self.path[7:].split('?')[0])
            if os.path.exists(fp):
                with open(fp, 'rb') as fh:
                    return self._send(200, fh.read(), {'webm': 'video/webm', 'mp4': 'video/mp4', 'gif': 'image/gif'}.get(fp.rsplit('.', 1)[-1], 'image/png'))
            return self._send(404, b'no', 'text/plain')
        if self.path.startswith('/__'):
            return self._api()
        super().do_GET()

    def do_POST(self):
        if self.path.startswith('/__'):
            return self._api()
        self._send(405, b'no', 'text/plain')


if __name__ == '__main__':
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8765
    srv = ThreadingHTTPServer(('127.0.0.1', port), H)
    print('mock host on http://127.0.0.1:%d/' % port, flush=True)
    srv.serve_forever()
