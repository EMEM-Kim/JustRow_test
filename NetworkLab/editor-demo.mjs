import {createInterface} from 'node:readline';
import {obstacleCourse} from './obstacles.mjs';
import {makeRace,step,stroke,snapshot} from './simulation.mjs';
const lines=createInterface({input:process.stdin});
let map,r,timer;
const emit=m=>console.log(JSON.stringify(m));
function reset(auto){
  r=makeRace('coop',2,'demo');r.course=obstacleCourse(map);r.running=true;r.auto=auto;
}
lines.on('line',line=>{
  if(!map){
    map=JSON.parse(line);reset(false);
    emit({type:'welcome',slot:0,boat:0,side:0,mode:'coop',capacity:2});
    timer=setInterval(()=>{step(r);if(r.tick%2===0)emit(snapshot(r,2,2))},1000/30);
  }else if(line==='auto'||line==='reset')reset(line==='auto');
  else if(!r.auto)stroke(r,0,line==='right'?1:0);
});
lines.on('close',()=>clearInterval(timer));
