// The authoring scene exports values in metres, seconds and degrees.
// Contact memory is per hull and never serialized in a snapshot.
const memory=new WeakMap();
export function obstacleCourse(map){
  const {mapId:chapter,finish,halfWidth:width}=map;
  const points=[],obstacles=[],features=[];
  for(let z=-32;z<=finish+32;z+=4)points.push({x:0,z,width});
  for(const o of map.obstacles){
    if(o.type==='ZigzagRocks'){
      for(let i=0;i<o.count;i++)obstacles.push({id:obstacles.length,x:o.x+o.offset*(o.rightFirst?1:-1)*(i%2?-1:1),z:o.z+i*o.spacing,radius:o.radius});
    }else features.push(o);
  }
  return {chapter,finish,points,obstacles,features};
}
export function gatePhase(o,t){
  const phase=t%(o.openSec+o.closedSec);
  return phase>=o.openSec?'closed':phase>=o.openSec-o.warningSec?'warning':'open';
}
export function demoTarget(course,b){
  for(const o of course.features){
    const dz=o.z-b.z;
    if(o.type==='RotatingLog'&&dz<25&&dz>-(o.logLength/2+6)){
      return o.x+(o.x>=0?-1:1)*(o.logLength/2+2.2);
    }
    if(o.type==='NarrowPass'&&Math.abs(dz)<o.length/2+18)return o.x;
  }
  return 0;
}
function notify(b,o,t,text){
  b.lastFeature=o.type;b.featureUntil=t+1.45;b.hint=text;
}
export function moveFeatures(r,b,oldZ,L,contact,rebound){
  const t=r.elapsed;
  if(!memory.has(b))memory.set(b,new Map());
  const perBoat=memory.get(b);
  for(const o of r.course.features){
    if(!perBoat.has(o.id))perBoat.set(o.id,{ready:0});
    const state=perBoat.get(o.id);
    const dz=b.z-o.z;
    if(o.type==='TimedGate'){
      const a=b.heading*Math.PI/180;
      const extent=Math.abs(Math.cos(a))*L+Math.abs(Math.sin(a))*1.15+.25;
      if(Math.abs(dz)>=extent){state.passing=false;continue;}
      if(gatePhase(o,t)!=='closed'){state.passing=true;continue;}
      if(state.passing)continue;
      const dir=oldZ<=o.z?-1:1;
      b.z=o.z+dir*(extent+.08);
      rebound(r,b,0,dir,'gate');
      notify(b,o,t,'수문이 닫혔어요. 초록불에 다시 출발하세요.');
    }else if(o.type==='RotatingLog'){
      if(Math.abs(dz)>o.logLength/2+L+2){state.touch=false;continue;}
      const rad=o.degreesPerSec*t*(o.clockwise?1:-1)*Math.PI/180;
      const c=Math.cos(rad),s=Math.sin(rad),dx=b.x-o.x;
      const hit=contact({x:dx*c-dz*s,z:dx*s+dz*c,heading:b.heading-rad*180/Math.PI},L,{x:0,z:0,hx:o.logLength/2,hz:.3});
      if(!hit){state.touch=false;continue;}
      const nx=hit.x*c+hit.z*s,nz=-hit.x*s+hit.z*c;
      b.x+=nx*(hit.depth+.03);b.z+=nz*(hit.depth+.03);
      if(!state.touch&&t>=state.ready){
        const sign=Math.sign(Math.abs(nx)>.18?nx:dx)||(o.clockwise?1:-1);
        b.impacts++;b.impactX=nx;b.impactZ=nz;b.bounceX=sign*1.8;
        b.turn=Math.max(-85,Math.min(85,b.turn+15*sign));state.ready=t+.8;
        notify(b,o,t,'통나무에 맞았어요. 반대쪽 노로 균형을 잡으세요.');
      }
      state.touch=true;
    }else if(o.type==='NarrowPass'){
      const bank=r.course.points[0].width;
      let touch=false;
      for(const side of [-1,1]){
        const wall=side*bank,edge=o.x+side*o.width/2;
        const hit=contact(b,L,{x:(wall+edge)/2,z:o.z,hx:Math.abs(wall-edge)/2,hz:o.length/2});
        if(!hit)continue;
        touch=true;b.x+=hit.x*(hit.depth+.015);b.z+=hit.z*(hit.depth+.015);
        if(!state.touch&&t>=state.ready){
          b.speed*=.6;b.rowPulse*=.6;state.ready=t+.8;
          notify(b,o,t,'안내 벽에 닿아 감속했어요. 통로 중앙으로 조향하세요.');
        }
        if(hit.z<-.5)b.bounceX=-side*1.5;
      }
      state.touch=touch;
    }else if(o.type==='WaterfallLanding'&&oldZ<o.z&&dz>=0&&!state.landed){
      state.landed=true;
      const error=Math.abs(((b.heading-o.heading)%360+540)%360-180);
      if(error>o.tolerance){b.speed*=.6;b.rowPulse*=.6;}
      notify(b,o,t,error>o.tolerance?'착수 각도 초과 · 감속':'안정적으로 착수했어요!');
    }
  }
}
