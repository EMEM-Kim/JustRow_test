import {randomUUID} from 'node:crypto';
import {currentUser,canPlay,saveFinish,startQuizRace} from './api.mjs';
import {makeRace,step,stroke,resumeRace,snapshot,DT} from '../NetworkLab/simulation.mjs';
import {localRoster,nextChapter} from '../NetworkLab/local-play.mjs';

const rooms=new Map();
export function personalRoom(ws,req,url){
  const ranked=url.searchParams.get('personal')==='1';
  const uid=ranked?currentUser(req):null, chapter=url.searchParams.get('chapter');
  const capacity=ranked?2:Number(url.searchParams.get('players'));
  const mode=ranked?'coop':url.searchParams.get('mode');
  if(!['tutorial','chapter1'].includes(chapter)||![2,4].includes(capacity)||
     !['coop','pvp'].includes(mode)||(mode==='pvp'&&capacity!==4)||
     (ranked&&(!uid||!canPlay(uid,chapter)))){
    ws.close(1008,'Login or valid unlocked map required');return;
  }
  const ticket=url.searchParams.get('ticket')||randomUUID();
  if(!/^[a-zA-Z0-9-]{1,64}$/.test(ticket)){ws.close(1008,'Invalid room ticket');return;}
  const key=[uid||'guest',mode,capacity,chapter,ticket].join(':');
  const room=rooms.get(key)||{race:makeRace(mode,capacity,chapter),revives:0,complete:false,
    roster:localRoster(mode,capacity,url.searchParams.getAll('name'))};
  if(room.socket){ws.close(1008,'Room in use');return;}
  rooms.set(key,room);room.socket=ws;clearTimeout(room.expiry);
  const send=m=>{if(ws.readyState===1&&ws.bufferedAmount<128*1024)ws.send(JSON.stringify(m));};
  const publish=()=>send({...snapshot(room.race,capacity,capacity),roster:room.roster,
    recordSaved:ranked?room.complete&&!room.race.auto:undefined});
  send({type:'welcome',slot:0,boat:0,side:0,capacity,mode});publish();
  ws.on('message',raw=>{
    let m;try{m=JSON.parse(raw);}catch{return;}
    if(!m||typeof m!=='object')return;
    const race=room.race;
    if(m.type==='start'){
      try{
        const next=startQuizRace(race,m);
        if(next!==race){room.revives=0;room.complete=false;}
        room.race=next;
      }catch(error){send({type:'quizError',message:error.message});}
    }else if(m.type==='localInput'&&!race.auto&&Number.isInteger(m.slot)){
      const seat=room.roster[m.slot];
      if(seat)stroke(race,seat.boat,seat.side,mode==='coop'?seat.slot:seat.side);
    }else if(m.type==='resume'&&resumeRace(race))room.revives++;
    else if(m.type==='next'&&room.complete&&nextChapter(race.chapter)&&(!ranked||canPlay(uid,nextChapter(race.chapter)))){
      room.race=makeRace(mode,capacity,nextChapter(race.chapter));room.complete=false;
    }
  });
  const timer=setInterval(()=>{
    const race=room.race;
    step(race);
    if(race.winner!==-1&&!room.complete){
      try{
        if(ranked){
          if(currentUser(req)!==uid){ws.close(1008,'Session expired');return;}
          saveFinish(race.roundId,uid,race,room.revives);
        }
        room.complete=true;
      }catch(error){console.error(error);ws.close(1011,'Result could not be saved');return;}
    }
    if(race.tick%2===0)publish();
  },1000*DT);
  ws.on('error',()=>{});ws.once('close',()=>{
    clearInterval(timer);room.socket=null;
    room.expiry=setTimeout(()=>rooms.delete(key),120000);
    room.expiry.unref();
  });
}
