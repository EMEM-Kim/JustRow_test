import test from 'node:test';
import assert from 'node:assert/strict';
import {makeRace,step,resumeRace,stroke} from './simulation.mjs';
import {cleanName,localRoster,nextChapter} from './local-play.mjs';
test('current moves an idle boat, slows at questions, ramps gently and pauses with game',()=>{
 const r=makeRace('coop',2,'chapter2'),b=r.boats[0];r.running=true;
 for(let i=0;i<300;i++)step(r);assert.ok(b.z>9.9&&b.z<10.1);assert.equal(b.left,0);
 b.z=25;step(r);assert.equal(b.current,.4);
 for(let i=0;i<900;i++)step(r);assert.ok(b.current>.6&&b.current<=.85);
 r.running=false;const z=b.z;step(r);assert.equal(b.z,z);
});
test('wrong door is lethal, preserves mistake on respawn, correct gate still opens',()=>{
 const r=makeRace('coop',2,'chapter2'),b=r.boats[0];r.running=true;b.x=4.5;b.z=53.35;b.speed=5;
 step(r);assert.equal(b.dead,true);assert.equal(b.deathReason,'wrongGate');assert.equal(b.attempts[0].correct,false);assert.equal(b.current,0);assert.equal(stroke(r,0,0),false);
 const z=b.z;for(let i=0;i<90;i++)step(r);assert.equal(b.z,z);assert.equal(b.attempts.length,1);
 resumeRace(r);assert.equal(b.dead,false);assert.equal(b.z,0);assert.equal(b.attempts.length,1);
 b.x=-4.5;b.z=53;b.heading=0;step(r);assert.equal(b.gateOpen,true);assert.equal(b.attempts.at(-1).correct,true);
 b.z=60;step(r);assert.equal(b.quizIndex,1);assert.equal(b.checkpoint,64);
 b.dead=true;r.running=false;resumeRace(r);assert.equal(b.z,64);assert.equal(b.attempts.length,2);assert.equal(b.quizIndex,1);
});
test('finish is pass-through with exactly 10cm coast, then immutable position and controls',()=>{
 for(const chapter of ['tutorial','chapter1','chapter2']){
  const r=makeRace('coop',2,chapter),b=r.boats[0];r.running=true;b.quizIndex=r.course.quizzes.length;b.z=r.course.finish-.01;b.speed=5;
  step(r);assert.equal(b.arriving,true);assert.equal(b.finished,false);assert.equal(b.z,r.course.finish);
  for(let i=0;i<16;i++)step(r);assert.equal(b.finished,true);assert.equal(b.z,r.course.finish+.1);assert.equal(b.current,0);
  const z=b.z;assert.equal(stroke(r,0,0),false);for(let i=0;i<90;i++)step(r);assert.equal(b.z,z);
 }
});
test('current is active without rowing in every playable chapter',()=>{
 for(const chapter of ['tutorial','chapter1','chapter2']){
  const r=makeRace('coop',2,chapter);r.running=true;for(let i=0;i<300;i++)step(r);
  assert.ok(r.boats[0].z>=3.4);assert.equal(r.boats[0].left+r.boats[0].right,0);assert.equal(r.boats[0].dead,false);
 }
});
test('all supported teams navigate all 3 gates and finish; unanswered finish is disallowed',()=>{
 for(const [mode,n] of [['coop',2],['coop',4],['pvp',4]]){
  const r=makeRace(mode,n,'chapter2');r.running=r.auto=true;
  for(let i=0;i<9000&&r.running;i++)step(r);
  for(const b of r.boats){assert.equal(b.finished,true);assert.equal(b.dead,false);assert.equal(b.quizIndex,3);assert.deepEqual(b.attempts.map(a=>a.choice),[0,1,0]);}
 }
 const r=makeRace('coop',2,'chapter2');r.running=true;r.boats[0].z=240;step(r);assert.equal(r.winner,-1);
});
test('local seats and names are bounded; chapter transition order is explicit',()=>{
 assert.deepEqual(localRoster('pvp',4,['가','나','다','라']).map(p=>[p.boat,p.side]),[[0,0],[0,1],[1,0],[1,1]]);
 assert.deepEqual(localRoster('coop',4).map(p=>p.boat),[0,0,0,0]);
 assert.equal(cleanName(' <가>\n '),'가');assert.equal(cleanName(''),'플레이어');assert.equal(cleanName('a'.repeat(30)).length,12);
 assert.equal(nextChapter('chapter1'),undefined);assert.equal(nextChapter('chapter2'),undefined);
});
