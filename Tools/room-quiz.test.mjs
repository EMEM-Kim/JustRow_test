import test from 'node:test';
import assert from 'node:assert/strict';
import {spawn} from 'node:child_process';
import {once} from 'node:events';
import {mkdtemp,rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import WebSocket from 'ws';

test('two seats share a draw, shortage is reported, disconnect keeps the draw',{timeout:12000},async t=>{
  const dir=await mkdtemp(join(tmpdir(),'row-room-'));
  const server=spawn(process.execPath,['NetworkLab/server.mjs'],{env:{...process.env,PORT:'0',HOST:'127.0.0.1',ROW_DB:join(dir,'test.sqlite')},stdio:['ignore','pipe','inherit']});
  t.after(async()=>{const end=once(server,'exit');server.kill();await end;await rm(dir,{recursive:true,force:true});});
  const [line]=await once(server.stdout,'data');
  const endpoint=String(line).match(/http:\/\/[^ ]+/)[0].replace('http:','ws:')+'/rowing?room=verify&players=2&chapter=tutorial&mode=coop';
  const clients=[];
  t.after(()=>{for(const c of clients)c.terminate();});
  const wait=(ws,predicate)=>new Promise(resolve=>{
    const listener=raw=>{const m=JSON.parse(raw);if(predicate(m)){ws.off('message',listener);resolve(m);}};
    ws.on('message',listener);
  });
  async function seat(){
    const ws=new WebSocket(endpoint);clients.push(ws);await wait(ws,m=>m.type==='welcome');return ws;
  }
  const host=await seat(),peer=await seat(),error=wait(host,m=>m.type==='quizError');
  host.send(JSON.stringify({type:'start',missionCodes:['missing']}));
  assert.match((await error).message,/3문제.*0문제/);
  const ready=m=>m.type==='state'&&!!m.roundId;
  const states=Promise.all([wait(host,ready),wait(peer,ready)]);
  host.send(JSON.stringify({type:'start',missionCodes:['B1-1']}));
  const [first,second]=await states;
  assert.equal(first.roundId,second.roundId);
  assert.deepEqual(first.course.quizzes,second.course.quizzes);
  const disconnected=once(peer,'close');peer.close();await disconnected;
  const returned=await seat(),restored=await wait(returned,ready);
  assert.equal(restored.roundId,first.roundId);assert.deepEqual(restored.course.quizzes,first.course.quizzes);
  for(const c of clients)c.terminate();
});
