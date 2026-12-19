import test from 'node:test';
import assert from 'node:assert/strict';
import {makeRace,step,stroke} from './simulation.mjs';
test('correct passage does not snap an angled, partially cleared boat back in front of the gate',()=>{
 const r=makeRace('coop',2,'chapter2'),b=r.boats[0];r.running=true;
 b.x=-3.7;b.z=58;b.heading=45;b.speed=2;b.gateOpen=true;
 step(r);assert.ok(b.z>58);assert.equal(b.dead,false);assert.equal(b.gateOpen,true);
});
test('gate pillar gives one outward bounce and leaves room to steer through',()=>{
 const r=makeRace('coop',2,'chapter2'),b=r.boats[0];r.running=true;
 b.x=0;b.z=53.5;b.speed=3;step(r);
 assert.equal(b.dead,false);assert.ok(b.bounceZ<0);const impactZ=b.z,ready=b.gateReady;
 for(let i=0;i<20;i++)step(r);
 assert.ok(b.z<impactZ-.2);assert.equal(b.gateReady,ready);assert.equal(b.dead,false);
 b.x=-4.5;r.auto=true;for(let i=0;i<2400&&r.running;i++)step(r);
 assert.equal(b.finished,true);assert.equal(b.dead,false);
});
test('persistent boat contact does not retrigger impact every frame',()=>{
 const r=makeRace('pvp',4);r.running=true;
 for(let i=0;i<30;i++){r.boats[0].x=0;r.boats[1].x=2.49;r.boats[0].z=r.boats[1].z=0;step(r);}
 assert.equal(r.collisions,1);
});
test('all start positions are clear and allow balanced rowing immediately',()=>{
 for(const chapter of ['tutorial','chapter1','chapter2'])for(const [mode,count] of [['coop',2],['coop',4],['pvp',4]]){
  const r=makeRace(mode,count,chapter);r.running=true;
  for(const b of r.boats)for(let seat=0;seat<(mode==='coop'?count:2);seat++)stroke(r,b.id,seat%2,seat);
  for(let i=0;i<30;i++)step(r);
  for(const b of r.boats){assert.equal(b.dead,false);assert.ok(b.z>1);assert.equal(b.obstacleHits,0);assert.equal(b.gateReady,0);}
 }
});
test('one rowing stroke gives a prompt push, short follow-through, then settles without extra input',()=>{
 const r=makeRace('coop',2),b=r.boats[0];r.running=true;stroke(r,0,0,0);stroke(r,0,1,1);
 const immediate=b.speed;assert.ok(immediate>1&&immediate<2.3);
 for(let i=0;i<4;i++)step(r);assert.ok(b.speed>immediate);const peak=b.speed;
 for(let i=0;i<90;i++)step(r);
 assert.ok(b.speed<peak*.5);assert.ok(b.rowPulse<1e-8);assert.equal(b.left,1);assert.equal(b.right,1);assert.ok(b.z>0);
});
