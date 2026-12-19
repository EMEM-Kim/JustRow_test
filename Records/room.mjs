import {randomUUID} from 'node:crypto';
import {currentUser,canPlay,saveFinish} from './api.mjs';
import {makeRace,startRace,step,stroke,resumeRace,snapshot,DT} from '../NetworkLab/simulation.mjs';
import {localRoster,nextChapter} from '../NetworkLab/local-play.mjs';

export function personalRoom(ws,req,url){
  const uid=currentUser(req),chapter=url.searchParams.get('chapter');
  if(!uid || !canPlay(uid,chapter)){ws.close(1008,'Login or unlocked map required');return;}
  let race=makeRace('coop',2,chapter),id=randomUUID(),revives=0,saved=false;
  const roster=localRoster('coop',2,url.searchParams.getAll('name'));
  const send=m=>{if(ws.readyState===1 && ws.bufferedAmount<128*1024)ws.send(JSON.stringify(m));};
  const publish=()=>send({...snapshot(race,2,2),roster,recordSaved:saved&&!race.auto});
  send({type:'welcome',slot:0,boat:0,side:0,capacity:2,mode:'coop'});publish();
  ws.on('message',raw=>{
    let m;try{m=JSON.parse(raw);}catch{return;}
    if(!m || typeof m!=='object')return;
    if(m.type==='start'){
      const next=startRace(race,m.auto===true,m.difficulty);
      if(next!==race){id=randomUUID();revives=0;saved=false;}
      race=next;
    }else if(m.type==='localInput'&&!race.auto&&[0,1].includes(m.slot)){
      stroke(race,0,m.slot,m.slot);
    }else if(m.type==='resume'&&resumeRace(race))revives++;
    else if(m.type==='next'&&saved&&nextChapter(race.chapter)&&canPlay(uid,nextChapter(race.chapter))){
      race=makeRace('coop',2,nextChapter(race.chapter));saved=false;
    }
  });
  const timer=setInterval(()=>{
    step(race);
    if(race.winner===0&&!saved){
      try{
        if(currentUser(req)!==uid){ws.close(1008,'Session expired');return;}
        saveFinish(id,uid,race,revives);saved=true;
      }catch(error){console.error(error);ws.close(1011,'Result could not be saved');return;}
    }
    if(race.tick%2===0)publish();
  },1000*DT);
  ws.on('error',()=>{});ws.once('close',()=>clearInterval(timer));
}
