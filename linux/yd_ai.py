# Cloud / local AI bridge for the Linux host (same rules as the Windows host, see "Cloud AI bridge (4.10)" in YamatoHost.cs):
# the page never sees an API key; /__ai/call forwards ONE request to the provider's fixed address and adds the key header.
import os, json, re, threading, ipaddress, urllib.request, urllib.error, urllib.parse

IDS = ["openai", "anthropic", "gemini", "openrouter", "groq", "custom"]
KIND = {"openai": "openai", "openrouter": "openai", "groq": "openai", "custom": "openai", "anthropic": "anthropic", "gemini": "gemini"}
BASE = {"openai": "https://api.openai.com/v1", "openrouter": "https://openrouter.ai/api/v1", "groq": "https://api.groq.com/openai/v1",
        "anthropic": "https://api.anthropic.com", "gemini": "https://generativelanguage.googleapis.com"}
LOCK = threading.Lock()
_keys = None
DATA_DIR = [None]       # set by yd_host

def key_file(): return os.path.join(DATA_DIR[0], "ai_keys.json")

def _load():
    global _keys
    if _keys is not None: return
    _keys = {}
    try:
        with open(key_file(), "r", encoding="utf-8") as f:
            d = json.load(f)
        for k, v in d.items():
            if k in IDS and isinstance(v, str) and v: _keys[k] = v
    except Exception:
        pass                    # missing / damaged: start empty, the user enters the key again

def _save():
    try:
        os.makedirs(DATA_DIR[0], exist_ok=True)
        tmp = key_file() + ".tmp"
        fd = os.open(tmp, os.O_WRONLY | os.O_CREAT | os.O_TRUNC, 0o600)      # readable by this Linux user only
        with os.fdopen(fd, "w", encoding="utf-8") as f: json.dump(_keys, f)
        os.replace(tmp, key_file()); os.chmod(key_file(), 0o600)
        return True
    except Exception:
        return False

def err(msg):
    return json.dumps({"error": {"message": re.sub(r"[\r\n]+", " ", str(msg).replace("\\", "\\\\").replace('"', "'"))}})

def base_url(p, custom):
    if p != "custom": return BASE.get(p)
    try:
        u = urllib.parse.urlsplit((custom or "").strip())
        if u.scheme not in ("http", "https") or not u.hostname or u.username or u.password: return None
        if u.scheme == "http":      # plain http only for this computer (LM Studio, Ollama...): a remote key must never travel unencrypted
            h = u.hostname
            try: loop = ipaddress.ip_address(h).is_loopback
            except ValueError: loop = h == "localhost"
            if not loop: return None
        return (u.scheme + "://" + u.netloc + u.path).rstrip("/")
    except Exception:
        return None

def path_ok(up):
    return up.startswith("/") and not up.startswith("//") and "://" not in up and ".." not in up and not any(c in up for c in "\\@\r\n")

def keys_json():
    with LOCK:
        _load(); return json.dumps({i: (i in _keys) for i in IDS})

def set_key(p, raw):
    key = "".join(ch for ch in raw.decode("utf-8", "replace") if 32 < ord(ch) < 127)   # no spaces / control chars: it goes into a header
    if len(key) > 400: return 400, "too long"
    with LOCK:
        _load()
        if not key: _keys.pop(p, None)
        else: _keys[p] = key
        ok = _save()
    return (200, "ok") if ok else (500, "could not save the key")

def call(p, query, body):
    """returns (status, bytes)"""
    base = base_url(p, query.get("base"))
    if base is None: return 400, err("bad server address").encode()
    up = query.get("u", "")
    if not path_ok(up): return 400, b"bad path"
    is_get = query.get("m") == "GET"
    with LOCK:
        _load(); api_key = _keys.get(p)
    if api_key is None and p != "custom": return 401, err("no API key saved for this provider").encode()
    if not is_get and not body: return 400, b"bad"
    h = {"User-Agent": "YamatoDesktop"}
    kind = KIND[p]
    if kind == "anthropic": h["x-api-key"] = api_key; h["anthropic-version"] = "2023-06-01"
    elif kind == "gemini": h["x-goog-api-key"] = api_key
    else:
        if api_key: h["Authorization"] = "Bearer " + api_key
        if p == "openrouter": h["X-Title"] = "Yamato Desktop"
    if not is_get: h["Content-Type"] = "application/json"
    req = urllib.request.Request(base + up, data=None if is_get else body, headers=h, method="GET" if is_get else "POST")
    try:
        with urllib.request.urlopen(req, timeout=20 if is_get else 180) as r:
            return r.status, r.read()
    except urllib.error.HTTPError as e:         # provider errors go to the page as they are (it shows the provider's own message)
        return e.code, e.read()
    except Exception as e:
        t = "timeout: the server did not answer in time" if "timed out" in str(e) else "cannot reach the server (%s)" % getattr(e, "reason", e)
        return 502, err(t).encode()

def ollama_base():
    h = (os.environ.get("OLLAMA_HOST") or "").strip()
    if not h: return "http://127.0.0.1:11434"
    if "://" not in h: h = "http://" + h
    try:
        u = urllib.parse.urlsplit(h)
        host = "127.0.0.1" if u.hostname in ("0.0.0.0", "::") else u.hostname
        return "%s://%s:%d" % (u.scheme, host, u.port or 11434)
    except Exception:
        return "http://127.0.0.1:11434"

def ollama(chat, body, base=None):
    url = (base or ollama_base()) + ("/api/chat" if chat else "/api/tags")
    req = urllib.request.Request(url, data=body if chat else None, headers={"Content-Type": "application/json"}, method="POST" if chat else "GET")
    try:
        with urllib.request.urlopen(req, timeout=300 if chat else 4) as r:
            return 200, r.read()
    except urllib.error.HTTPError as e:
        return 502, e.read()
    except Exception as e:
        return 502, (b"ollama timeout (model too slow or still loading)" if "timed out" in str(e) else b"ollama unreachable")
