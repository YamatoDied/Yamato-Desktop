const fs=require('fs'),vm=require('vm');
const ex=(f,start,end)=>{const t=fs.readFileSync(require('path').join(__dirname,'..','..','app',f),'utf8');const i=t.indexOf(start);const j=t.indexOf(end,i);return t.slice(i,j)};
let fails=0;const ok=(c,m)=>{if(!c)fails++;console.log((c?'OK   ':'FAIL ')+m)};
// ---- clock tick
const tickSrc=ex('script.js','function tick(ts) {','/* ---------- toast');
function runTick(smooth,analog,hidden){
  const log={raf:0,to:0,hand:0};
  const ctx={state:{clk:{smooth}},document:{hidden,body:{classList:{contains:()=>!analog}}},analogShown:()=>analog&&!hidden,
    lastFrame:0,lastStamp:-1,clockEls:{secondHand:{style:{}},minuteHand:{style:{}},hourHand:{style:{}}},renderTime(){},
    requestAnimationFrame(){log.raf++},setTimeout(){log.to++}};
  ctx.analogShown=()=>analog; vm.createContext(ctx);
  vm.runInContext('var lastFrame=0,lastStamp=-1;'+tickSrc+';tick(1000);',ctx);
  log.hand=ctx.clockEls.secondHand.style.transform?1:0; return log;
}
let r=runTick(true,true,false);  ok(r.raf===1&&r.to===0&&r.hand===1,'clock smooth+analog -> rAF, hands drawn');
r=runTick(false,true,false);     ok(r.raf===0&&r.to===1&&r.hand===1,'clock non-smooth -> 1 s timeout, hands drawn');
r=runTick(true,false,false);     ok(r.raf===0&&r.to===1,'analog off -> 1 s timeout');
r=runTick(true,true,true);       ok(r.raf===0&&r.to===1&&r.hand===0,'paused/hidden -> 1 s timeout, no drawing');
// timeout-path call has ts undefined: hands must still be drawn
{const log={hand:0};const ctx={state:{clk:{smooth:false}},document:{hidden:false},analogShown:()=>true,clockEls:{secondHand:{style:{}},minuteHand:{style:{}},hourHand:{style:{}}},renderTime(){},requestAnimationFrame(){},setTimeout(){}};vm.createContext(ctx);vm.runInContext('var lastFrame=0,lastStamp=-1;'+tickSrc+';tick();',ctx);ok(!!ctx.clockEls.secondHand.style.transform,'timeout-path (ts undefined) still draws the hands');}
// ---- mwLoop
const mwSrc=ex('widgets2.js','function mwLoop() {','\n}\n')+'\n}';
function runMw(o){
  const log={raf:0,to:[]};
  const ctx={state:{hidden:{musicw:o.hiddenW}},document:{hidden:o.hidden},performance:{now:()=>o.now},mwBuild(){},mwDraw(){},mwTimeline(){},
    MD:{st:o.st},MX:{got:o.got},requestAnimationFrame(){log.raf++},setTimeout(f,ms){log.to.push(ms)}};
  vm.createContext(ctx);vm.runInContext(mwSrc+';'+(o.hot?'mwLoop._hot='+o.hot+';':'')+'mwLoop();',ctx);return log;}
r=runMw({st:4,got:false,now:1e3});           ok(r.raf===1,'player playing -> rAF');
r=runMw({st:5,got:true,now:1e3});            ok(r.raf===1,'system audio heard -> rAF');
r=runMw({st:5,got:false,now:1e3,hot:2500});  ok(r.raf===1,'within 2 s tail -> rAF');
r=runMw({st:5,got:false,now:9e3});           ok(r.raf===0&&r.to[0]===250,'idle -> 250 ms timeout');
r=runMw({st:4,got:false,now:1e3,hidden:true});ok(r.raf===0&&r.to[0]===600,'hidden/paused -> 600 ms timeout');
console.log(fails?'FAILED':'ALL PASS');process.exit(fails?1:0);
