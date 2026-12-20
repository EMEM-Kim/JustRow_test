import test from 'node:test';
import assert from 'node:assert/strict';
import {once} from 'node:events';
import {spawn} from 'node:child_process';
import {mkdtemp,rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {DatabaseSync} from 'node:sqlite';
import WebSocket from 'ws';
import {installMissionBank} from '../Records/mission-bank.mjs';

const codes='B1-1 B1-2 B2-1 B2-2 B3-1 B3-2 B4-1 B4-2 B5-1 B5-2 B6-1 B6-2 B6-3 A1-1 A2-1 A3-1 A3-2 A4-1 A4-2 A5-1 A5-2 A6-1 A6-2 A7-1'.split(' ');
async function sail(base,map,selected){
  const endpoint=new URL('/rowing',base);
  endpoint.protocol='ws:';
  endpoint.search=new URLSearchParams({sharedDevice:'1',chapter:map,players:'2',mode:'coop'});
  const socket=new WebSocket(endpoint);
  try{
    return await new Promise((resolve,reject)=>{
      socket.on('error',reject);
      socket.on('close',()=>reject(Error('Disconnected before draw')));
      socket.on('message',raw=>{
        const msg=JSON.parse(raw);
        if(msg.type==='welcome')socket.send(JSON.stringify({type:'start',missionCodes:selected}));
        if(msg.type==='quizError')reject(Error(msg.message));
        if(msg.type==='state'&&msg.running&&msg.roundId)resolve(msg);
      });
    });
  }finally{socket.terminate();}
}
test('live departures draw only from each of the 24 original mission codes',{timeout:30000},async()=>{
  const dir=await mkdtemp(join(tmpdir(),'justrow-bank-'));
  const file=join(dir,'records.sqlite');
  const server=spawn(process.execPath,['NetworkLab/server.mjs'],{env:{...process.env,PORT:'0',HOST:'127.0.0.1',ROW_DB:file},stdio:['ignore','pipe','inherit']});
  let db;
  try{
    const [line]=await once(server.stdout,'data');
    const base=String(line).match(/http:\/\/[^ ]+/)[0];
    const scopes=await (await fetch(base+'/records/mission-scopes')).json();
    assert.deepEqual(scopes.map(s=>s.missionCode).sort(),[...codes].sort());
    db=new DatabaseSync(file);
    installMissionBank(db); // Reopening an existing campaign must not duplicate the bank.
    assert.equal(db.prepare('SELECT COUNT(*) n FROM missions').get().n,128);
    for(const scope of scopes){
      assert.ok(scope.title);
      assert.equal(scope.count,scope.missionCode==='B1-1'?13:5);
      for(const [map,n] of [['tutorial',3],['chapter1',5]]){
        const state=await sail(base,map,[scope.missionCode]);
        const saved=JSON.parse(db.prepare('SELECT gates FROM quiz_rounds WHERE id=?').get(state.roundId).gates);
        assert.equal(saved.length,n);
        assert.equal(new Set(saved.map(q=>q.questionId)).size,n);
        for(const [i,q] of saved.entries()){
          const row=db.prepare('SELECT * FROM missions WHERE id=?').get(q.questionId);
          assert.equal(row.missionCode,scope.missionCode);
          assert.equal(q.options.length,2);
          assert.equal(new Set(q.options).size,2);
          assert.equal(q.options[q.answer],JSON.parse(row.options)[row.answer]);
          assert.ok(q.explanation&&q.concept);
          assert.deepEqual(state.course.quizzes[i].options,q.options);
          assert.equal(state.course.quizzes[i].answer,undefined);
        }
      }
    }
    const selected=['A4-1','B5-1'];
    const mixed=await sail(base,'chapter1',selected);
    assert.ok(mixed.course.quizzes.every(q=>selected.includes(q.missionCode)));
    await assert.rejects(sail(base,'tutorial',['unknown']),/0문제/);
  }finally{
    db?.close();const end=once(server,'exit');server.kill();await end;
    await rm(dir,{recursive:true,force:true});
  }
});
