import {makeCourse,riverAt} from './courses.mjs';
import {moveFeatures,demoTarget} from './obstacles.mjs';
export const DT = 1 / 30;
export const FINISH = 110;
// Fixed, shared course: alternating river rocks leave a navigable central channel.
export const OBSTACLES = Object.freeze([
  {id:0,x:-4,z:28,radius:1.05}, {id:1,x:4,z:43,radius:1.05},
  {id:2,x:-4,z:58,radius:1.1}, {id:3,x:4,z:73,radius:1.1},
  {id:4,x:-4,z:94,radius:1.05}, {id:5,x:4,z:94,radius:1.05}
].map(Object.freeze));
export function makeRace(mode='pvp',capacity=4,chapter='legacy') {
  return { mode, capacity, chapter, course:makeCourse(chapter), tick: 0, elapsed: 0, paused: false, running: false, auto: false, winner: -1, collisions: 0, contact: false,
    boats: (mode==='coop'?[0]:[0, 1]).map(id => ({ id, x: mode==='coop'?0:id ? 1.65 : -1.65, z: 0, heading: 0, speed: 0, turn: 0,
      left: 0, right: 0, seats:[0,0,0,0], ready: [0, 0,0,0], obstacleHits:0, obstacleReady:0, dead: false, finished: false, finishTime: 0,
      quizIndex:0,gateOpen:false,attempts:[],checkpoint:0,quizSince:-1,recoveryUntil:0,gateReady:0,current:0,rowPulse:0,impacts:0,impactX:0,impactZ:0,bounceX:0,bounceZ:0,arriving:false,deathReason:'',hint:'' })) };
}
export function pauseRace(r){
  if(r.running&&r.winner===-1){r.running=false;r.paused=true;}
}
export function opponentRacing(r){
  return r.mode==='pvp'&&r.winner===-1&&r.boats.some(b=>b.dead)&&r.boats.some(b=>!b.dead);
}
export function startRace(r,auto,difficulty=r.difficulty){
  if(r.paused){
    if(!auto){r.running=true;r.paused=false;}
    return r;
  }
  if(opponentRacing(r))return r;
  if(r.running&&r.winner===-1){
    // Repeated starts must never rewind an active race.
    if(auto===true)r.auto=true;
    return r;
  }
  const next=makeRace(r.mode,r.capacity,r.chapter);
  if(next.course?.songs)next.difficulty=difficulty==='normal'?'normal':'easy';
  next.running=true;next.auto=auto===true;
  return next;
}
export function resumeRace(r){
  if(!r.course?.quizzes||r.winner!==-1||r.paused||!r.boats.every(b=>b.dead))return false;
  for(const b of r.boats)if(b.dead){b.dead=false;b.deathReason='';b.gateOpen=false;b.song=null;b.leftPower=b.rightPower=1;b.songIndex=r.course.songs?.filter(o=>o.z<b.checkpoint).length||0;b.quizSince=-1;b.x=r.mode==='coop'?0:b.id?1.65:-1.65;b.z=b.checkpoint;b.heading=b.speed=b.turn=b.bounceX=b.bounceZ=b.rowPulse=0;b.hint='체크포인트에서 다시 출발합니다.';}
  r.running=true;return true;
}
export function stroke(race, boatId, side, seat=side) {
  const b = race.boats[boatId];
  const key=race.mode==='coop'?seat:side,power=(race.mode==='coop'?2/race.capacity:1)*(side===0?b?.leftPower||1:b?.rightPower||1);
  if (!b || !race.running || b.dead || b.finished || b.arriving || race.elapsed < b.ready[key]) return false;
  b.ready[key] = race.elapsed + .22;
  b.speed = Math.min(7, b.speed + 1.15*power*.65);
  b.rowPulse=Math.min(3,b.rowPulse+1.15*power*.35);
  const turnLimit=b.leftPower>1||b.rightPower>1?160:85;
  b.turn = Math.max(-turnLimit, Math.min(turnLimit, b.turn + (side === 0 ? 32 : -32)*power));
  b[side === 0 ? 'left' : 'right']++;
  b.seats[key]++;
  return true;
}
// Minimum separating axis for the actual rotated hull against a gate rectangle.
// Unlike a whole-boat X extent test, this permits the bow/rear to clear a pillar.
function gateContact(b,halfLength,box){
 const a=b.heading*Math.PI/180,c=Math.cos(a),s=Math.sin(a),dx=b.x-box.x,dz=b.z-box.z;
 let depth=Infinity,normal=null;
 for(const [nx,nz] of [[1,0],[0,1],[c,-s],[s,c]]){
  const hull=1.15*Math.abs(nx*c-nz*s)+halfLength*Math.abs(nx*s+nz*c);
  const wall=box.hx*Math.abs(nx)+box.hz*Math.abs(nz);
  const signed=dx*nx+dz*nz,overlap=hull+wall-Math.abs(signed);
  if(overlap<=0)return null;
  if(overlap<depth){depth=overlap;const sign=signed<0?-1:1;normal={x:nx*sign,z:nz*sign};}
 }
 return {...normal,depth};
}
function rebound(r,b,nx,nz,kind){
 const ready=kind==='gate'?b.gateReady:b.obstacleReady;
 b.speed=0;b.rowPulse=0;b.turn*=.5;
 if(r.elapsed>=ready){
  const strength=kind==='gate'?2.8:2.4;
  b.impacts++;b.impactX=nx;b.impactZ=nz;
  b.hint=kind==='gate'?'기둥에 튕겼습니다. 방향을 조절해 통과하세요.':'암초에 튕겼습니다. 방향을 조절해 빠져나오세요.';
  b.bounceX=nx*strength;b.bounceZ=nz*strength;b.recoveryUntil=r.elapsed+1;
  if(kind==='gate')b.gateReady=r.elapsed+.8;
  else{b.obstacleReady=r.elapsed+.8;b.obstacleHits++;}
 }
}
function bank(z) {
  const n=(z+35)/6, i=Math.floor(n), edge=k=>6.5+Math.sin(k*.65)*.2+Math.cos(k*1.4)*.1;
  return edge(i)+(edge(i+1)-edge(i))*(n-i);
}
function siren(r,b){
  const normal=r.difficulty==='normal',songs=r.course.songs;
  b.songIndex??=0;
  if(b.song&&r.elapsed>=b.song.until)b.song=null;
  const point=songs[b.songIndex];
  if(point&&!b.song&&b.z>=point.z){
    const start=r.elapsed+(normal?1:2.5);
    b.song={id:b.songIndex++,side:point.side,start,until:start+(normal?4:2)};
  }
  const active=b.song&&r.elapsed>=b.song.start, factor=5;
  b.leftPower=active&&b.song.side===1?factor:1;
  b.rightPower=active&&b.song.side===0?factor:1;
}
export function step(r, dt=DT) {
  r.tick++;
  if (!r.running) return;
  r.elapsed += dt;
  for (const b of r.boats) {
    if (b.dead || b.finished) {b.current=0;continue;}
    const finish=r.course?.finish||FINISH;
    if(b.arriving){b.z=Math.min(finish+.1,b.z+.2*dt);b.speed=b.turn=b.current=b.bounceX=b.bounceZ=b.rowPulse=0;continue;}
    if(r.course?.songs)siren(r,b);
    if (r.auto) {
      // Deliberately converge first: proves two server-controlled hulls interact.
      const center=r.course?.features?demoTarget(r.course,b):r.course?riverAt(r.course,b.z+6).x:0;
      const q=r.course?.quizzes?.[b.quizIndex];
      const target = q&&b.z>=q.activate? (q.answer===0?-4.5:4.5):center+(r.course||r.mode==='coop'?0:r.collisions ? (b.id ? 1.4 : -1.4) : 0);
      const desired=Math.atan2(target-b.x,5)*180/Math.PI;
      b.heading += Math.max(-2.6,Math.min(2.6,desired-b.heading)); b.turn=0;
      if(r.tick % 14 === 0&&(!r.course||r.mode==='coop'||b.id===0||r.elapsed>2.5)) {for(let seat=0;seat<(r.mode==='coop'?r.capacity:2);seat++)stroke(r,b.id,seat%2,seat);}
      b.speed=Math.min(5.5,b.speed);
    }
    const push=b.rowPulse*(1-Math.exp(-18*dt));b.rowPulse-=push;
    b.speed=Math.min(r.auto?5.5:7,b.speed+push);
    b.speed*=Math.exp(-.42*dt); b.turn*=Math.exp(-2.5*dt); b.heading+=b.turn*dt;
    const a=b.heading*Math.PI/180;
    const quiz=r.course?.quizzes?.[b.quizIndex];
    if(quiz&&b.z>=quiz.activate&&b.quizSince<0){b.quizSince=r.elapsed;b.hint='';}
    const first=r.chapter==='tutorial'&&b.z<104;
    b.current=r.chapter==='chapter2'||r.chapter==='chapter1'||(r.chapter==='tutorial'&&b.z>=268)?(r.elapsed<b.recoveryUntil?.12:quiz&&b.z>=quiz.activate?Math.min(.85,.4+Math.max(0,r.elapsed-b.quizSince-20)*.025):1.0):r.course?(first?.55:1.0):0;
    // Use the replicated current so the Unity predictor sees the same extra travel.
    if(r.course&&(!quiz||b.z<quiz.activate)&&r.elapsed>=b.recoveryUntil){
      const left=Math.max(b.ready[0],b.ready[2]),right=Math.max(b.ready[1],b.ready[3]);
      const sync=left>0&&right>0?Math.max(0,1-Math.abs(left-right)/.35):0;
      const fade=quiz?Math.min(1,(quiz.activate-b.z)/6):1;
      const gain=first?.19:.47;
      b.current+=gain*fade*sync*Math.min(1,Math.max(0,Math.cos(a)))*b.speed;
    }
    if(r.elapsed<b.recoveryUntil)b.current=Math.min(b.current,.12);
    b.bounceX*=Math.exp(-2.8*dt);b.bounceZ*=Math.exp(-2.8*dt);
    const oldZ=b.z;
    b.x+=(Math.sin(a)*b.speed+b.bounceX)*dt;b.z+=(Math.cos(a)*b.speed+b.current+b.bounceZ)*dt;
    // Circle against the oriented hull: the same server result reaches every player.
    const halfLength=r.mode==='coop'&&r.capacity===4?3.55:2.57,cos=Math.cos(a),sin=Math.sin(a);
    if(r.course?.breaks)for(const z of r.course.breaks)if(b.z>=z&&b.checkpoint<z)b.checkpoint=z;
    if(r.course?.features)moveFeatures(r,b,oldZ,halfLength,gateContact,rebound);
    if(quiz){
      const extentZ=Math.abs(cos)*halfLength+Math.abs(sin)*1.15;
      const correctX=quiz.answer===0?-4.5:4.5,wrongX=-correctX;
      const wrong=gateContact(b,halfLength,{x:wrongX,z:quiz.z,hx:3.2,hz:.175});
      // Keep the requested lethal wrong answer. Pillars bounce instead.
      if(wrong){
        b.attempts.push({quiz:quiz.id,choice:1-quiz.answer,correct:false,time:r.elapsed});
        b.dead=true;b.deathReason='wrongGate';b.hint='오답 문에 닿았습니다.';b.speed=b.turn=b.current=b.bounceX=b.bounceZ=b.rowPulse=0;
      }else{
        for(const x of [-8.4,0,8.4]){
          const hit=gateContact(b,halfLength,{x,z:quiz.z,hx:x===0?1.3:.7,hz:.5});
          if(!hit)continue;
          b.x+=hit.x*(hit.depth+.08);b.z+=hit.z*(hit.depth+.08);
          rebound(r,b,hit.x,hit.z,'gate');b.hint='기둥에 튕겼습니다. 방향을 조절해 통과하세요.';
        }
        if(!b.gateOpen&&Math.abs(b.x-correctX)<3.2&&b.z+extentZ>=quiz.z-1.5){
          b.attempts.push({quiz:quiz.id,choice:quiz.answer,correct:true,time:r.elapsed});b.gateOpen=true;b.hint='정답! 열린 석문을 통과하세요.';
        }
        if(b.gateOpen&&b.z-extentZ>quiz.z+.5){b.quizIndex++;b.gateOpen=false;b.checkpoint=quiz.z+8;b.quizSince=-1;b.hint='석문 통과! 체크포인트가 저장됐어요.';}
      }
    }
    if(b.dead)continue;
    for(const rock of (r.course?.obstacles||OBSTACLES)){
      const dx=rock.x-b.x,dz=rock.z-b.z;
      const lx=dx*cos-dz*sin,lz=dx*sin+dz*cos;
      const qx=Math.max(-1.15,Math.min(1.15,lx)),qz=Math.max(-halfLength,Math.min(halfLength,lz));
      let nx=qx-lx,nz=qz-lz,d=Math.hypot(nx,nz);
      if(d>=rock.radius)continue;
      let push=rock.radius-d+.08;
      if(d<1e-6){
        // Rock center inside the hull: choose the shortest separation axis.
        const ex=1.15-Math.abs(lx),ez=halfLength-Math.abs(lz);
        if(ex<ez){nx=lx>=0?-1:1;nz=0;push=rock.radius+ex+.08;}
        else{nx=0;nz=lz>=0?-1:1;push=rock.radius+ez+.08;}
      }else{nx/=d;nz/=d;}
      b.x+=(nx*cos+nz*sin)*push;b.z+=(-nx*sin+nz*cos)*push;
      rebound(r,b,nx*cos+nz*sin,-nx*sin+nz*cos,'rock');
    }
    for(const x of [-1,1])for(const z of [-1,1]) {
      const halfLength=r.mode==='coop'&&r.capacity===4?3.55:2.57;
      const cx=b.x+Math.cos(a)*x*1.15+Math.sin(a)*z*halfLength;
      const cz=b.z-Math.sin(a)*x*1.15+Math.cos(a)*z*halfLength;
      const river=r.course?riverAt(r.course,cz):{x:0,width:bank(cz)};
      if(Math.abs(cx-river.x)>=river.width || b.z < -8) {b.dead=true;b.deathReason='bank';b.speed=b.turn=b.current=b.bounceX=b.bounceZ=b.rowPulse=0;}
    }
  }
  if(r.boats.length===2){
  const [a,b]=r.boats;
  const dx=b.x-a.x,dz=b.z-a.z,d=Math.hypot(dx,dz),radius=2.5;
  const touching=!a.dead&&!b.dead&&!a.finished&&!b.finished&&!a.arriving&&!b.arriving&&d<radius;
  if(touching) {
    const nx=d>1e-5?dx/d:1,nz=d>1e-5?dz/d:0,push=(radius-d)/2+.001;
    a.x-=nx*push;a.z-=nz*push;b.x+=nx*push;b.z+=nz*push;
    if(!r.contact) {r.collisions++;a.impacts++;b.impacts++;a.impactX=-nx;a.impactZ=-nz;b.impactX=nx;b.impactZ=nz;a.speed*=.55;b.speed*=.55;a.bounceX-=nx*.8;a.bounceZ-=nz*.8;b.bounceX+=nx*.8;b.bounceZ+=nz*.8;}
    r.contact=true;
  }
  if(d>radius+.2||a.dead||b.dead||a.finished||b.finished)r.contact=false;
  }
  const finish=r.course?.finish||FINISH;
  for(const b of r.boats)if(!b.dead&&!b.finished&&!b.arriving&&(!r.course?.quizzes||b.quizIndex===r.course.quizzes.length)&&b.z>=finish){
    b.arriving=true;b.z=finish;b.speed=b.turn=b.current=b.bounceX=b.bounceZ=b.rowPulse=0;b.finishTime=r.elapsed;
  }
  const finishers=r.boats.filter(b=>b.arriving&&!b.finished&&b.z>=finish+.1-1e-8);
  if(finishers.length&&r.winner===-1)r.winner=finishers.length===2?-2:finishers[0].id;
  for(const b of finishers){b.finished=true;b.arriving=false;b.z=finish+.1;b.speed=b.turn=b.current=b.bounceX=b.bounceZ=b.rowPulse=0;}
  if(r.boats.every(b=>b.dead||b.finished))r.running=false;
}
export function snapshot(r, members, capacity) {
  let course=r.course;
  if(course?.quizzes){
    const attempted=new Set(r.boats.flatMap(b=>b.attempts.map(a=>a.quiz)));
    course={...course,quizzes:course.quizzes.map(q=>{
      if(attempted.has(q.id))return q;
      const {answer,explanation,...prompt}=q;
      return prompt;
    })};
  }
  return {type:'state',roundId:r.roundId,difficulty:r.difficulty||'easy',chapter:r.chapter,paused:r.paused,course,mode:r.mode,tick:r.tick,time:r.elapsed,running:r.running,auto:r.auto,winner:r.winner,
    collisions:r.collisions,obstacles:r.course?.obstacles||OBSTACLES,members,capacity,boats:r.boats.map(({ready,obstacleReady,...b})=>b)};
}
