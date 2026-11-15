// Run: node extras/tests/run-all.js   (one command for every suite; needs the same CHROME / PUPPETEER paths as the browser tests; Release 1.4 part 27)
const {spawnSync} = require('child_process'), path = require('path');
const suites = ['run-tests.js', 'run-hub-test.js', 'run-hub-browser-test.js', 'run-snow-test.js', 'run-wk-test.js', 'run-widgets-test.js', 'run-ui10-test.js', 'run-host-routes-test.js', 'run-wk36-test.js'];
let bad = 0;
for (const f of suites) {
  const r = spawnSync(process.execPath, [path.join(__dirname, f)], {encoding: 'utf8', timeout: 420000, env: process.env}), out = (r.stdout || '') + (r.stderr || '');
  const ok = (out.match(/^OK/gm) || []).length, fail = (out.match(/^(FAIL|TEST CRASH)/gm) || []).length;
  const good = r.status === 0 && !fail; if (!good) bad++;
  console.log((good ? 'PASS ' : 'FAIL ') + f.padEnd(26) + (ok ? ok + ' checks' : (out.match(/all passed/) ? 'all passed' : '')) + (fail ? '  (' + fail + ' failed)' : ''));
  if (!good) console.log(out.split('\n').filter(l => /^(FAIL|TEST CRASH)/.test(l)).slice(0, 5).join('\n'));
}
process.exit(bad ? 1 : 0);
