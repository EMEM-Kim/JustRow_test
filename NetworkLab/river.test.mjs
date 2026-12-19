import test from 'node:test';
import assert from 'node:assert/strict';
import {makeRace,step,stroke,snapshot,pauseRace,startRace,resumeRace} from './simulation.mjs';
test('a surviving team cannot be reset or forced to resume by the eliminated host',()=>{
 const r=startRace(makeRace('pvp',4,'chapter2'),false);
 r.boats[0].dead=true;
 for(const auto of [false,true])assert.equal(startRace(r,auto),r);
 assert.equal(r.auto,false);
 assert.equal(resumeRace(r),false);
 assert.equal(r.boats[0].dead,true);
 step(r);assert.ok(r.boats[1].z>0);
 r.boats[1].dead=true;step(r);assert.equal(resumeRace(r),true);
});
test('pause and continue preserve elapsed time, boat state and quiz records',()=>{
 for(const mode of ['pvp','coop']){
  const r=startRace(makeRace(mode,4,'chapter2'),true);
  while(r.elapsed<12)step(r);
  assert.ok(r.boats[0].attempts.length);
  pauseRace(r);pauseRace(r);
  const before=structuredClone(r.boats),time=r.elapsed;
  for(let i=0;i<90;i++)step(r);
  assert.deepEqual(r.boats,before);assert.equal(r.elapsed,time);
  assert.equal(snapshot(r,4,4).paused,true);
  assert.equal(startRace(r,false),r);
  assert.equal(startRace(r,false),r);
  assert.equal(r.auto,true);assert.equal(r.running,true);
  assert.deepEqual(r.boats,before);step(r);assert.ok(r.elapsed>time);
 }
});
test('no answer or explanation before an attempt, including after early death',()=>{
 const r=startRace(makeRace('coop',2,'chapter2'),false);
 r.boats[0].x=10;step(r);
 const hidden=snapshot(r,2,2).course.quizzes;
 assert.ok(hidden.every(q=>!('answer' in q)&&!('explanation' in q)));
 resumeRace(r);Object.assign(r.boats[0],{x:4.5,z:54});step(r);
 const [first,...rest]=snapshot(r,2,2).course.quizzes;
 assert.equal(first.answer,0);assert.ok(first.explanation);
 assert.ok(rest.every(q=>!('answer' in q)&&!('explanation' in q)));
});
test('faster bends and three quiz gates are safe for all nine auto courses',()=>{
 for(const chapter of ['tutorial','chapter1','chapter2'])for(const [mode,count] of [['coop',2],['coop',4],['pvp',4]]){
  const r=startRace(makeRace(mode,count,chapter),true);
  for(let i=0;i<3000&&r.running;i++)step(r);
  assert.ok(r.boats.every(b=>b.finished&&b.obstacleHits===0&&!b.dead));
  if(chapter==='chapter1')assert.ok(r.elapsed<85);
 }
});
test('balanced paddling speeds up open water only',()=>{
 const r=startRace(makeRace('coop',2,'chapter2'),false);
 const b=r.boats[0];stroke(r,0,0);stroke(r,0,1);step(r);assert.ok(b.current>1);
 b.z=25;step(r);assert.equal(b.current,.4);
});
