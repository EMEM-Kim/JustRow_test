import assert from 'node:assert/strict';
const wait=ms=>new Promise(r=>setTimeout(r,ms)),clients=[];
const room='river-'+Date.now(),url=(process.env.ROWING_TEST_SOCKET||'ws://127.0.0.1:8797/rowing')+'?room='+room+'&chapter=chapter1&mode=pvp&players=4';
async function until(fn){for(let i=0;i<160;i++){if(fn())return;await wait(75)}throw Error('Timed out: '+fn)}
async function join(){
 const c={ws:new WebSocket(url)};clients.push(c);
 c.ws.onmessage=e=>{const m=JSON.parse(e.data);if(m.type==='welcome')c.slot=m.slot;if(m.type==='state')c.m=m};
 await until(()=>c.m);return c;
}
try{
 for(let i=0;i<4;i++)await join();
 const h=clients[0],send=(type,opts={})=>h.ws.send(JSON.stringify({type,...opts}));
 await until(()=>h.m.members===4);
 assert.ok(!('answer' in h.m.course.quizzes[0]));
 send('start');await until(()=>h.m.time>1);
 clients[3].ws.close();await until(()=>h.m.members===3&&h.m.paused);
 const pause=h.m,guest=await join();await until(()=>h.m.members===4);
 assert.equal(guest.slot,3);assert.equal(h.m.time,pause.time);assert.deepEqual(h.m.boats,pause.boats);
 send('start');await until(()=>h.m.running);assert.ok(h.m.time>=pause.time);
 console.log('PASS reconnect',pause.time,h.m.time);
 for(let i=0;i<25&&!h.m.boats[0].dead;i++){send('input',{side:0,seq:i});await wait(280)}
 await until(()=>h.m.boats[0].dead&&!h.m.boats[1].dead);
 const time=h.m.time;
 for(const type of ['start','resume','start'])send(type,{auto:type==='start'});
 await wait(750);assert.ok(h.m.boats[0].dead&&h.m.running&&!h.m.auto&&h.m.time>time);
 assert.ok(h.m.course.quizzes.every(q=>!('answer' in q)&&!('explanation' in q)));
 console.log('PASS blocked restarts, no answers',time,h.m.time);
}finally{clients.forEach(c=>c.ws.close())}
