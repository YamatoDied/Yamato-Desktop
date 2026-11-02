// Run: node extras/tests/run-mega-test.js   (part 40: the editor must not be frozen by a late /__fs answer)
const fs = require('fs'), path = require('path'), vm = require('vm');
const src = fs.readFileSync(path.join(__dirname, '..', '..', 'app', 'mega.js'), 'utf8');
let fail = 0; const ok = (c, m) => { if (!c) fail++; console.log((c ? 'OK   ' : 'FAIL ') + m); };
function run(editorOpensBeforeAnswer, cov) {
  const cls = new Set(), eo = {classList: {contains: c => c === 'open' && eo.open}}; eo.open = false;
  let loadCb = null, every = null, answer = null;
  const doc = {documentElement: {classList: {toggle: (c, v) => { v ? cls.add(c) : cls.delete(c); }, contains: c => cls.has(c)}}, getElementById: () => eo, dispatchEvent() {}};
  Object.defineProperty(doc, 'hidden', {configurable: true, get: () => false});
  const ctx = {document: doc, Document: {prototype: {}}, Event: function () {}, YD_MON: 0, HOST: true, URL: {createObjectURL: () => ''}, Blob: function () {},
    Worker: function () { this.terminate = () => {}; }, setTimeout() {}, setInterval() {}, performance: {now: () => 0},
    fetch: () => ({then: f => ({then: g => { answer = () => g({cov: cov, afk: false}); return {catch() {}}; }})})};
  ctx.window = ctx; ctx.addEventListener = (n, f) => { if (n === 'load') loadCb = f; };
  Object.defineProperty(ctx.Document.prototype, 'hidden', {get() { return false; }, configurable: true});
  vm.createContext(ctx); vm.runInContext(src, ctx);
  ctx.ydEvery = (ms, f) => { every = f; };
  loadCb(); every();            // poll with the editor closed: the request goes out
  eo.open = editorOpensBeforeAnswer; answer();   // the answer arrives
  return cls.has('yd-paused');
}
ok(run(false, true) === true,  'covered + editor closed -> picture sleeps (unchanged)');
ok(run(true, true) === false,  'covered answer arrives after the editor opened -> NOT paused');
ok(run(false, false) === false,'not covered -> awake');
process.exit(fail ? 1 : 0);
