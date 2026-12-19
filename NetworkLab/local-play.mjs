import {makeRace,step,stroke,snapshot,startRace,resumeRace,DT} from './simulation.mjs';
export function cleanName(value,fallback='플레이어'){
 return String(value||'').normalize('NFC').replace(/[\u0000-\u001f\u007f<>]/g,'').trim().slice(0,12)||fallback;
}
export function nextChapter(chapter){return ({tutorial:'chapter1'})[chapter];}
export function localRoster(mode,capacity,names=[]){return Array.from({length:capacity},(_,slot)=>({slot,boat:mode==='coop'?0:Math.floor(slot/2),side:slot%2,nickname:cleanName(names[slot],`플레이어 ${slot+1}`)}));}
if(typeof window!=='undefined')window.rowLocalConnect=deliver=>{
 const q=new URLSearchParams(location.search),capacity=q.get('players')==='4'?4:2,mode=q.get('mode')==='coop'?'coop':'pvp';
 let race=makeRace(mode,capacity,q.get('chapter')||'tutorial'),names=[];
 try{names=JSON.parse(sessionStorage.getItem('row-local-names')||'[]');}catch{}
 if(q.get('personal')==='1' && capacity===2 && mode==='coop'){
   const url=new URL('rowing',location.href);
   url.protocol=location.protocol==='https:'?'wss:':'ws:';
   url.searchParams.set('personal','1');url.searchParams.set('chapter',race.chapter);
   for(const name of names.slice(0,2))url.searchParams.append('name',cleanName(name));
   const ws=new WebSocket(url);
   window.rowCommand=m=>{if(ws.readyState===WebSocket.OPEN)ws.send(JSON.stringify(m));};
   ws.onmessage=e=>{const m=JSON.parse(e.data);deliver(m);window.rowState?.(m);};
   ws.onclose=()=>window.rowState?.({type:'disconnected'});
   window.addEventListener('keydown',e=>{
     if(e.repeat||/INPUT|TEXTAREA|SELECT/.test(e.target.tagName))return;
     const slot=['KeyA','KeyL'].indexOf(e.code);
     if(slot>=0){e.preventDefault();window.rowCommand({type:'localInput',slot});}
     if(e.code==='NumpadMultiply')window.rowCommand({type:'start',auto:true,difficulty:window.rowDifficulty?.()});
   });
   return;
 }
 const roster=localRoster(mode,capacity,names),keys=['KeyA','KeyL','KeyS','KeyK'];
 const emit=m=>{deliver(m);window.rowState?.(m);};
 const publish=()=>emit({...snapshot(race,capacity,capacity),roster});
 emit({type:'welcome',slot:0,boat:0,side:0,capacity,mode});publish();
 window.rowCommand=m=>{
  if(m.type==='start'){race=startRace(race,m.auto,m.difficulty);}
  if(m.type==='next'&&race.winner!==-1&&nextChapter(race.chapter))race=makeRace(mode,capacity,nextChapter(race.chapter));
  if(m.type==='resume')resumeRace(race);
  if(m.type==='localInput'&&!race.auto){const p=roster[m.slot];if(p)stroke(race,p.boat,p.side,mode==='coop'?p.slot:p.side);}
  publish();
 };
 window.addEventListener('keydown',e=>{
  if(/INPUT|TEXTAREA|SELECT/.test(e.target.tagName)||e.repeat)return;
  const slot=keys.indexOf(e.code);if(slot>=0&&slot<capacity){e.preventDefault();window.rowCommand({type:'localInput',slot});}
  if(e.code==='NumpadMultiply'){e.preventDefault();window.rowCommand({type:'start',auto:true,difficulty:window.rowDifficulty?.()});}
 });
 // Fixed steps with bounded catch-up; background tabs pause instead of skipping hazards.
 let then=performance.now(),acc=0;
 setInterval(()=>{const now=performance.now();acc+=Math.min(.1,(now-then)/1000);then=now;while(acc>=DT){step(race);acc-=DT;}publish();},1000/30);
};
