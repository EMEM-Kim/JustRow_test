import assert from 'node:assert/strict';
const wait=ms=>new Promise(resolve=>setTimeout(resolve,ms));
const base=process.env.ROWING_TEST_SOCKET||'ws://127.0.0.1:8816/rowing';
async function check(mode,n){
 const list=[],url=base+'?room=travel-'+Date.now()+'-'+mode+n+'&chapter=chapter1&mode='+mode+'&players='+n;
 async function until(f){for(let i=0;i<150;i++){if(f())return;await wait(70)}throw Error('Timeout '+f)}
 try{
 for(let i=0;i<n;i++){
  const c={ws:new WebSocket(url)};list.push(c);
  c.ws.onmessage=e=>{const m=JSON.parse(e.data);if(m.type==='welcome'){c.slot=m.slot;c.ws.send(JSON.stringify({type:'nickname',nickname:'crew'+m.slot}))}if(m.type==='state')c.m=m};
  await until(()=>c.m);
 }
 const all=f=>list.every(c=>f(c.m)),send=(i,type,chapter)=>list[i].ws.send(JSON.stringify({type,chapter}));
 await until(()=>all(m=>m.roster.length===n&&m.roster.every(p=>p.nickname==='crew'+p.slot)));
 const seats=list[0].m.roster;
 send(1,'openMap');await wait(300);assert.ok(all(m=>m.mapChoice===''));
 send(0,'openMap');await until(()=>all(m=>m.mapChoice==='chapter1'));
 send(1,'pickMap','tutorial');send(1,'closeMap');await wait(300);assert.ok(all(m=>m.mapChoice==='chapter1'));
 for(const chapter of ['tutorial','chapter1','tutorial']){
  if(!list[0].m.mapChoice){send(0,'openMap');await until(()=>all(m=>!!m.mapChoice))}
  send(0,'pickMap',chapter);await until(()=>all(m=>m.mapChoice===chapter));
  send(1,'travel',chapter);await wait(250);assert.ok(all(m=>m.chapter!==chapter));
  send(0,'travel',chapter);await until(()=>all(m=>m.chapter===chapter&&!m.mapChoice&&!m.running));
  for(const c of list)assert.deepEqual(c.m.roster,seats);
 }
 console.log('PASS',mode,n,'three changes, guest blocked, roster retained');
 }finally{list.forEach(c=>c.ws.close())}
}
await Promise.all([check('coop',2),check('coop',4),check('pvp',4)]);
