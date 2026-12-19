import {maps} from './map-list.mjs';
import {obstacleCourse} from './obstacles.mjs';
export const CHAPTERS=['legacy','tutorial','chapter1',...maps.keys()];
export const QUIZZES=[
 {id:0,z:56,activate:20,question:'웹페이지의 주요 본문을 감싸는 태그는?',options:['<main>','<header>'],answer:0,explanation:'main은 문서의 주요 콘텐츠를 나타냅니다. header는 소개나 탐색을 돕는 머리말입니다.'},
 {id:1,z:128,activate:92,question:'주요 탐색 링크를 묶는 태그는?',options:['<article>','<nav>'],answer:1,explanation:'nav는 주요 탐색 링크를 묶습니다. article은 독립적으로 배포할 수 있는 콘텐츠입니다.'},
 {id:2,z:200,activate:164,question:'문서나 구역의 바닥글을 나타내는 태그는?',options:['<footer>','<section>'],answer:0,explanation:'footer는 바닥글을 나타냅니다. section은 제목으로 구분되는 주제별 구역입니다.'}
];
const QUESTIONS=[
 ['링크를 만드는 태그는?', ['<a>','<p>'],0,'a는 href로 이동할 주소를 지정하고 p는 문단을 나타냅니다.'],
 ['이미지를 표시하는 태그는?', ['<link>','<img>'],1,'img는 src 경로의 이미지를 표시하고 link는 외부 리소스와 문서를 연결합니다.'],
 ['순서 없는 목록을 만드는 태그는?', ['<ul>','<ol>'],0,'ul은 순서 없는 목록이고 ol은 순서가 있는 목록입니다.'],
 ['입력값을 모아 제출하는 양식은?', ['<label>','<form>'],1,'form은 입력값을 제출하는 양식이고 label은 입력 요소에 설명을 붙입니다.'],
 ['표에서 한 행을 나타내는 태그는?', ['<td>','<tr>'],1,'tr은 표의 행이고 td는 행 안의 데이터 셀입니다.']
];
function sirenCourse(){
 const d=maps.get('demo');
 const copy=type=>d.obstacles.find(o=>o.type===type);
 const r=obstacleCourse({mapId:'chapter1',finish:400,halfWidth:9,obstacles:[
   {...copy('ZigzagRocks'),type:'ZigzagRocks',id:'reefs',x:0,z:98,count:2,offset:4,radius:1,spacing:11,rightFirst:false},
   {...copy('NarrowPass'),type:'NarrowPass',id:'channel',x:0,z:248,width:8,length:12}
 ]});
 r.songs=[{side:0,z:14},{side:1,z:158},{side:0,z:302}];
 r.quizzes=QUESTIONS.map(([question,options,answer,explanation],id)=>{
    const z=76+id*72;
    return {id,z,activate:z-36,question,options,answer,explanation};
 });
 return r;
}
function combined(){
 const parts=[segment('tutorial'),segment('chapter1'),segment('chapter2')];
 const course={chapter:'tutorial',points:[],obstacles:[],finish:0};
 for(const part of parts){
   const base=course.finish;
   for(const p of part.points){
     if((base&&p.z<=0)||(part!==parts[2]&&p.z>part.finish))continue;
     course.points.push({...p,z:p.z+base});
   }
   for(const rock of part.obstacles)course.obstacles.push({...rock,id:course.obstacles.length,z:rock.z+base});
   if(part.quizzes)course.quizzes=part.quizzes.map(q=>({...q,activate:q.activate+base,z:q.z+base}));
   course.finish+=part.finish;
 }
 course.breaks=[104,268];
 return course;
}
export function makeCourse(chapter){
 if(chapter==='tutorial')return combined();
 if(chapter==='chapter1')return sirenCourse();
 return segment(chapter);
}
function segment(chapter){
  if(chapter==='legacy')return null;
  if(maps.has(chapter))return obstacleCourse(maps.get(chapter));
  if(chapter==='chapter2'){
    const points=[];
    for(let z=-32;z<=272;z+=4)points.push({x:0,z,width:9});
    return {chapter,finish:240,points,quizzes:QUIZZES,obstacles:[{id:0,x:-4,z:76,radius:1},{id:1,x:4,z:84,radius:1},{id:2,x:4,z:148,radius:1},{id:3,x:-4,z:156,radius:1}]};
  }
  const tutorial=chapter==='tutorial',finish=tutorial?104:164,points=[];
  for(let z=-32;z<=finish+32;z+=4){
    let x=0,width=tutorial?7:6.5;
    if(tutorial){
      if(z>24&&z<76)x=3*Math.sin((z-24)/52*Math.PI*2);
      if(z>=80&&z<=96)width=4.2;
    }else{
      // Two 72 m bends with a short straight between them.
      const phase=(z-8)%76;
      if(z>8&&z<156&&phase<72)x=3.5*Math.sin(phase/72*Math.PI*2);
      if(z>=116&&z<=136)width=4.8;
    }
    points.push({x,z,width});
  }
  const course={chapter,finish,points,obstacles:[]};
  const locations=tutorial?[[62,-3.8],[74,3.8]]:[[36,-3.8],[56,3.8],[80,-3.5],[100,3.5],[144,-3.8],[144,3.8]];
  course.obstacles=locations.map(([z,offset],id)=>({id,x:riverAt(course,z).x+offset,z,radius:tutorial?.85:1.05}));
  return course;
}
export function riverAt(course,z){
  const pts=course.points,i=Math.max(0,Math.min(pts.length-2,Math.floor((z-pts[0].z)/4))),a=pts[i],b=pts[i+1],t=Math.max(0,Math.min(1,(z-a.z)/(b.z-a.z)));
  return {x:a.x+(b.x-a.x)*t,width:a.width+(b.width-a.width)*t};
}
