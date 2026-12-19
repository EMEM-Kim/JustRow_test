(() => {
 if(window.parent!==window&&new URLSearchParams(location.search).has('partyMap'))return;
 const lobby = document.getElementById('start-screen');
 const audio = new Audio();
 audio.loop = true;
 audio.preload = 'metadata';
 audio.volume = .32;
 audio.src = new URL('lu-roro.mp3',document.currentScript.src).href;
 const saved = 'row-music-muted', position = 'row-music-time';
 let muted = localStorage.getItem(saved)==='1';
 let active = !lobby || lobby.hidden;
 let waiting = false;
 const buttons = [];
 const speaker = '<svg aria-hidden="true" viewBox="0 0 24 24"><path fill="currentColor" d="M2 8h5l6-5v18l-6-5H2z"/><path class="wave" d="M16 8q4 4 0 8m3-11q7 7 0 14"/><path class="cross" d="m16 9 6 6m0-6-6 6"/></svg>';
 function paint(){
  const off=muted||waiting;
  for(const b of buttons){
   const label=off?'소리 켜기':'조용히';
   b.title=label;
   b.setAttribute('aria-label',label);
   b.classList.toggle('silent',off);
   b.lastElementChild.textContent=label;
  }
 }
 function play(){
  if(!active||muted||!audio.paused)return;
  audio.play().then(()=>{waiting=false;paint()}).catch(()=>{
   if(!muted&&active&&audio.paused){waiting=true;paint()}
  });
 }
 function toggle(){
  muted=!(muted||waiting);
  waiting=false;
  localStorage.setItem(saved,muted?'1':'0');
  if(muted)audio.pause();else play();
  paint();
 }
 function add(selector,where){
  const parent=document.querySelector(selector);
  if(!parent)return;
  const b=document.createElement('button');
  b.type='button';b.className='bgm '+where;
  b.innerHTML=speaker+'<span></span>';
  b.onclick=toggle;
  parent.append(b);buttons.push(b);
 }
 if(lobby){
  add('#start-screen','title-music');
  add('main>header','setup-music');
  add('.party','map-music');
  add('#sailing-info','dialog-music');
  document.getElementById('begin').addEventListener('click',()=>{
   active=true;audio.currentTime=0;play();
  });
  document.getElementById('to-start').addEventListener('click',()=>{
   active=false;audio.pause();audio.currentTime=0;waiting=false;paint();
  });
 }else{
  add('body','game-music');
  add('#play-settings','dialog-music');
 }
 paint();
 if(active){
  const resume=Number(sessionStorage.getItem(position));
  if(Number.isFinite(resume)&&resume>0)audio.currentTime=resume;
  play();
 }
 function unlock(e){
  if(e.target.closest?.('.bgm')||!active||muted)return;
  play();
 }
 document.addEventListener('click',unlock,true);
 document.addEventListener('keydown',unlock,true);
 window.addEventListener('pagehide',()=>{
  sessionStorage.setItem(position,String(audio.currentTime));audio.pause();
 });
 window.addEventListener('pageshow',e=>{if(e.persisted)play()});
})();
