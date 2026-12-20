import test from 'node:test';
import assert from 'node:assert/strict';
import {DatabaseSync} from 'node:sqlite';
import {startWithQuiz} from '../Records/quiz.mjs';
import {makeRace,resumeRace,snapshot,step} from '../NetworkLab/simulation.mjs';

test('scoped draw, fixed gates, shared order, checkpoint and new round',()=>{
  const db=new DatabaseSync(':memory:');
  try{
    db.exec('CREATE TABLE missions(id TEXT,missionCode TEXT,concept TEXT,question TEXT,options TEXT,answer INTEGER,explanation TEXT); CREATE TABLE quiz_rounds(id,map,scope,gates,created)');
    for(let i=0;i<7;i++)db.prepare('INSERT INTO missions VALUES(?,?,?,?,?,?,?)').run('q'+i,i<5?'A':'B','HTML','Q'+i,'["left","right"]',0,'left');
    const waiting=makeRace('coop',2,'tutorial');
    assert.throws(()=>startWithQuiz(db,waiting,{missionCodes:['B']}),/3문제.*2문제/);
    assert.equal(waiting.running,false);
    const start=()=>startWithQuiz(db,waiting,{missionCodes:['A']});
    const race=start(),original=structuredClone(race.course.quizzes);
    assert.deepEqual(original.map(q=>[q.z,q.activate]),waiting.course.quizzes.map(q=>[q.z,q.activate]));
    assert.equal(new Set(original.map(q=>q.questionId)).size,3);
    assert.ok(original.every(q=>q.missionCode==='A'&&q.options[q.answer]==='left'));
    assert.deepEqual(snapshot(race,2,2).course.quizzes.map(q=>q.options),original.map(q=>q.options));
    assert.ok(snapshot(race,2,2).course.quizzes.every(q=>q.answer===undefined));
    const gate=original[0],boat=race.boats[0];
    boat.x=gate.answer===0?4.5:-4.5;boat.z=gate.z;
    step(race);assert.equal(boat.deathReason,'wrongGate');
    assert.ok(resumeRace(race));assert.deepEqual(race.course.quizzes,original);
    assert.equal(startWithQuiz(db,race,{}).roundId,race.roundId);
    assert.notEqual(start().roundId,race.roundId);
    assert.deepEqual(JSON.parse(db.prepare('SELECT gates FROM quiz_rounds WHERE id=?').get(race.roundId).gates),original);
  } finally{db.close();}
});
