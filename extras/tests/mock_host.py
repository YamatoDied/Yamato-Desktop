"""Mock of YamatoHost for looking at the wallpaper page in a normal browser, without touching the real app.

    py -I extras/tests/mock_host.py [port]        (default port 8765) -> open http://127.0.0.1:8765/

- serves app/ with Cache-Control: no-store (so every edit shows after a reload)
- /__state GET/POST keeps the settings in memory (the page saves them there)
- a few read-only routes answer with test data; every other /__ route answers 404 like an old host
- the same checks as the real host: header X-YD: 1 and a local Host, else 403
"""
import base64, colorsys, json, os, random, re, struct, sys, tempfile, threading, time, zlib
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler

APP = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'app')
STATE = {'v': None}
OWN = {}          # the own settings of the extra monitors (?own=N)
VER = {'v': 1, 'by': 0}
COND = threading.Condition()
BG = tempfile.mkdtemp(prefix='yd_mock_bg_')   # own wallpapers (list / up / del / media) live here, not in the repo
BGRE = re.compile(r'^bg_\d+\.[a-z0-9]{2,5}$')
FAKE = {
    '/__sysinfo': {'ok': True, 'cpu': 37, 'gpu': 12, 'ram': {'pct': 55, 'usedGb': 8.8, 'totalGb': 16}, 'disk': {'pct': 70, 'usedGb': 350, 'totalGb': 500, 'drive': 'C:'}, 'net': {'down': 2048, 'up': 512}, 'x': {'ct': 63, 'cf': 2870, 'gt': 56, 'gf': 1755, 'vu': 1.1, 'vt': 4.0}},
    '/__media': {'ok': True, 't': 'Test Song', 'a': 'Test Artist', 'al': '', 'st': 4, 'app': 'Spotify', 'pos': 10, 'len': 200, 'n': 1, 'an': 0, 'vol': 55, 'mute': 0},
    '/__battery': {'lap': {'p': 76, 'c': True, 'e': 4200}, 'dev': [{'n': 'OPPO Enco Buds2', 'p': 60}, {'n': 'MX Master 3S Mouse', 'p': 15}, {'n': 'Galaxy Phone', 'p': 88}], 'scan': True, 'busy': False, 'bt': True},
    '/__fs': {'fs': 0, 'part': 0, 'busy': 0},
    '/__sys/brightness': {'ok': True, 'v': 70},
    '/__hostinfo': {'edit': False, 'full': False, 'kf': 0, 'tk': 0, 'rnd': 0},
    '/__apps/list': [{'id': 'a%d' % i, 'n': n, 'k': 'start'} for i, n in enumerate(['File Explorer', 'Google Chrome', 'Telegram', 'Steam', 'Discord', 'OBS Studio', 'Visual Studio Code', 'Paint', 'Notepad', 'Spotify', 'Blender', 'VLC', 'GIMP', 'Audacity'])],
}
LOG = []
# the taskbar (dock3.js, bar3.js): open windows, sound, network. The POSTs really change this data, so the page can be clicked through
TB = {'w': [{'h': 11, 'g': 'g1', 'n': 'Google Chrome', 'p': 'a1', 't': 'YouTube - Google Chrome', 'm': 0, 'a': 1}, {'h': 12, 'g': 'g1', 'n': 'Google Chrome', 'p': 'a1', 't': 'Documents - Google Chrome', 'm': 0, 'a': 0},
            {'h': 13, 'g': 'g2', 'n': 'Telegram', 'p': 'a2', 't': 'Telegram', 'm': 1, 'a': 0}, {'h': 14, 'g': 'g3', 'n': 'Paint', 'p': 'a7', 't': 'Untitled - Paint', 'm': 0, 'a': 0}, {'h': 15, 'g': 'g4', 'n': 'Calculator', 'p': '', 't': 'Calculator', 'm': 0, 'a': 0}],
      'k': 'f0a80422', 'kl': [{'id': '04090409', 'n': 'EN', 't': 'English (United States)'}, {'id': 'f0a80422', 'n': 'UA', 't': 'Ukrainian'}]}
SND = {'ok': True, 'v': 44, 'm': 0, 'dev': [{'id': 'd1', 'n': 'Speakers', 'h': 'Realtek Audio', 'f': 1, 'bt': False, 'on': True, 'd': True}, {'id': 'd2', 'n': 'OPPO Enco Buds2', 'h': '', 'f': 3, 'bt': True, 'on': False, 'd': False}, {'id': 'd3', 'n': 'LG TV', 'h': 'NVIDIA', 'f': 9, 'bt': False, 'on': True, 'd': False}],
       'app': [{'id': 's1', 'n': 'Google Chrome', 'v': 80, 'm': 0, 'a': 1}, {'id': 's2', 'n': 'Spotify', 'v': 60, 'm': 0, 'a': 0}, {'id': 'sys', 'n': '', 'v': 100, 'm': 0, 'a': 0}]}
NET = {'k': 'wifi', 'n': 'Home 5G', 'q': 88, 'card': True, 'l': [{'id': 'n1', 'n': 'Home 5G', 'q': 88, 'on': True, 'kn': True, 'sec': True}, {'id': 'n2', 'n': 'Phone', 'q': 60, 'on': False, 'kn': True, 'sec': True}, {'id': 'n3', 'n': 'Neighbour', 'q': 20, 'on': False, 'kn': False, 'sec': True}]}
HIDE = {'icons': False, 'bar': False}
TBV = [1]


def icon(s, n=64):
    """a coloured square as a PNG data URL, so the dock looks like one"""
    c = colorsys.hsv_to_rgb((sum(map(ord, s)) * 47 % 360) / 360, .6, .9)
    px = bytes(int(v * 255) for v in c) + b'\xff'
    row = lambda y: b'\0' + b''.join(px if min(x, n - 1 - x) + min(y, n - 1 - y) > 12 else b'\0\0\0\0' for x in range(n))
    part = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    png = b'\x89PNG\r\n\x1a\n' + part(b'IHDR', struct.pack('>IIBBBBB', n, n, 8, 6, 0, 0, 0)) + part(b'IDAT', zlib.compress(b''.join(map(row, range(n))))) + part(b'IEND', b'')
    return b'data:image/png;base64,' + base64.b64encode(png)


def taskbar(p, q, post, body):
    """(code, data, type) for a /__tb/* route"""
    a = dict(x.split('=', 1) for x in q.split('&') if '=' in x)
    js = lambda o: (200, json.dumps(o).encode(), 'application/json')
    if post:
        LOG.append([p + '?' + q, body.decode('utf-8', 'replace')[:500]]); del LOG[:-50]
    if p == '/__tb/test' and post:   # for tests: {'gm': 1} = a game runs, {'dr': '1:0:a5'} = an icon was dropped on the dock
        with COND: TB.update(json.loads(body)); TBV[0] += 1; COND.notify_all()
        return js({'ok': True})
    if p == '/__tb/live':
        with COND:
            if a.get('s') == str(TBV[0]): COND.wait(20)
        return js(dict(TB, s=str(TBV[0])))
    if p == '/__tb/win':
        h, k = a.get('h'), a.get('a')
        with COND:
            for w in TB['w']:
                if k == 'show': w['a'] = int(str(w['h']) == h)
                if str(w['h']) == h and k in ('show', 'min'): w['m'] = int(k == 'min'); w['a'] = int(k == 'show')
            if k == 'close': TB['w'] = [w for w in TB['w'] if str(w['h']) != h]
            if k == 'lang': TB['k'] = h
            TBV[0] += 1; COND.notify_all()
        return js({'ok': True})
    if p == '/__tb/snd':
        if post:
            o = json.loads(body)
            t = next((x for x in SND['app'] if x['id'] == o.get('app')), SND)
            for k in ('v', 'm'):
                if k in o: t[k] = o[k]
            for d in SND['dev']:
                if 'dev' in o: d['d'] = d['id'] == o['dev']; d['on'] = d['on'] or d['d']
                if d['id'] == o.get('off'): d['on'] = d['d'] = False
        return js(SND)
    if p == '/__tb/net': return js(NET)
    if p == '/__tb/hide':
        if post and a.get('k') in HIDE: HIDE[a['k']] = a.get('on') == '1'
        return js(HIDE)
    if p == '/__tb/pin': return js({'id': next((w['p'] for w in TB['w'] if w['g'] == a.get('g') and w['p']), 'a12')})
    if p == '/__tb/open': return js({'ok': True})
    if p == '/__tb/shot': return 200, b'<svg xmlns="http://www.w3.org/2000/svg" width="320" height="200"><rect width="320" height="200" fill="#e8eaf0"/><rect width="320" height="26" fill="#5b6fd6"/></svg>', 'image/svg+xml'
    if p == '/__tb/files': return js([f for f in [{'id': 'f1', 'n': 'Report 2026.pdf', 'd': 'Documents\\Work'}, {'id': 'f2', 'n': 'Звіт.docx', 'd': 'Desktop'}, {'id': 'f3', 'n': 'Discord backup', 'd': 'Downloads'}] if __import__('urllib.parse').parse.unquote(a.get('q', '')).lower() in f['n'].lower()])
    if p == '/__tb/ficon': return 200, icon(q), 'text/plain'
    if p == '/__tb/file': return js({'ok': True})
    if p == '/__tb/icon': return 200, icon(q), 'text/plain'
    return 404, b'no', 'text/plain'

USE = {'on': False, 'a': None}


def usage(q, post):
    """the time in every program (act5.js): a made-up day with a break, so the session is shorter than the day"""
    a = dict(x.split('=', 1) for x in q.split('&') if '=' in x)
    s = int(time.time() // 600)
    if post:
        if 'clear' in a: USE['a'] = []
        else: USE['on'] = a.get('on') == '1'
        return 'ok'
    if 'icon' in a: return icon(a['icon']).decode()
    if USE['a'] is None:
        rnd = random.Random(7); USE['a'] = []
        progs = [('Google Chrome', 'chrome.exe', 0, 5), ('Visual Studio Code', 'code.exe', 0, 5), ('Cyberpunk 2077', 'cyberpunk2077.exe', 1, 3), ('Telegram', 'telegram.exe', 0, 2), ('Spotify', 'spotify.exe', 0, 1), ('Blender', 'blender.exe', 0, 2), ('File Explorer', 'explorer.exe', 0, 1), ('Discord', 'discord.exe', 0, 1), ('Some program with a very long name', 'x.exe', 0, 1), ('', '', 0, 1), ('Microsoft Word', 'winword.exe', 0, 1), ('Steam', 'steam.exe', 0, 1)]
        for i, (n, x, g, w) in enumerate(progs):
            sl = [[k, rnd.randint(10, 60 * w)] for k in range(s - 125, s + 1) if not s - 70 < k < s - 22 and (rnd.random() < .35 + w * .08)]
            USE['a'].append({'id': '%012x' % (i + 1) if n else 'desk', 'n': n, 'x': x, 'g': g, 's': sl})
    if 'id' in a:
        p = next((x for x in USE['a'] if x['id'] == a['id']), {'s': []})
        return json.dumps({'w': [{'n': 'Window %d of this program - a long title' % i, 's': [[k, v // i] for k, v in p['s'][::i]]} for i in range(1, 12)]})
    return json.dumps({'on': USE['on'], 's': s, 'cur': '', 'a': USE['a']})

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
        if p.startswith('/__tb/'):
            return self._send(*taskbar(p, q, self.command == 'POST', body))
        if p == '/__activity':
            return self._send(200, usage(q, self.command == 'POST').encode(), 'application/json')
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
        if p == '/__mediaart':   # the cover: another colour for another title
            return self._send(200, icon(FAKE['/__media']['t'], 96), 'text/plain')
        if p == '/__mediatest' and self.command == 'POST':   # a test changes the song: {"t": "...", "st": 5}
            FAKE['/__media'].update(json.loads(body), an=FAKE['/__media']['an'] + 1); return self._send(200, b'ok', 'text/plain')
        if p == '/__apps/icon':
            return self._send(200, icon(q), 'text/plain')
        if p in ('/__mediacmd', '/__mediakey', '/__apps/run', '/__restart', '/__quit', '/__rects', '/__typing', '/__loose', '/__deskopts', '/__desktop', '/__apps/remove', '/__cursor'):   # what the page asked last: GET /__log
            if p == '/__rects': LOG[:] = [x for x in LOG if x[0] != p]   # only the last hot zones
            LOG.append([self.path, body.decode('utf-8', 'replace')[:2000]]); del LOG[:-50]
            return self._send(200, b'ok', 'text/plain')
        if p == '/__setup/save':
            LOG.append([self.path, body.decode('utf-8', 'replace')])
            return self._send(200, json.dumps({'ok': True, 'n': 'test.yamato'}).encode(), 'application/json')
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
