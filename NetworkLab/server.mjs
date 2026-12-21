import {recordsAPI,startQuizRace} from '../Records/api.mjs';
import {personalRoom} from '../Records/room.mjs';
import {roomNavigation,roomView} from './room-navigation.mjs';
import {cleanName} from './local-play.mjs';
import {CHAPTERS} from './courses.mjs';
import http from 'node:http';
import {execFile} from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
import {makeRace,step,stroke,snapshot,startRace,resumeRace,pauseRace} from './simulation.mjs';
const here=path.dirname(fileURLToPath(import.meta.url));
if (process.env.MISSION_CHECKLIST_PASSWORD) {
  let syncing = false;
  const sync = () => {
    if (syncing) return;
    syncing = true;
    execFile(process.execPath,[path.join(here,'../Tools/mission-source.mjs'),'sync','--if-due'],
      {timeout:600000},(error,output,stderr)=>{
        syncing = false;
        if (error) console.error('미션지 동기화 실패:',stderr.trim() || error.message);
        else if (output.trim()) console.log(output.trim());
      });
  };
  sync();
  setInterval(sync,3600000).unref();
}
const require=createRequire(path.resolve(here,'../package.json'));
const {WebSocketServer}=require('ws');
const rooms=new Map();
const root=path.resolve(here,'../Builds/Web');
const mime={'.html':'text/html; charset=utf-8','.js':'application/javascript','.mjs':'application/javascript','.wasm':'application/wasm','.data':'application/octet-stream','.json':'application/json','.css':'text/css','.mp3':'audio/mpeg','.mp4':'video/mp4','.webm':'video/webm','.webp':'image/webp','.svg':'image/svg+xml','.woff2':'font/woff2','.png':'image/png'};
const server=http.createServer((req,res)=>{
  const u=new URL(req.url,'http://localhost');
  if(u.pathname.startsWith('/records/'))return recordsAPI(req,res);
  if(u.pathname==='/health'){res.setHeader('Content-Type','application/json');res.end(JSON.stringify({ok:true,rooms:rooms.size}));return;}
  let relative=u.pathname==='/'?'index.html':decodeURIComponent(u.pathname.slice(1));
  const file=path.resolve(root,relative);
  if(!file.startsWith(root+path.sep)){res.writeHead(403).end();return;}
  fs.stat(file,(err,stat)=>{
    if(err||!stat.isFile()){res.writeHead(404).end('Not found');return;}
    res.setHeader('Content-Type',mime[path.extname(file)]||'application/octet-stream');
    res.setHeader('Cache-Control','no-store');
    res.setHeader('Content-Length',stat.size);
    fs.createReadStream(file).pipe(res);
  });
});
const wss=new WebSocketServer({server,path:'/rowing',maxPayload:2048});
const send=(ws,msg)=>{if(ws.readyState===1 && ws.bufferedAmount<128*1024)ws.send(JSON.stringify(msg));};
wss.on('connection',(ws,req)=>{
  const u=new URL(req.url,'http://localhost'),name=u.searchParams.get('room')||'demo';
  if(u.searchParams.get('personal')==='1'||u.searchParams.get('sharedDevice')==='1')return personalRoom(ws,req,u);
  const capacity=Number(u.searchParams.get('players')||2);
  const mode=u.searchParams.get('mode')||'pvp',chapter=u.searchParams.get('chapter')||'legacy';
  if(!CHAPTERS.includes(chapter)){ws.close(1008,'Invalid chapter');return;}
  if(!/^[a-zA-Z0-9_-]{1,32}$/.test(name)||![2,4].includes(capacity)||!['coop','pvp'].includes(mode)||(mode==='pvp'&&capacity!==4)){ws.close(1008,'Invalid room');return;}
  let room=rooms.get(name);
  if(!room){room={capacity,clients:new Map(),race:makeRace(mode,capacity,chapter)};rooms.set(name,room);}
  if(room.capacity!==capacity||room.race.mode!==mode){send(ws,{type:'error',message:'Room mode or player count differs'});ws.close();return;}
  let slot=0;while(room.clients.has(slot))slot++;
  if(slot>=capacity){send(ws,{type:'error',message:'Room full'});ws.close();return;}
  clearTimeout(room.expiry);
  ws.nickname='플레이어 '+(slot+1);room.clients.set(slot,ws);
  const boat=mode==='coop'?0:capacity===2?slot:Math.floor(slot/2),side=mode==='coop'?slot%2:capacity===2?-1:slot%2;
  send(ws,{type:'welcome',slot,boat,side,capacity,mode});
  let budget=0,lastSecond=Date.now();
  ws.on('message',raw=>{
    if(Date.now()-lastSecond>1000){budget=0;lastSecond=Date.now();}
    if(++budget>60)return;
    let m;try{m=JSON.parse(raw);}catch{return;}
    if(m.type==='nickname'){ws.nickname=cleanName(m.nickname,'플레이어 '+(slot+1));return;}
    if(roomNavigation(room,slot,m)){return;}
    if(room.mapChoice&&m.type!=='ping')return;
    if(m.type==='resume'&&slot===0&&room.clients.size===capacity){resumeRace(room.race);return;}
    if(m.type==='ping'){send(ws,{type:'pong',sent:m.sent});return;}

    if(m.type==='start'&&slot===0&&room.clients.size===capacity){try{room.race=startQuizRace(room.race,m);}catch(error){send(ws,{type:'quizError',message:error.message});}return;}
    if(m.type==='input'&&!room.race.auto&&[0,1,2].includes(m.side)) {
      // Role assignment is enforced on the server; clients cannot move another boat.
      if(side===-1){if(m.side===0||m.side===2)stroke(room.race,boat,0);if(m.side===1||m.side===2)stroke(room.race,boat,1);}
      else stroke(room.race,boat,side,mode==='coop'?slot:side);
      send(ws,{type:'ack',sent:m.sent,seq:m.seq,tick:room.race.tick});
    }
  });
  ws.on('close',()=>{room.clients.delete(slot);room.mapChoice='';pauseRace(room.race);
    if(!room.clients.size){
      if(!room.race.paused&&!room.race.roundId)rooms.delete(name);
      else room.expiry=setTimeout(()=>{if(!room.clients.size&&rooms.get(name)===room)rooms.delete(name)},120000);
    }});
  ws.on('error',()=>{});
});
setInterval(()=>{for(const room of rooms.values()){if(!room.mapChoice)step(room.race);else room.race.tick++;if(room.race.tick%2===0){const s=snapshot(room.race,room.clients.size,room.capacity);Object.assign(s,roomView(room));s.roster=Array.from(room.clients,([slot,ws])=>({slot,boat:room.race.mode==='coop'?0:Math.floor(slot/2),side:slot%2,nickname:ws.nickname}));for(const ws of room.clients.values())send(ws,s);}}},1000/30);
const port=Number(process.env.PORT||8791),host=process.env.HOST||'127.0.0.1';
server.listen(port,host,()=>console.log(`ROWING_NETWORK_LAB http://${host}:${server.address().port} WebSocket same-world authority / 30 Hz simulation / 15 Hz snapshots`));
