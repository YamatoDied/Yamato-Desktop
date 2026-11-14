# Yamato Desktop - Linux backend, part 3: what the Windows host (YamatoHost.cs) has and the first Linux builds did not:
#   * Wallpaper Engine import (Steam libraries on Linux, copy, serve with the API shim)      -> /__we/*, /we/<id>/<file>
#   * updates from GitHub                                                                      -> /__update/*
#   * YouTube link as the wallpaper (yt-dlp downloads the video, the page plays the file)      -> /__yt/*
# Standard library only. Mirrors WeLib / Upd* of YamatoHost.cs, the same JSON the page already understands.
import os, re, sys, json, time, shutil, hashlib, threading, subprocess, zipfile, urllib.request, urllib.error, urllib.parse

DATA_DIR = [None]       # set by yd_host
LK = threading.RLock()

# ============================================================ Wallpaper Engine ============================================================
MAX_FILE, MAX_TOTAL, MAX_FILES = 1610612736, 3221225472, 6000
BAD = set('\\:*?"<>|')
MIME = {".html": "text/html; charset=utf-8", ".htm": "text/html; charset=utf-8", ".js": "application/javascript; charset=utf-8", ".mjs": "application/javascript; charset=utf-8",
        ".css": "text/css; charset=utf-8", ".json": "application/json; charset=utf-8", ".txt": "text/plain; charset=utf-8", ".glsl": "text/plain; charset=utf-8",
        ".frag": "text/plain; charset=utf-8", ".vert": "text/plain; charset=utf-8", ".mtl": "text/plain; charset=utf-8", ".obj": "text/plain; charset=utf-8",
        ".xml": "text/xml; charset=utf-8", ".svg": "image/svg+xml", ".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".gif": "image/gif",
        ".webp": "image/webp", ".bmp": "image/bmp", ".ico": "image/x-icon", ".mp4": "video/mp4", ".m4v": "video/mp4", ".webm": "video/webm", ".ogv": "video/ogg",
        ".mov": "video/quicktime", ".ogg": "audio/ogg", ".opus": "audio/ogg", ".mp3": "audio/mpeg", ".wav": "audio/wav", ".flac": "audio/flac", ".m4a": "audio/mp4",
        ".aac": "audio/mp4", ".woff": "font/woff", ".woff2": "font/woff2", ".ttf": "font/ttf", ".otf": "font/otf", ".wasm": "application/wasm",
        ".glb": "application/octet-stream", ".gltf": "application/octet-stream", ".bin": "application/octet-stream", ".hdr": "application/octet-stream",
        ".ktx2": "application/octet-stream", ".dds": "application/octet-stream", ".fbx": "application/octet-stream"}
WE = {"known": {}, "up_bytes": {}, "up_count": {}, "st": "idle", "msg": "", "id": "", "n": 0, "of": 0, "bytes": 0}

def we_dir(): return os.path.join(DATA_DIR[0], "we")
def id_ok(i): return bool(i) and re.match(r"^w[0-9a-f]{12}$", i) is not None
def mime_of(name): return MIME.get(os.path.splitext(name)[1].lower())

def rel_ok(rel):
    # "/" only, no "..", no drive, no odd characters, at most 12 levels (same rules as the Windows host, so a wallpaper behaves the same on both)
    if not rel or len(rel) > 200: return False
    seg = rel.split("/")
    if len(seg) > 12: return False
    for s in seg:
        if not s or len(s) > 100 or s in (".", "..") or any(c in BAD or ord(c) < 32 for c in s) or s.endswith(".") or s.endswith(" "): return False
    return True

def safe_join(root, rel):
    # the real path must stay inside root (symlinks included)
    full = os.path.realpath(os.path.join(root, *rel.split("/")))
    r = os.path.realpath(root) + os.sep
    return full if full.startswith(r) else None

def resolve_ci(root, rel):
    # wallpapers are made on Windows: project.json says "Video.MP4", the file on disk may be "video.mp4". Linux is case sensitive, so look it up ignoring case.
    p = safe_join(root, rel)
    if p and os.path.isfile(p): return p
    cur = os.path.realpath(root)
    for s in rel.split("/"):
        try: names = os.listdir(cur)
        except OSError: return None
        hit = s if s in names else next((n for n in names if n.lower() == s.lower()), None)
        if hit is None: return None
        cur = os.path.join(cur, hit)
    cur = os.path.realpath(cur)
    return cur if cur.startswith(os.path.realpath(root) + os.sep) and os.path.isfile(cur) else None

def esc_json_text(s):   # kept as plain text: json.dumps does the real escaping
    return s

def libraries():
    home = os.path.expanduser("~")
    steam = [os.path.join(home, ".steam", "steam"), os.path.join(home, ".steam", "root"), os.path.join(home, ".local", "share", "Steam"),
             os.path.join(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"),
             os.path.join(home, "snap", "steam", "common", ".local", "share", "Steam")]
    extra = os.environ.get("YD_STEAM_DIRS")
    if extra: steam += [p for p in extra.split(os.pathsep) if p]
    libs = []
    def add(p):
        try:
            f = os.path.realpath(p)
            if os.path.isdir(f) and f not in libs: libs.append(f)
        except OSError: pass
    for s in steam: add(s)
    for s in list(libs):
        try:
            with open(os.path.join(s, "steamapps", "libraryfolders.vdf"), encoding="utf-8", errors="replace") as f: txt = f.read()
            for m in re.finditer(r'"path"\s+"([^"]+)"', txt): add(m.group(1).replace("\\\\", "\\"))
        except OSError: pass
    return libs

def key_of(d):
    return "w" + hashlib.sha1(d.lower().encode("utf-8")).hexdigest()[:12]

def we_scan():
    found = {}; items = []
    for lib in libraries():
        for sub, tag in (("steamapps/workshop/content/431960", "workshop"), ("steamapps/common/wallpaper_engine/projects/myprojects", "mine"),
                         ("steamapps/common/wallpaper_engine/projects/defaultprojects", "default")):
            root = os.path.join(lib, *sub.split("/"))
            try: dirs = sorted(os.listdir(root))
            except OSError: continue
            for n in dirs:
                if len(items) >= 800: break
                d = os.path.join(root, n)
                try:
                    pj = os.path.join(d, "project.json")
                    if not os.path.isfile(pj) or os.path.getsize(pj) > 65536: continue
                    with open(pj, encoding="utf-8-sig", errors="replace") as f: txt = f.read().strip()
                    if len(txt) < 2 or txt[0] != "{": continue
                    k = key_of(d)
                    if k in found: continue
                    found[k] = d; items.append({"k": k, "s": tag, "d": n, "j": txt})
                except OSError: continue
    with LK: WE["known"] = found
    return {"ok": True, "libs": len(libraries()), "items": items}

def read_preview(d, name):
    if not name or not rel_ok(name): return None, None
    m = mime_of(name)
    if not m or not m.startswith("image/"): return None, None
    p = resolve_ci(d, name)
    try:
        if not p or os.path.getsize(p) > 12582912: return None, None
        with open(p, "rb") as f: return f.read(), m
    except OSError: return None, None

def we_thumb(key, id_, name):
    if key and id_ok(key):
        with LK: d = WE["known"].get(key)
        return read_preview(d, name) if d else (None, None)
    if id_ and id_ok(id_): return read_preview(os.path.join(we_dir(), id_), name)
    return None, None

def add_all(root, rel, files, depth):
    if depth > 8 or len(files) > MAX_FILES: return
    cur = os.path.join(root, *rel.split("/")) if rel else root
    try: names = sorted(os.listdir(cur))
    except OSError: return
    for n in names:
        p = os.path.join(cur, n); r = rel + "/" + n if rel else n
        if os.path.islink(p) and not os.path.realpath(p).startswith(os.path.realpath(root) + os.sep): continue
        if os.path.isdir(p): add_all(root, r, files, depth + 1)
        elif os.path.isfile(p): files.append(r)

def we_import(key, typ, file, prev):
    with LK:
        d = WE["known"].get(key) if id_ok(key) else None
        if not d: return {"ok": False, "err": "unknown"}
        if WE["st"] == "run": return {"ok": False, "err": "busy"}
        if file and not rel_ok(file): return {"ok": False, "err": "file"}
        if prev and not rel_ok(prev): return {"ok": False, "err": "preview"}
        WE.update(st="run", msg="", id=key, n=0, of=0, bytes=0)
    threading.Thread(target=copy_job, args=(d, os.path.join(we_dir(), key), typ, file, prev), daemon=True).start()
    return {"ok": True}

def copy_job(src, dest, typ, file, prev):
    try:
        want = ["project.json"]
        if prev: want.append(prev)
        if typ == "web": add_all(src, "", want, 0)
        elif typ == "video" and file: want.append(file)
        seen = set(); files = []; total = 0
        for rel in want:
            if rel.lower() in seen or not rel_ok(rel) or mime_of(rel) is None: continue
            seen.add(rel.lower())
            sp = resolve_ci(src, rel)
            if not sp or os.path.getsize(sp) > MAX_FILE: continue
            # keep the name the wallpaper itself uses (project.json says "Video.MP4"): the copy is made under that name
            total += os.path.getsize(sp); files.append((rel, sp))
        if total > MAX_TOTAL:
            with LK: WE.update(st="err", msg="too big")
            return
        with LK: WE["of"] = len(files)
        if os.path.isdir(dest): shutil.rmtree(dest)
        os.makedirs(dest, exist_ok=True)
        for rel, sp in files:
            dp = safe_join(dest, rel)
            if not dp: continue
            os.makedirs(os.path.dirname(dp), exist_ok=True)
            shutil.copyfile(sp, dp)
            with LK: WE["n"] += 1; WE["bytes"] += os.path.getsize(dp)
        with LK: WE["st"] = "done"
    except Exception as e:
        shutil.rmtree(dest, ignore_errors=True)
        with LK: WE.update(st="err", msg=str(e))

def we_job():
    with LK: return {"st": WE["st"], "n": WE["n"], "of": WE["of"], "bytes": WE["bytes"], "id": WE["id"], "msg": WE["msg"]}

def we_upload(id_, rel, rfile, n):
    """one file of a wallpaper folder picked / dropped on the page; returns the HTTP code"""
    if not id_ok(id_) or not rel_ok(rel) or mime_of(rel) is None: return 400
    with LK:
        if len(WE["up_bytes"]) > 60: WE["up_bytes"].clear(); WE["up_count"].clear()
        used = WE["up_bytes"].get(id_, 0); cnt = WE["up_count"].get(id_, 0)
    if used > MAX_TOTAL or cnt >= MAX_FILES: return 413
    d = os.path.join(we_dir(), id_); full = safe_join(d, rel)
    if not full: return 400
    if n > MAX_FILE or used + n > MAX_TOTAL: return 413
    part = full + ".part"; total = 0
    try:
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(part, "wb") as f:
            left = n
            while left > 0:
                chunk = rfile.read(min(65536, left))
                if not chunk: break
                f.write(chunk); left -= len(chunk); total += len(chunk)
        if total != n: raise IOError("short body")
        os.replace(part, full)
    except Exception:
        try: os.remove(part)
        except OSError: pass
        return 500
    with LK: WE["up_bytes"][id_] = used + total; WE["up_count"][id_] = cnt + 1
    return 200

def we_list():
    items = []
    try:
        for n in sorted(os.listdir(we_dir())):
            if not id_ok(n): continue
            pj = os.path.join(we_dir(), n, "project.json")
            try:
                if os.path.getsize(pj) > 262144: continue
                with open(pj, encoding="utf-8-sig", errors="replace") as f: items.append({"id": n, "j": f.read().strip()})
            except OSError: continue
    except OSError: pass
    return {"ok": True, "items": items}

def we_delete(id_):
    if not id_ok(id_): return False
    shutil.rmtree(os.path.join(we_dir(), id_), ignore_errors=True)
    with LK: WE["up_bytes"].pop(id_, None); WE["up_count"].pop(id_, None)
    return True

def we_inject(html):
    tag = '<script src="/weshim.js"></script>'
    m = re.search(r"<head[^>]*>", html, re.I)
    if m: return html[:m.end()] + tag + html[m.end():]
    m = re.match(r"\s*<!doctype[^>]*>", html, re.I)
    if m: return html[:m.end()] + tag + html[m.end():]
    return tag + html

def we_serve(h, raw):
    """GET /we/<id>/<file>; h = the request handler"""
    host = h.headers.get("Host", "")
    sl = raw.find("/")
    if sl < 0 or not (host.startswith("127.0.0.1:") or host.startswith("localhost:")): return h.text(404, "not found")
    id_ = raw[:sl]; rel = urllib.parse.unquote(raw[sl + 1:])
    mime = mime_of(rel) if rel_ok(rel) else None
    if not id_ok(id_) or not mime: return h.text(404, "not found")
    full = resolve_ci(os.path.join(we_dir(), id_), rel)
    if not full: return h.text(404, "not found")
    extra = {"Access-Control-Allow-Origin": "*", "X-Content-Type-Options": "nosniff"}   # the sandboxed frame has no origin
    if mime.startswith("text/html"):
        if os.path.getsize(full) > 8388608: return h.text(413, "too big")
        with open(full, "r", encoding="utf-8-sig", errors="replace") as f: html = f.read()
        extra["Content-Security-Policy"] = "sandbox allow-scripts"
        return h.send_bytes(200, mime, we_inject(html).encode("utf-8"), extra)
    return h.send_file(full, mime, extra)

# ============================================================ GitHub updates ============================================================
REPO = "YamatoDied/Yamato-Desktop"
GH_API_LATEST = "https://api.github.com/repos/%s/releases/latest" % REPO
UPD = {"stage": "idle", "pct": 0, "msg": "", "cache": None, "cache_t": -1e9}
APP_VERSION = [""]
DST = [None]          # tests: install into another folder
REEXEC = [None]       # yd_host sets: callback that restarts the whole program after an update

def upd_allowed(u):
    try: x = urllib.parse.urlparse(u)
    except Exception: return False
    if x.scheme != "https": return False
    if x.hostname == "github.com": return x.path.lower().startswith("/%s/" % REPO.lower())
    if x.hostname == "api.github.com": return x.path.lower().startswith("/repos/%s/" % REPO.lower())
    return False

class _Redirect(urllib.request.HTTPRedirectHandler):
    # GitHub sends the file to its own storage; allow only https and only GitHub hosts
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        x = urllib.parse.urlparse(newurl)
        if x.scheme != "https" or not (x.hostname or "").endswith(("github.com", "githubusercontent.com")): raise urllib.error.URLError("bad redirect")
        return super().redirect_request(req, fp, code, msg, headers, newurl)

def _open(url, accept="application/vnd.github+json", timeout=20):
    rq = urllib.request.Request(url, headers={"User-Agent": "YamatoDesktop/" + APP_VERSION[0], "Accept": accept})
    return urllib.request.build_opener(_Redirect).open(rq, timeout=timeout)

def upd_check(force, notify=False):
    cur = APP_VERSION[0]
    with LK:
        if not force and UPD["cache"] and time.time() - UPD["cache_t"] < 600: return UPD["cache"]
    try:
        with _open(GH_API_LATEST, timeout=15) as r: body = json.loads(r.read(4194304).decode("utf-8"))
        if not isinstance(body, dict): raise ValueError("bad answer")
        res = {"ok": True, "current": cur, "release": body}
        with LK: UPD["cache"] = res; UPD["cache_t"] = time.time()
    except urllib.error.HTTPError as e:
        res = {"ok": False, "current": cur, "error": "no-release" if e.code == 404 else "rate-limit" if e.code in (403, 429) else "http %d" % e.code}
    except Exception:
        res = {"ok": False, "current": cur, "error": "offline"}
    return res

def upd_status():
    with LK: return {"stage": UPD["stage"], "pct": UPD["pct"], "msg": UPD["msg"]}

def _set(stage, pct=0, msg=""):
    with LK: UPD.update(stage=stage, pct=pct, msg=msg)

def upd_start(url, tag):
    with LK:
        if UPD["stage"] in ("downloading", "unpacking", "applying"): return False
        UPD.update(stage="downloading", pct=0, msg="")
    def run():
        try: upd_run(url, tag)
        except urllib.error.URLError: _set("error", 0, "download-failed")
        except Exception as e: _set("error", 0, str(e)[:120])
    threading.Thread(target=run, daemon=True).start()
    return True

def find_root(d, depth):
    if os.path.isfile(os.path.join(d, "app", "index.html")) and os.path.isfile(os.path.join(d, "linux", "yd_host.py")): return d
    if depth <= 0: return None
    try:
        for n in sorted(os.listdir(d)):
            p = os.path.join(d, n)
            if os.path.isdir(p):
                r = find_root(p, depth - 1)
                if r: return r
    except OSError: pass
    return None

def upd_run(url, tag):
    base = os.path.join(DATA_DIR[0], "update"); shutil.rmtree(base, ignore_errors=True); os.makedirs(base)
    zp = os.path.join(base, "pkg.zip"); ex = os.path.join(base, "x")
    with _open(url, accept="application/octet-stream", timeout=30) as r, open(zp, "wb") as f:
        total = int(r.headers.get("Content-Length") or 0); got = 0
        while True:
            chunk = r.read(262144)
            if not chunk: break
            got += len(chunk); f.write(chunk)
            if got > 1073741824: _set("error", 0, "too-big"); return
            if total: _set("downloading", min(99, got * 100 // total))
    _set("unpacking", 100)
    try:
        with zipfile.ZipFile(zp) as z:
            if sum(i.file_size for i in z.infolist()) > 2147483648: _set("error", 0, "too-big"); return
            root_abs = os.path.realpath(ex) + os.sep
            for i in z.infolist():     # no zip-slip: every name must stay inside the folder
                if not os.path.realpath(os.path.join(ex, i.filename)).startswith(root_abs): _set("error", 0, "bad-package"); return
            z.extractall(ex)
    except zipfile.BadZipFile:
        _set("error", 0, "unpack-failed"); return
    src = find_root(ex, 4)
    if not src: _set("error", 0, "bad-package"); return      # a Windows-only archive: there is no linux folder inside
    dst = DST[0] or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    _set("applying", 100)
    bak = os.path.join(base, "backup"); parts = ("app", "linux", "extras")
    for p in parts:
        if os.path.isdir(os.path.join(dst, p)): shutil.copytree(os.path.join(dst, p), os.path.join(bak, p))
    try:
        for p in parts:
            if os.path.isdir(os.path.join(src, p)): shutil.copytree(os.path.join(src, p), os.path.join(dst, p), dirs_exist_ok=True)
        for fn in ("README.txt", "README.md", "DEV-NOTES.md"):
            if os.path.isfile(os.path.join(src, fn)): shutil.copyfile(os.path.join(src, fn), os.path.join(dst, fn))
        os.chmod(os.path.join(dst, "linux", "yamato-desktop"), 0o755)
    except Exception as e:
        for p in parts:     # restore the old files
            if os.path.isdir(os.path.join(bak, p)): shutil.copytree(os.path.join(bak, p), os.path.join(dst, p), dirs_exist_ok=True)
        _set("error", 0, "apply: %s" % e); return
    shutil.rmtree(ex, ignore_errors=True)
    time.sleep(0.8)
    if REEXEC[0]: REEXEC[0]()

def open_url(u):
    for exe in ("xdg-open", "gio", "kde-open", "kde-open5"):
        p = shutil.which(exe)
        if p:
            try: subprocess.Popen([p] + (["open"] if exe == "gio" else []) + [u], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL); return True
            except OSError: pass
    return False

# ============================================================ YouTube as the wallpaper ============================================================
YT = {"st": "idle", "pct": 0, "msg": "", "f": "", "title": "", "url": ""}
YT_HOSTS = ("youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtu.be", "www.youtu.be")
YT_RUN = [None]           # tests put a fake runner here: YT_RUN[0](cmd, on_line) -> exit code
MEDIA_DIR = [None]

def yt_url_ok(u):
    try: x = urllib.parse.urlparse((u or "").strip())
    except Exception: return None
    if x.scheme not in ("https", "http") or (x.hostname or "").lower() not in YT_HOSTS or len(u) > 300: return None
    h = x.hostname.lower(); q = urllib.parse.parse_qs(x.query)
    vid = None
    if h.endswith("youtu.be"): vid = x.path.strip("/").split("/")[0]
    elif x.path == "/watch": vid = (q.get("v") or [""])[0]
    else:
        m = re.match(r"^/(shorts|live|embed|v)/([\w-]{6,20})", x.path)
        if m: vid = m.group(2)
    if not vid or not re.match(r"^[\w-]{6,20}$", vid): return None
    return "https://www.youtube.com/watch?v=" + vid        # a clean link: playlists and tracking parameters are dropped

def yt_find():
    p = shutil.which("yt-dlp")
    if p: return [p]
    for c in (os.path.join(os.path.dirname(sys.executable), "yt-dlp"), os.path.join(DATA_DIR[0], "bin", "yt-dlp")):
        if os.path.isfile(c) and os.access(c, os.X_OK): return [c]
    try:
        if subprocess.run([sys.executable, "-m", "yt_dlp", "--version"], capture_output=True, timeout=15).returncode == 0: return [sys.executable, "-m", "yt_dlp"]
    except Exception: pass
    return None

def yt_install():
    # inside the venv made by install.sh pip may install it; outside a venv we do not touch the system
    if sys.prefix == getattr(sys, "base_prefix", sys.prefix): return False
    try: return subprocess.run([sys.executable, "-m", "pip", "install", "--upgrade", "yt-dlp"], capture_output=True, timeout=300).returncode == 0
    except Exception: return False

def yt_start(url, quality):
    u = yt_url_ok(url)
    if not u: return {"ok": False, "err": "bad-url"}
    q = quality if quality in (480, 720, 1080, 1440) else 1080
    with LK:
        if YT["st"] == "run": return {"ok": False, "err": "busy"}
        YT.update(st="run", pct=0, msg="", f="", title="", url=u)
    threading.Thread(target=yt_job, args=(u, q), daemon=True).start()
    return {"ok": True}

def yt_cmd(exe, u, q, out_tpl, ffmpeg):
    if ffmpeg:   # best picture + sound, merged into webm (plays in every Chromium build, no H.264 needed)
        fmt = "bv*[height<=%d][ext=webm]+ba[ext=webm]/bv*[height<=%d][ext=mp4]+ba[ext=m4a]/b[height<=%d]/b" % (q, q, q)
        mrg = ["--merge-output-format", "webm/mp4"]
    else:        # no ffmpeg: only ready files with picture and sound in one (usually up to 720p)
        fmt = "b[height<=%d][ext=mp4]/b[height<=%d][ext=webm]/b[ext=mp4]/b[ext=webm]" % (min(q, 720), min(q, 720)); mrg = []
    return exe + ["--no-playlist", "--no-warnings", "--newline", "--no-part", "--max-filesize", "1500M", "--socket-timeout", "20", "--retries", "3",
                  "-f", fmt] + mrg + ["-o", out_tpl, "--progress-template", "download:YDP %(progress._percent_str)s",
                  "--print", "after_move:YDF\t%(title)s\t%(filepath)s", "--no-simulate", "--", u]

def yt_job(u, q):
    try:
        exe = yt_find()
        if not exe:
            with LK: YT.update(msg="installing")
            if yt_install(): exe = yt_find()
        if not exe:
            with LK: YT.update(st="err", msg="no-ytdlp")
            return
        os.makedirs(MEDIA_DIR[0], exist_ok=True)
        stamp = "bg_%d" % (time.time_ns() // 100)
        cmd = yt_cmd(exe, u, q, os.path.join(MEDIA_DIR[0], stamp + ".%(ext)s"), bool(shutil.which("ffmpeg")))
        res = {"f": "", "title": "", "tail": ""}
        def on_line(line):
            line = line.rstrip("\n")
            m = re.match(r"YDP\s+([\d.]+)%", line.strip())
            if m:
                with LK: YT["pct"] = min(99, int(float(m.group(1))))
            elif line.startswith("YDF\t"):
                parts = line.split("\t"); res["title"] = parts[1][:120]; res["f"] = os.path.basename(parts[2])
            elif line.strip(): res["tail"] = line.strip()[-160:]
        code = (YT_RUN[0] or run_lines)(cmd, on_line)
        f = res["f"]
        if code == 0 and not f:      # the print line can be missing in old yt-dlp: look for the file by its stamp
            f = next((n for n in os.listdir(MEDIA_DIR[0]) if n.startswith(stamp + ".")), "")
        if code != 0 or not f or not re.match(r"^bg_\d+\.(mp4|webm)$", f) or not os.path.isfile(os.path.join(MEDIA_DIR[0], f)):
            for n in os.listdir(MEDIA_DIR[0]):      # no half-files left behind
                if n.startswith(stamp + "."): os.remove(os.path.join(MEDIA_DIR[0], n))
            with LK: YT.update(st="err", msg=("too-big" if "larger than" in res["tail"] else "failed: " + res["tail"]) if res["tail"] else "failed")
            return
        with LK: YT.update(st="done", pct=100, f=f, title=res["title"], msg="")
    except Exception as e:
        with LK: YT.update(st="err", msg="failed: %s" % e)

def run_lines(cmd, on_line):
    p = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace", env=dict(os.environ, PYTHONUNBUFFERED="1"))
    t0 = time.time()
    for line in p.stdout:
        on_line(line)
        if time.time() - t0 > 3600: p.kill(); return 1
    return p.wait()

def yt_status():
    with LK: return dict(YT)

def yt_find_track(q):
    """Release 1.4 part 22: a liked track (only a name) -> the YouTube video id, so the Media Hub plays it inside the tile. yt-dlp "ytsearch1:" only looks it up, nothing is downloaded."""
    q = re.sub(r'[\x00-\x1f"\\]', " ", str(q or "")).strip()
    if len(q) < 2 or len(q) > 150: return {"ok": False, "err": "bad-query"}
    exe = yt_find()
    if not exe: return {"ok": False, "err": "no-ytdlp"}
    try:
        r = subprocess.run(exe + ["--no-playlist", "--no-warnings", "--no-cache-dir", "--socket-timeout", "10", "--playlist-items", "1",
                                  "--print", "YDS|%(id)s|%(duration)s|%(channel)s|%(title)s", "--", "ytsearch1:" + q],
                           capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=30)
    except Exception: return {"ok": False, "err": "not-found"}
    for line in (r.stdout or "").splitlines():
        p = line.split("|", 4) if line.startswith("YDS|") else []
        if len(p) == 5 and re.fullmatch(r"[A-Za-z0-9_-]{11}", p[1].strip()):
            try: dur = int(float(p[2]))
            except Exception: dur = 0
            if not 0 <= dur <= 86400: dur = 0
            return {"ok": True, "id": p[1].strip(), "dur": dur, "author": ("" if p[3].strip() == "NA" else p[3].strip())[:80], "title": p[4].strip()[:160]}
    return {"ok": False, "err": "not-found"}
