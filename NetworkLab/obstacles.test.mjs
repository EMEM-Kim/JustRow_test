import {test} from 'node:test';
import assert from 'node:assert/strict';
import {makeRace,startRace,step} from './simulation.mjs';
import {obstacleCourse} from './obstacles.mjs';
import demo from './maps/demo.mjs';
function stage(type,z,x=0){
 const r=startRace(makeRace('coop',2,'demo'),false);
 const o=r.course.features.find(a=>a.type===type);
 const b=r.boats[0];Object.assign(b,{x,z:o.z+z,speed:4});
 return {r,b,o};
}
test('zero, one and repeated obstacles are isolated',()=>{
 const items=demo.obstacles;
 assert.equal(obstacleCourse({...demo,obstacles:[]}).features.length,0);
 assert.equal(new Set(items.map(o=>o.id)).size,5);
 for(const a of items)for(const b of items){
   const c=obstacleCourse({...demo,obstacles:[a,{...b,id:'other',z:b.z+200}]});
   assert.equal(c.features.length+c.obstacles.length,[a,b].reduce((n,o)=>n+(o.type==='ZigzagRocks'?o.count:1),0));
 }
});
test('zigzag count, orientation, spacing',()=>{
 const c=obstacleCourse({...demo,obstacles:[{...demo.obstacles[0],count:3,spacing:9,rightFirst:true,offset:3}]});
 assert.deepEqual(c.obstacles.map(o=>[o.x,o.z]),[[3,18],[-3,27],[3,36]]);
});
test('gate repels when closed and protects a crossing hull',()=>{
 const {r,b}=stage('TimedGate',-2.9);r.elapsed=4.2;step(r);
 assert.ok(!b.dead&&b.bounceZ<0&&b.impacts===1);
 const p=stage('TimedGate',-2.9);p.r.elapsed=3.94;
 for(let i=0;i<60;i++)step(p.r);
 assert.ok(p.b.z>p.o.z&&p.b.impacts===0);
});
test('log applies lateral kick and rotation, no repeat impulse',()=>{
 const {r,b,o}=stage('RotatingLog',-2.9,1);
 step(r);assert.ok(b.bounceX&&b.turn&&b.impacts===1);step(r);assert.equal(b.impacts,1);
 // X=0 is 1.8 m from the axle, beyond the 1.15 + 0.30 m vertical clearance.
 const p=stage('RotatingLog',-2.9,0);p.r.elapsed=1.97;p.o.clockwise=false;step(p.r);
 assert.equal(p.b.impacts,0);
});
test('pass reduces speed only on entry, bank remains lethal',()=>{
 const {r,b}=stage('NarrowPass',0,2.5);step(r);assert.ok(b.speed<2.4&&b.speed>2.3&&!b.dead);
 b.x=2.5;step(r);assert.ok(b.speed>2.2);
 b.z=8;b.x=8;step(r);assert.equal(b.deathReason,'bank');
});
test('landing uses circular angle difference once',()=>{
 for(const [heading,expected] of [[360,1],[15,1],[16,.6],[-20,.6]]){
  const {r,b}=stage('WaterfallLanding',-.04);b.heading=heading;step(r);
  assert.ok(Math.abs(b.speed-4*Math.exp(-.42/30)*expected)<.001);
  b.z-=.14;step(r);assert.ok(b.speed>expected*3.6);
 }
});
for(const [mode,n] of [['coop',2],['coop',4],['pvp',4]])test('demo finish '+mode+n,()=>{
 const r=startRace(makeRace(mode,n,'demo'),true);
 for(let i=0;i<1800&&r.running;i++)step(r);
 assert.ok(r.boats.every(b=>b.finished&&b.lastFeature==='WaterfallLanding'));
});
