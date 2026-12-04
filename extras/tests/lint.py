"""Static check of app/*.js as the browser sees them: one global scope, in the order of index.html.

    py -I extras/tests/lint.py

Needs deno.exe (any copy): set DENO=path or have it in PATH. Prints names that exist nowhere (no-undef), assignments to consts and other sure bugs.
Written after two bugs that only showed with REAL settings: a name missing in sanitize(), a syntax error that killed a whole file."""
import json, os, re, shutil, subprocess, sys, tempfile

APP = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'app')
DENO = os.environ.get('DENO') or shutil.which('deno')
if not DENO:
    sys.exit('deno.exe not found: set DENO=path')
html = open(os.path.join(APP, 'index.html'), encoding='utf-8').read()
html = re.sub(r'<!--.*?-->', '', html, flags=re.S)
files, starts, out, line = [], [], [], 1
for f in re.findall(r'<script src="([^"]+)"', html):
    t = open(os.path.join(APP, f), encoding='utf-8-sig').read().replace('\r\n', '\n')
    files.append(f); starts.append(line); out.append(t + '\n'); line += t.count('\n') + 1
d = tempfile.mkdtemp(prefix='yd_lint_')
p = os.path.join(d, 'all.js')
open(p, 'w', encoding='utf-8', newline='\n').write(''.join(out))
RULES = 'no-undef,no-const-assign,no-dupe-keys,no-dupe-args,no-unreachable,no-redeclare,no-func-assign,no-self-assign,use-isnan,valid-typeof,no-class-assign,no-unsafe-negation,no-dupe-else-if,no-this-before-super'
env = dict(os.environ, DENO_DIR=d, DENO_NO_UPDATE_CHECK='1')
r = subprocess.run([DENO, 'lint', '--rules-tags=', '--rules-include=' + RULES, '--json', p], capture_output=True, text=True, encoding='utf-8', env=env)
j = json.loads(r.stdout)


def where(n):
    i = max(k for k, s in enumerate(starts) if s <= n)
    return '%s:%d' % (files[i], n - starts[i] + 1)


bad = 0
for e in j.get('errors', []):
    print('SYNTAX', e.get('message', '')[:300]); bad += 1
seen = set()
set_by_window = set(re.findall(r'window\.(\w+)\s*=[^=]', ''.join(out)))   # window.x = ... in any file: fine to use as x
BROWSER = set('DOMMatrix DOMRect ResizeObserver IntersectionObserver Image getSelection WheelEvent Element PointerEvent MouseEvent screen NodeFilter CSS document Document PerformanceObserver getComputedStyle innerWidth innerHeight cancelAnimationFrame XMLHttpRequest MutationObserver YD_MON'.split())
for x in j.get('diagnostics', []):
    n = x['range']['start']['line']; k = (x['code'], x['message'])
    name = x['message'].split(' ')[0]
    if k in seen or (x['code'] == 'no-undef' and (name in BROWSER or name in set_by_window)):
        continue
    seen.add(k); bad += 1
    print('%-22s %-16s %s' % (where(n), x['code'], x['message']))
print('%d files, %d findings' % (len(files), bad))
shutil.rmtree(d, ignore_errors=True)
