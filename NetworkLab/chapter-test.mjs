import {createRequire} from 'node:module';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const require=createRequire(new URL('../package.json',import.meta.url));
const {WebSocket}=require('ws');
const endpoint=process.env.ROWING_TEST_SOCKET||'ws://127.0.0.1:8794/rowing';
const clients=[],room='chapters-'+Date.now(),report={endpoint,chapters:[]};
const wait=async(fn,timeout=15000)=>{const end=Date.now()+timeout;while(Date.now()<end){if(fn())return;await new Promise(r=>setTimeout(r,100));}throw Error('Timed out waiting for chapter state');};
const send=(i,msg)=>clients[i].ws.send(JSON.stringify(msg));
try{
 for(let i=0;i<2;i++){
  const c={ws:new WebSocket(`${endpoint}?room=${room}&players=2&mode=coop&chapter=tutorial`),states:new Map()};clients.push(c);
  c.ws.on('message',raw=>{const m=JSON.parse(raw);if(m.type==='welcome')c.role=m;if(m.type==='state'){c.state=m;c.states.set(m.chapter+':'+m.tick,m);}});
  await new Promise((ok,no)=>{c.ws.once('open',ok);c.ws.once('error',no);});
 }
 await wait(()=>clients.every(c=>c.role&&c.state?.members===2));
 assert.deepEqual(clients.map(c=>[c.role.boat,c.role.side]),[[0,0],[0,1]]);
 send(0,{type:'next'});await new Promise(r=>setTimeout(r,200));assert.equal(clients[0].state.chapter,'tutorial');
 send(0,{type:'start',auto:false});await wait(()=>clients.every(c=>c.state.running));
 send(0,{type:'input',side:1,boat:1});send(1,{type:'input',side:0,boat:1});
 await wait(()=>clients.every(c=>c.state.boats[0].left===1&&c.state.boats[0].right===1));
 assert.deepEqual(clients[0].state.boats[0].seats,[1,1,0,0]);
 for(const chapter of ['tutorial','chapter1']){
  clients.forEach(c=>c.states.clear());send(0,{type:'start',auto:true});
  await wait(()=>clients.every(c=>c.state.chapter===chapter&&c.state.running));
  await wait(()=>clients.every(c=>c.state.boats[0].finished),130000);
  assert.ok(clients.every(c=>!c.state.boats[0].dead&&c.state.winner===0));
  let matched=0;for(const [key,state]of clients[0].states)if(clients[1].states.has(key)){assert.deepEqual(clients[1].states.get(key),state);matched++;}
  assert.ok(matched>100);report.chapters.push({chapter,matched,finish:clients[0].state.time,obstacles:clients[0].state.obstacles.length});
  if(chapter==='tutorial'){
   send(1,{type:'next'});await new Promise(r=>setTimeout(r,200));assert.equal(clients[0].state.chapter,'tutorial');
   send(0,{type:'next'});await wait(()=>clients.every(c=>c.state.chapter==='chapter1'));
   assert.ok(clients.every(c=>!c.state.running&&c.state.time===0&&c.state.boats[0].z===0));
   assert.equal(clients[0].state.course.finish,400);
  }
 }
 console.log(JSON.stringify(report));
 fs.writeFileSync(new URL('../Evidence/'+(process.env.ROWING_TEST_REPORT||'chapters-local-results.json'),import.meta.url),JSON.stringify(report,null,2));
}finally{for(const c of clients)c.ws.close();}
