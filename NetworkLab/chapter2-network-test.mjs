import {createRequire} from 'node:module';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const {WebSocket}=createRequire(new URL('../package.json',import.meta.url))('ws');
const endpoint=process.env.ROWING_TEST_SOCKET||'ws://127.0.0.1:8796/rowing',clients=[],room='stone-'+Date.now();
const wait=async(fn,timeout=15000)=>{const end=Date.now()+timeout;while(Date.now()<end){if(fn())return;await new Promise(r=>setTimeout(r,100));}throw Error('State timeout');};
try{
 for(let i=0;i<2;i++){
  const c={ws:new WebSocket(`${endpoint}?room=${room}&mode=coop&players=2&chapter=chapter1`),states:new Map()};clients.push(c);
  c.ws.on('message',data=>{const m=JSON.parse(data);if(m.type==='state'){c.state=m;c.states.set(m.tick,m);}if(m.type==='welcome'){c.role=m;c.ws.send(JSON.stringify({type:'nickname',nickname:['나루','보라'][i]}));}});
  await new Promise((ok,no)=>{c.ws.once('open',ok);c.ws.once('error',no);});
 }
 await wait(()=>clients.every(c=>c.state?.roster?.some(p=>p.nickname==='보라')));
 assert.deepEqual(clients[0].state.roster.map(p=>p.nickname),['나루','보라']);
 clients[0].ws.send(JSON.stringify({type:'start',auto:false}));
 await wait(()=>clients.every(c=>c.state?.boats[0].z>1));
 assert.ok(clients.every(c=>c.state.boats[0].left===0&&c.state.boats[0].right===0));
 clients.forEach(c=>c.states.clear());clients[0].ws.send(JSON.stringify({type:'start',auto:true}));
 await wait(()=>clients.every(c=>c.state?.boats[0].finished),90000);
 let matched=0;for(const [tick,state]of clients[0].states)if(clients[1].states.has(tick)){assert.deepEqual(clients[1].states.get(tick),state);matched++;}
 assert.ok(matched>300);assert.equal(clients[0].state.boats[0].quizIndex,5);
 const report={endpoint,matched,names:clients[0].state.roster,finish:clients[0].state.time,attempts:clients[0].state.boats[0].attempts};
 fs.writeFileSync(new URL('../Evidence/'+(process.env.ROWING_TEST_REPORT||'siren-network.json'),import.meta.url),JSON.stringify(report,null,2));console.log(JSON.stringify(report));
}finally{for(const c of clients)c.ws.close();}
