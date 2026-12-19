import test from 'node:test';
import assert from 'node:assert/strict';
import {spawn} from 'node:child_process';
import {once} from 'node:events';
import {mkdtemp,rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {DatabaseSync} from 'node:sqlite';
import WebSocket from 'ws';
import {makeCourse} from '../NetworkLab/courses.mjs';
import {paddles} from './record-paddles.mjs';

test('one account clears both live courses via two paddle inputs', {timeout:210000}, async t=>{
  const dir=await mkdtemp(join(tmpdir(),'justrow-personal-')),file=join(dir,'records.sqlite');
  const server=spawn(process.execPath,['NetworkLab/server.mjs'],{env:{...process.env,HOST:'127.0.0.1',PORT:'0',ROW_DB:file},stdio:['ignore','pipe','inherit']});
  t.after(async()=>{const done=once(server,'exit');server.kill();await done;await rm(dir,{recursive:true,force:true});});
  const [line]=await once(server.stdout,'data');
  const base=String(line).match(/http:\/\/[^ ]+/)[0];
  const creds={username:'test_rower',password:'personal-race-test'};
  const auth=async path=>fetch(base+'/records/'+path,{method:'POST',body:JSON.stringify(creds)});
  assert.equal((await auth('register')).status,200);
  const login=await auth('login');assert.equal(login.status,200);
  const headers={cookie:login.headers.get('set-cookie').split(';')[0]};
  const get=async path=>{const r=await fetch(base+'/records/'+path,{headers});assert.equal(r.status,200);return r.json();};
  const socket=map=>new WebSocket(base.replace('http:','ws:')+'/rowing?personal=1&chapter='+map,{headers});
  const locked=socket('chapter1');assert.equal((await once(locked,'close'))[0],1008);
  const user=await get('me');
  for(const map of ['tutorial','chapter1']){
    const course=makeCourse(map);
    const missions=await get('missions?map='+map);
    assert.deepEqual(missions.map(m=>m.question),course.quizzes.map(q=>q.question));
    const ws=socket(map);
    await new Promise((resolve,reject)=>{
      let finished=false;
      const timer=setTimeout(()=>ws.terminate(),92000);
      ws.on('error',reject);
      ws.on('close',()=>{clearTimeout(timer);if(finished)resolve();else reject(Error('Disconnected before finish: '+map));});
      ws.on('message',raw=>{
        const m=JSON.parse(raw);
        if(m.type==='welcome'){ws.send(JSON.stringify({type:'start',auto:false}));return;}
        if(m.type!=='state')return;
        if(m.boats[0].dead){ws.close();return;}
        if(m.running && m.tick%8===0){
          for(const slot of paddles(m,course))ws.send(JSON.stringify({type:'localInput',slot}));
        }
        if(m.recordSaved){finished=m.winner===0&&!m.auto&&m.boats[0].quizIndex===course.quizzes.length;ws.close();}
      });
    });
    const board=await get('ranking?map='+map);
    assert.equal(board.length,1);assert.equal(board[0].id,user.id);assert.equal(board[0].rank,1);
    assert.ok(board[0].bestMs>0);
    const maps=await get('maps');
    assert.equal(maps.find(m=>m.id==='chapter1').unlocked,1);
    assert.equal(maps.find(m=>m.id===map).cleared,1);
    t.diagnostic(map+' · '+course.quizzes.length+' gates · '+board[0].bestMs+' ms');
  }
  const db=new DatabaseSync(file,{readOnly:true});
  try{
    assert.equal(db.prepare('SELECT count(*) AS n FROM clears WHERE uid=?').get(user.id).n,2);
    assert.equal(db.prepare('SELECT count(*) AS n FROM members WHERE uid=?').get(user.id).n,2);
    assert.equal(db.prepare('SELECT count(*) AS n FROM users').get().n,1);
  }finally{db.close();}
});
