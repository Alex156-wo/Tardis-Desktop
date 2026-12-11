const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const src=fs.readFileSync('desktop/scene/index.html','utf8').match(/<script>([\s\S]*?)<\/script>/)[1];
const a=src.indexOf('// BEGIN TARDIS GESTURES'),b=src.indexOf('// END TARDIS GESTURES');assert(a>=0&&b>a);
const context=vm.createContext({console,Math,Date,Number,performance:{now:()=>0},W:1200,H:800,t:5,archiveOnly:false,native:false,paused:false,active:true,document:{hidden:false},archiveState:{companion:{pending:[]}},smooth:x=>{x=Math.min(1,Math.max(0,x));return x*x*(3-2*x)},materialization:()=>1,jump(){context.jumps++},jumps:0,localDay:()=> '2026-12-11',saveArchive(){},queueSignal(){return true},locationEvent(){return {}},cardLines:[['Doctor','Hello']],worlds:[['Home']],world:0,announceSignal(){},globalAssert:assert});
vm.runInContext(src.slice(a,b),context);
vm.runInContext(`
const a=globalAssert;
gestureInput(true,.3,.4,true,0);gestureInput(false,.3,.4,true,80);gestureAdvance(481);a.ok(callBeacon);a.equal(callBeacon.target.x,.3);a.equal(nextLanding,null);
callBeacon=null;gestureInput(true,.7,.55,true,1000);gestureInput(false,.7,.55,true,1050);gestureInput(true,.7,.55,true,1220);gestureInput(false,.7,.55,true,1280);a.ok(nextLanding);a.equal(callBeacon,null);a.equal(jumps,0);
shipPose();t=25.7;shipPose();a.equal(jumps,0);t=25.9;const pose=shipPose();a.equal(jumps,1);a.equal(pose.x,.7);a.equal(pose.y,.55);shipPose();a.equal(jumps,1);
gestureInput(true,.45,.4,true,2000);gestureAdvance(2730);a.ok(callBeacon.stabilised);gestureInput(false,.45,.4,true,2800);a.equal(gestureTap,null);
callBeacon=null;gestureInput(true,.2,.2,true,3000);gestureInput(true,.7,.7,true,3150);gestureInput(false,.7,.7,true,3200);gestureAdvance(3800);a.equal(callBeacon,null);
gestureInput(true,.2,.2,false,4000);gestureInput(false,.2,.2,true,4050);gestureAdvance(4500);a.equal(callBeacon,null);
const edge=clampPoint(0,1);a.ok(edge.x>0&&edge.y<1);
`,context);
console.log('Gesture tests passed: single/double/hold disambiguation, deferred landing, movement cancellation and edge clamping');
