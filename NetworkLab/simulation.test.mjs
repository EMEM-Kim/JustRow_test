import test from 'node:test';
import assert from 'node:assert/strict';
import {makeRace,step,stroke,snapshot,OBSTACLES} from './simulation.mjs';
import {riverAt} from './courses.mjs';
test('two co-op rowers each own one oar with full balanced propulsion',()=>{
  const r=makeRace('coop',2,'tutorial');r.running=true;
  stroke(r,0,0,0);assert.equal(r.boats[0].turn,32);stroke(r,0,1,1);
  assert.equal(r.boats.length,1);assert.equal(r.boats[0].turn,0);assert.ok(Math.abs(r.boats[0].speed+r.boats[0].rowPulse-2.3)<1e-8);
  assert.deepEqual(r.boats[0].seats,[1,1,0,0]);
});
test('tutorial and chapter 1 are distinct navigable courses with shared bank geometry',()=>{
  for(const chapter of ['tutorial','chapter1']){
    for(const mode of ['coop','pvp']){
      const r=makeRace(mode,2,chapter);r.running=r.auto=true;for(let i=0;i<3600;i++)step(r);
      assert.ok(r.boats.every(b=>b.finished&&!b.dead),chapter+' '+mode);if(chapter==='tutorial'){assert.ok(r.course.points.some(p=>p.x>2));assert.ok(r.course.points.some(p=>p.x< -2));}else assert.ok(r.course.points.every(p=>p.width===9));
    }
    const r=makeRace('coop',2,chapter);r.running=true;const river=riverAt(r.course,40);r.boats[0].z=40;r.boats[0].x=river.x+river.width;step(r);assert.equal(r.boats[0].dead,true);
  }
  assert.equal(makeRace('coop',2,'tutorial').course.finish,508);assert.equal(makeRace('coop',2,'chapter1').course.finish,400);
});
test('two boats collide, separate, and finish the chapter consistently',()=>{
  const a=makeRace(),b=makeRace();for(const r of[a,b]){r.running=true;r.auto=true;for(let i=0;i<1200;i++)step(r);}
  assert.deepEqual(a,b);assert.ok(a.collisions>=1);assert.ok(a.boats.every(b=>b.finished&&!b.dead));assert.equal(a.running,false);
});
test('manual oars steer, cooldown limits repeated input, shore kills',()=>{
  const r=makeRace();r.running=true;assert.equal(stroke(r,0,0),true);assert.equal(stroke(r,0,0),false);step(r);assert.ok(r.boats[0].heading>0);assert.equal(r.boats[1].speed,0);
  r.boats[0].x=7;step(r);assert.equal(r.boats[0].dead,true);assert.equal(stroke(r,0,1),false);
});
test('first finish wins once; later arrivals cannot change winner',()=>{
  const r=makeRace();r.running=true;r.boats[1].z=110;for(let i=0;i<17;i++)step(r);assert.equal(r.winner,1);r.boats[0].z=110;for(let i=0;i<17;i++)step(r);assert.equal(r.winner,1);
});
test('co-op gives four independent seats on one boat with balanced propulsion',()=>{
  const r=makeRace('coop');r.running=true;assert.equal(r.boats.length,1);assert.equal(r.boats[0].x,0);
  assert.equal(stroke(r,0,0,0),true);assert.equal(stroke(r,0,0,2),true);
  assert.equal(stroke(r,0,0,0),false);assert.equal(r.boats[0].turn,32);
  stroke(r,0,1,1);stroke(r,0,1,3);
  assert.deepEqual(r.boats[0].seats,[1,1,1,1]);assert.equal(r.boats[0].turn,0);assert.ok(Math.abs(r.boats[0].speed+r.boats[0].rowPulse-2.3)<1e-8);
});
test('co-op chapter completes for the entire team and has no phantom opponent collisions',()=>{
  const r=makeRace('coop');r.running=true;r.auto=true;for(let i=0;i<1200;i++)step(r);
  assert.equal(r.boats.length,1);assert.equal(r.winner,0);assert.equal(r.collisions,0);assert.ok(r.boats[0].finished);assert.equal(r.running,false);
  assert.ok(r.boats[0].seats.every(n=>n>0));assert.ok(r.boats[0].seats.every(n=>n===r.boats[0].seats[0]));
});
test('rocks repel both hull types, slow repeat contacts, and preserve rowing recovery',()=>{
  for(const mode of ['coop','pvp']){
    const r=makeRace(mode);r.running=true;const b=r.boats[0],rock=OBSTACLES[0],length=mode==='coop'?3.55:2.57;
    b.x=rock.x;b.z=rock.z-length-rock.radius+.1;b.speed=4;
    const before=b.z;step(r);assert.ok(b.z<before);assert.equal(b.speed,0);assert.ok(b.bounceZ<0);assert.equal(b.obstacleHits,1);assert.equal(b.dead,false);
    // Repeated contact during the grace window cannot multiply the hit counter.
    b.z=rock.z-length-rock.radius+.1;step(r);assert.equal(b.obstacleHits,1);
    assert.equal(stroke(r,0,0,0),true);assert.ok(b.speed>0);
    const s=snapshot(r,4,4);assert.deepEqual(s.obstacles,OBSTACLES);assert.equal(s.boats[0].obstacleHits,1);assert.ok(!('obstacleReady' in s.boats[0]));
  }
});
test('auto pilot keeps both modes clear of rocks and finishes',()=>{
  for(const mode of ['coop','pvp']){const r=makeRace(mode);r.running=r.auto=true;for(let i=0;i<1500;i++)step(r);assert.ok(r.boats.every(b=>b.finished&&!b.dead&&b.obstacleHits===0));}
});
