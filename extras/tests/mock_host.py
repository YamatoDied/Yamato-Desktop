"""Mock of YamatoHost for looking at the wallpaper page in a normal browser, without touching the real app.

    py -I extras/tests/mock_host.py [port]        (default port 8765) -> open http://127.0.0.1:8765/

- serves app/ with Cache-Control: no-store (so every edit shows after a reload)
- /__state GET/POST keeps the settings in memory (the page saves them there)
- a few read-only routes answer with test data; every other /__ route answers 404 like an old host
- the same checks as the real host: header X-YD: 1 and a local Host, else 403
"""
import json, os, sys, threading
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler

APP = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'app')
STATE = {'v': None}
FAKE = {
    '/__sysinfo': {'ok': True, 'cpu': 37, 'gpu': 12, 'ram': {'pct': 55, 'usedGb': 8.8, 'totalGb': 16}, 'disk': {'pct': 70, 'usedGb': 350, 'totalGb': 500, 'drive': 'C:'}, 'net': {'down': 2048, 'up': 512}},
    '/__media': {'ok': True, 't': 'Test Song', 'a': 'Test Artist', 'al': '', 'st': 4, 'app': 'Spotify', 'pos': 10, 'len': 200, 'n': 1, 'an': 0, 'vol': 55, 'mute': 0},
    '/__battery': {'ok': True, 'pct': 76, 'ac': 1, 'bt': 1, 'dev': [{'n': 'Buds', 'pct': 60}, {'n': 'Mouse', 'pct': 35}]},
    '/__fs': {'fs': 0, 'part': 0, 'busy': 0},
    '/__bg/list': {'ok': True, 'items': []},
}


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
        if p == '/__state':
            if self.command == 'POST':
                STATE['v'] = body
                return self._send(200, b'ok', 'text/plain')
            if STATE['v']:
                return self._send(200, STATE['v'], 'application/json')
            return self._send(404, b'none', 'text/plain')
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
