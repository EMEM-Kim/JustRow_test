import {makeRace,opponentRacing} from './simulation.mjs';
import {nextChapter} from './local-play.mjs';
const order=['tutorial','chapter1'];
export function roomView(room){
 const race=room.race;
 const available=order.indexOf(race.chapter)+(race.winner!==-1?1:0);
 room.unlocked=Math.max(room.unlocked??0,available);
 return {mapChoice:room.mapChoice||'',unlocked:order.slice(0,room.unlocked+1)};
}
export function roomNavigation(room,slot,m){
 if(!['next','openMap','pickMap','closeMap','travel'].includes(m.type))return false;
 if(slot!==0)return true;
 const r=room.race;
 if(m.type==='closeMap'){room.mapChoice='';return true}
 if(room.clients.size!==room.capacity||opponentRacing(r)||r.paused)return true;
 const {unlocked}=roomView(room);
 if(m.type==='openMap'&&!room.mapChoice){
  room.mapChoice=order.includes(r.chapter)?r.chapter:'tutorial';
 }else if(m.type==='pickMap'&&room.mapChoice&&unlocked.includes(m.chapter)){
  room.mapChoice=m.chapter;
 }else if(m.type==='travel'&&room.mapChoice&&m.chapter===room.mapChoice&&unlocked.includes(m.chapter)){
  room.race=makeRace(r.mode,room.capacity,m.chapter);
  room.mapChoice='';
 }else if(m.type==='next'&&!room.mapChoice&&r.winner!==-1&&nextChapter(r.chapter)){
  room.race=makeRace(r.mode,room.capacity,nextChapter(r.chapter));
 }
 return true;
}
