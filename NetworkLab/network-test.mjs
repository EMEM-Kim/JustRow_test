import {createRequire} from 'node:module';
import fs from 'node:fs';
import {performance} from 'node:perf_hooks';
import assert from 'node:assert/strict';
const require=createRequire(new URL('../package.json',import.meta.url));
const {WebSocket}=require('ws');
const endpoint=process.env.ROWING_TEST_SOCKET||'ws://127.0.0.1:8791/rowing';
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function scenario(capacity,delay=0,mode='pvp'){
  const clients=[],room=`test-${capacity}-${delay}-${Date.now()}`,rtts=[],acks=[];
  for(let i=0;i<capacity;i++){
    const c={ws:new WebSocket(`${endpoint}?room=${room}&players=${capacity}&mode=${mode}`),states:new Map()};clients.push(c);
    c.ws.on('message',raw=>{const m=JSON.parse(raw);setTimeout(()=>{if(m.type==='welcome')c.role=m;if(m.type==='state'){c.state=m;c.states.set(m.tick,m);}if(m.type==='pong')rtts.push(performance.now()-m.sent);if(m.type==='ack')acks.push(performance.now()-m.sent);},delay);});
    await new Promise((resolve,reject)=>{c.ws.once('open',resolve);c.ws.once('error',reject);});
  }
  const readyDeadline=Date.now()+15000;
  while(Date.now()<readyDeadline&&!clients.every(c=>c.role&&c.state?.members===capacity))await sleep(100);
  assert.ok(clients.every(c=>c.role&&c.state.members===capacity));
  assert.equal(clients[0].state.obstacles.length,6,'six shared rocks in the course');
  for(const c of clients)assert.deepEqual(c.state.obstacles,clients[0].state.obstacles);
  if(mode==='coop'){assert.ok(clients.every(c=>c.role.boat===0));assert.deepEqual(clients.map(c=>c.role.side),[0,1,0,1]);}
  const send=(c,m)=>{m.sent=performance.now();setTimeout(()=>c.ws.send(JSON.stringify(m)),delay);};
  send(clients[0],{type:'start',auto:false});
  const startDeadline=Date.now()+10000;while(Date.now()<startDeadline&&!clients.every(c=>c.state.running))await sleep(100);
  assert.ok(clients.every(c=>c.state.running));
  // Each assigned player sends an input. In 4-player mode malicious side/boat selection is ignored.
  for(const c of clients)send(c,{type:'input',side:2,boat:99,seq:1});
  for(let i=0;i<6;i++){for(const c of clients)send(c,{type:'ping'});await sleep(80);}
  await sleep(180+delay*2);
  assert.ok(clients[0].state.boats.every(b=>b.left===(mode==='coop'?2:1)&&b.right===(mode==='coop'?2:1)));
  if(mode==='coop')assert.deepEqual(clients[0].state.boats[0].seats,[1,1,1,1]);
  send(clients[0],{type:'start',auto:true});
  const deadline=Date.now()+60000;
  while(Date.now()<deadline){await sleep(200);if(clients.every(c=>c.state.boats.every(b=>b.finished)))break;}
  assert.ok(clients.every(c=>c.state.boats.every(b=>b.finished&&!b.dead)),'all clients see completion');
  const final=clients[0].state;if(mode==='coop'){assert.equal(final.boats.length,1);assert.equal(final.collisions,0);assert.equal(final.winner,0);}else assert.ok(final.collisions>=1);
  for(const c of clients)assert.deepEqual(c.state.boats,final.boats);
  let matched=0;for(const [tick,s]of clients[0].states)if(clients.every(c=>c.states.has(tick))){for(const c of clients)assert.deepEqual(c.states.get(tick),s);matched++;}
  assert.ok(matched>100);
  const stats=xs=>({samples:xs.length,median:xs.sort((a,b)=>a-b)[Math.floor(xs.length/2)],p95:xs[Math.min(xs.length-1,Math.floor(xs.length*.95))]});
  assert.ok(final.boats.every(b=>b.obstacleHits===0),'auto pilot avoids rocks');
  const report={capacity,mode,artificialOneWayDelayMs:delay,matchedSnapshots:matched,collisions:final.collisions,obstacles:final.obstacles.length,obstacleHits:final.boats.map(b=>b.obstacleHits),finishSeconds:final.time,winner:final.winner,rtt:stats(rtts),inputAck:stats(acks)};
  for(const c of clients)c.ws.close();return report;
}
const results=[];for(const config of JSON.parse(process.env.ROWING_TEST_CASES||'[[4,0,"pvp"],[4,0,"coop"],[4,50,"pvp"]]')){results.push(await scenario(...config));console.log(JSON.stringify(results.at(-1)));}
fs.mkdirSync(new URL('../Evidence/',import.meta.url),{recursive:true});fs.writeFileSync(new URL('../Evidence/'+(process.env.ROWING_TEST_REPORT||'network-results.json'),import.meta.url),JSON.stringify({endpoint,results},null,2));
