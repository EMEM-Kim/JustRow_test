import {roomNavigation,roomView} from './room-navigation.mjs';
import {cleanName} from './local-play.mjs';
import {CHAPTERS} from './courses.mjs';
import {makeRace,step,stroke,snapshot,startRace,resumeRace,pauseRace} from './simulation.mjs';
export default {
  async fetch(request,env) {
    const u=new URL(request.url);
    const path=u.pathname.replace(/^\/Jua(?=\/)/,'');
    if(path.startsWith('/records/') || (path==='/rowing' && (env.RECORDS_ORIGIN || u.searchParams.has('personal') || u.searchParams.has('sharedDevice')))){
      if(!env.RECORDS_ORIGIN)return new Response('Personal records server is not configured',{status:503});
      const upstream=new URL(env.RECORDS_ORIGIN);
      upstream.pathname=path;upstream.search=u.search;
      return fetch(new Request(upstream,request),{redirect:'manual'});
    }
    if(u.pathname==='/health')return Response.json({ok:true,service:'just-row-jua',version:'chapters-20261212',players:[2,4],modes:['coop','pvp']});
    if(u.pathname==='/rowing'){
      if(request.headers.get('Upgrade')?.toLowerCase()!=='websocket')return new Response('WebSocket required',{status:426});
      const room=u.searchParams.get('room')||'',n=Number(u.searchParams.get('players'));
      const mode=u.searchParams.get('mode')||'pvp';
      if(!/^[a-zA-Z0-9_-]{1,32}$/.test(room)||![2,4].includes(n)||!['coop','pvp'].includes(mode)||(mode==='pvp'&&n!==4))return new Response('Invalid room',{status:400});
      const origin=request.headers.get('Origin');
      if(origin&&!['https://isin.kr','https://www.isin.kr',u.origin].includes(origin))return new Response('Origin not allowed',{status:403});
      return env.ROOMS.get(env.ROOMS.idFromName(room)).fetch(request);
    }
    if(u.pathname==='/Jua'||u.pathname==='/Jua/')u.pathname='/';
    else if(u.pathname.startsWith('/Jua/'))u.pathname=u.pathname.slice(4);
    if(u.pathname==='/')u.pathname='/index.html';
    if(u.pathname==='/Build/Web.wasm'||u.pathname==='/Build/Web.data'){
      const wasm=u.pathname.endsWith('.wasm');
      u.pathname+='.bin';
      const asset=await env.ASSETS.fetch(new Request(u,{method:request.method}));
      if(!asset.ok)return asset;
      const headers=new Headers(asset.headers);
      headers.set('Content-Type',wasm?'application/wasm':'application/octet-stream');
      headers.set('Content-Encoding','gzip');
      return new Response(asset.body,{headers,encodeBody:'manual'});
    }
    return env.ASSETS.fetch(new Request(u,request));
  }
};
export class RowRoom {
  constructor(ctx,env){this.ctx=ctx;this.clients=new Map();this.race=makeRace();this.capacity=0;this.timer=null;this.started=Date.now();}
  send(ws,m){try{ws.send(JSON.stringify(m));}catch{}}
  broadcast(){const s=snapshot(this.race,this.clients.size,this.capacity);Object.assign(s,roomView(this));s.roster=Array.from(this.clients.values(),({slot,boat,side,nickname})=>({slot,boat,side,nickname}));for(const c of this.clients.values())this.send(c.ws,s);}
  async fetch(request){
    const u=new URL(request.url),capacity=Number(u.searchParams.get('players')),mode=u.searchParams.get('mode')||'pvp',chapter=u.searchParams.get('chapter')||'legacy';
    if(!CHAPTERS.includes(chapter))return new Response('Invalid chapter',{status:400});
    if((this.clients.size||this.race.paused)&&(capacity!==this.capacity||mode!==this.race.mode))return new Response('Room mode or player count differs',{status:409});
    if(this.clients.size>=capacity)return new Response('Room full',{status:409});
    this.capacity=capacity;
    clearTimeout(this.expiry);
    if(!this.clients.size&&!this.race.paused){this.unlocked=0;this.race=makeRace(mode,capacity,chapter);}
    let slot=0;while(this.clients.has(slot))slot++;
    const pair=new WebSocketPair(),client=pair[0],ws=pair[1];ws.accept();
    const c={ws,slot,boat:mode==='coop'?0:capacity===2?slot:Math.floor(slot/2),side:mode==='coop'?slot%2:capacity===2?-1:slot%2,budget:0,window:Date.now()};
    c.nickname='플레이어 '+(slot+1);this.clients.set(slot,c);
    this.send(ws,{type:'welcome',slot,boat:c.boat,side:c.side,capacity,mode});this.broadcast();
    ws.addEventListener('message',e=>this.message(c,e.data));
    const close=()=>{if(this.clients.get(slot)!==c)return;this.clients.delete(slot);this.mapChoice='';pauseRace(this.race);this.broadcast();
      if(!this.clients.size){
        clearInterval(this.timer);this.timer=null;
        if(this.race.paused)this.expiry=setTimeout(()=>{if(!this.clients.size)this.race=makeRace()},120000);
        else this.race=makeRace();
      }};
    ws.addEventListener('close',close);ws.addEventListener('error',close);
    if(!this.timer){this.started=Date.now();this.timer=setInterval(()=>{
      if(Date.now()-this.started>30*60*1000){for(const c of this.clients.values())c.ws.close(1000,'Session expired - rejoin');return;}
      if(!this.mapChoice)step(this.race);else this.race.tick++;if(this.race.tick%2===0)this.broadcast();
    },1000/30);}
    return new Response(null,{status:101,webSocket:client});
  }
  message(c,raw){
    if(this.clients.get(c.slot)!==c)return;
    if(typeof raw!=='string'||raw.length>2048){c.ws.close(1009,'Packet too large');return;}
    if(Date.now()-c.window>1000){c.budget=0;c.window=Date.now();}if(++c.budget>60)return;
    let m;try{m=JSON.parse(raw);}catch{return;}
    if(m.type==='nickname'){c.nickname=cleanName(m.nickname,'플레이어 '+(c.slot+1));this.broadcast();return;}
    if(roomNavigation(this,c.slot,m)){if(c.slot===0)this.broadcast();return;}
    if(this.mapChoice&&m.type!=='ping')return;
    if(m.type==='resume'&&c.slot===0&&this.clients.size===this.capacity){resumeRace(this.race);this.broadcast();return;}
    if(m.type==='ping'){this.send(c.ws,{type:'pong',sent:m.sent});return;}

    if(m.type==='start'&&c.slot===0&&this.clients.size===this.capacity){this.race=startRace(this.race,m.auto,m.difficulty);this.broadcast();return;}
    if(m.type==='input'&&!this.race.auto&&[0,1,2].includes(m.side)){
      if(c.side===-1){if(m.side===0||m.side===2)stroke(this.race,c.boat,0);if(m.side===1||m.side===2)stroke(this.race,c.boat,1);}
      else stroke(this.race,c.boat,c.side,this.race.mode==='coop'?c.slot:c.side);
      this.send(c.ws,{type:'ack',sent:m.sent,seq:m.seq,tick:this.race.tick});
    }
  }
}
