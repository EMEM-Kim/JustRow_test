import {installMissionBank} from './mission-bank.mjs';
import {startWithQuiz} from './quiz.mjs';
import {makeCourse} from '../NetworkLab/courses.mjs';
import { DatabaseSync } from 'node:sqlite';
import { createHash, randomBytes, scrypt, timingSafeEqual } from 'node:crypto';
import { promisify } from 'node:util';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const db = new DatabaseSync(process.env.ROW_DB || fileURLToPath(new URL('game-records.sqlite', import.meta.url)));
db.exec('PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000');
db.exec(readFileSync(new URL('schema.sql', import.meta.url), 'utf8'));
const sql = statement => db.prepare(statement);
const digest = value => createHash('sha256').update(value).digest('hex');
const derive = promisify(scrypt);
const fail = (status, message) => { throw Object.assign(Error(message), {status}); };
function transaction(fn) {
  db.exec('BEGIN IMMEDIATE');
  try { const result = fn(); db.exec('COMMIT'); return result; }
  catch (error) { db.exec('ROLLBACK'); throw error; }
}
async function body(req) {
  let length = 0;
  const chunks = [];
  for await (const chunk of req) {
    length += chunk.length;
    if (length > 16384) fail(413,'body_too_large');
    chunks.push(chunk);
  }
  try {
    const parsed = JSON.parse(Buffer.concat(chunks));
    if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) return parsed;
  } catch {}
  fail(400,'invalid_json');
}
const attempts = new Map();
setInterval(() => {
  for (const [ip, item] of attempts) if (item.until <= Date.now()) attempts.delete(ip);
  sql('DELETE FROM sessions WHERE expires <= ?').run(Date.now());
},60000).unref();
let active = 0;
async function account(route,b,ip) {
  let bucket = attempts.get(ip);
  if (!bucket || bucket.until <= Date.now()) {
    bucket = {until:Date.now()+60000,count:0};
    attempts.set(ip,bucket);
  }
  if (++bucket.count > 30 || active >= 8) fail(429,'retry_later');
  if (typeof b.username !== 'string' || !/^[A-Za-z0-9_]{3,32}$/.test(b.username) ||
      typeof b.password !== 'string' || b.password.length < 8 || b.password.length > 128) fail(400,'invalid_credentials_format');
  const register = route.endsWith('/register');
  const user = sql('SELECT * FROM users WHERE name=?').get(b.username);
  const salt = register ? randomBytes(16).toString('hex') : user?.salt || 'dummy';
  active++;
  let hash;
  try { hash = await derive(b.password,salt,64); } finally { active--; }
  if (register) {
    const row = sql('INSERT OR IGNORE INTO users(name,salt,hash) VALUES(?,?,?)').run(b.username,salt,hash.toString('hex'));
    if (!row.changes) fail(409,'username_taken');
    return {id:row.lastInsertRowid};
  }
  if (!user || !timingSafeEqual(hash,Buffer.from(user.hash,'hex'))) fail(401,'invalid_login');
  const token = randomBytes(32).toString('hex');
  const expires = Date.now()+7*86400000;
  sql('INSERT INTO sessions VALUES(?,?,?)').run(digest(token),user.id,expires);
  return {id:user.id,token,expires};
}
function result(b) {
  const {id,map,mode,players,ms,finished,demo,wrong,revives,collisions} = b;
  if (typeof id !== 'string' || !/^[a-zA-Z0-9_-]{1,100}$/.test(id) || typeof map !== 'string' ||
      !['coop','versus'].includes(mode) || !Array.isArray(players) || players.length!==(mode==='coop' ? 1 : 2) ||
      !players.every(n=>Number.isSafeInteger(n)&&n>0) ||
      new Set(players).size !== players.length || typeof finished!=='boolean' || typeof demo!=='boolean' ||
      ![ms,wrong,revives,collisions].every(n=>Number.isSafeInteger(n)&&n>=0) || ms===0) fail(400,'invalid_run');
  const crew = [...players].sort((a,b)=>a-b).join(',');
  const fields = {id,map,mode,crew,size:2,ms,finished:+finished,demo:+demo,wrong,revives,collisions};
  return transaction(()=>{
    const old = sql('SELECT * FROM runs WHERE id=?').get(id);
    if (old) {
      if (!Object.entries(fields).every(([k,v])=>old[k]===v)) fail(409,'run_id_conflict');
      return {id};
    }
    const course = sql('SELECT * FROM maps WHERE id=?').get(map);
    if (!course) fail(404,'unknown_map');
    for (const uid of players) {
      if (!sql('SELECT id FROM users WHERE id=?').get(uid)) fail(400,'unknown_player');
      if (mode==='coop' && course.prerequisite && !sql('SELECT 1 FROM clears WHERE uid=? AND map=?').get(uid,course.prerequisite)) fail(409,'map_locked');
    }
    sql('INSERT INTO runs VALUES(?,?,?,?,?,?,?,?,?,?,?)').run(...Object.values(fields));
    for (const uid of players) {
      sql('INSERT INTO members VALUES(?,?)').run(id,uid);
      if (mode==='coop' && finished && !demo) sql('INSERT OR IGNORE INTO clears VALUES(?,?)').run(uid,map);
    }
    return {id};
  });
}
async function dispatch(req,res) {
  const url = new URL(req.url,'http://localhost');
  const route = req.method+' '+url.pathname.slice('/records'.length);
  if (route==='GET /health') return {ok:true};
  if (['POST /register','POST /login'].includes(route)) {
    const data=await account(route,await body(req),req.socket.remoteAddress);
    if(data.token) {
      res.setHeader('Set-Cookie','row_session='+data.token+'; HttpOnly; SameSite=Strict; Path=/; Max-Age=604800'+(process.env.ROW_SECURE_COOKIE==='1'?'; Secure':''));
      delete data.token;
    }
    return data;
  }
  if (route==='GET /ranking') {
    const map=url.searchParams.get('map'), mode=url.searchParams.get('mode'), size=Number(url.searchParams.get('size'));
    if (!sql('SELECT 1 FROM maps WHERE id=?').get(map)) fail(404,'unknown_map');
    if ((mode && mode!=='coop') || (url.searchParams.has('size') && size!==2)) fail(400,'invalid_division');
    return sql(`
      SELECT u.id,u.name,b.bestMs,rank() OVER(ORDER BY b.bestMs) AS rank
      FROM personal_bests b JOIN users u ON u.id=b.uid
      WHERE b.map=? ORDER BY b.bestMs,u.id LIMIT 100
    `).all(map);
  }
  if(route==='GET /mission-scopes')return sql('SELECT m.missionCode, c.title, count(*) AS count FROM missions m LEFT JOIN mission_catalog c ON c.code=m.missionCode GROUP BY m.missionCode ORDER BY m.missionCode').all();
  const token = cookieDigest(req);
  const session = sql('SELECT uid FROM sessions WHERE token=? AND expires>?').get(token,Date.now());
  if (!session) fail(401,'login_required');
  const uid=session.uid;
  if (route==='GET /me') return sql('SELECT id,name FROM users WHERE id=?').get(uid);
  if (route==='GET /me/bests') return sql(`
    SELECT m.id,m.title,b.bestMs FROM maps m LEFT JOIN personal_bests b
    ON b.map=m.id AND b.uid=? ORDER BY m.rowid
  `).all(uid);
  if (route==='POST /logout') { res.setHeader('Set-Cookie','row_session=; Path=/; Max-Age=0; HttpOnly; SameSite=Strict'); sql('DELETE FROM sessions WHERE token=?').run(token); return {ok:true}; }
  if (route==='GET /maps') return sql('SELECT m.*, (prerequisite IS NULL OR prerequisite IN (SELECT map FROM clears WHERE uid=?)) AS unlocked, id IN (SELECT map FROM clears WHERE uid=?) AS cleared FROM maps m ORDER BY rowid').all(uid,uid);
  if (route==='GET /missions') return sql('SELECT id,position,missionCode,concept,question,options FROM missions WHERE map=? ORDER BY position').all(url.searchParams.get('map')).map(m=>({...m,options:JSON.parse(m.options)}));
  if (route==='GET /history') return sql('SELECT r.* FROM runs r JOIN members m ON m.run=r.id WHERE m.uid=? ORDER BY r.rowid DESC LIMIT 100').all(uid);
  fail(404,'not_found');
}
const accountPage=readFileSync(new URL('account.html',import.meta.url));
export async function recordsAPI(req,res){
  if (req.method==='GET' && req.url==='/records/account') {
    res.writeHead(200,{'content-type':'text/html; charset=utf-8','cache-control':'no-store'});
    res.end(accountPage);
    return;
  }
  let status=200, payload;
  try { payload=await dispatch(req,res); }
  catch(error) {status=error.status||500; payload={error:error.status?error.message:'internal_error'}; if(status===500) console.error(error);}
  res.writeHead(status,{'content-type':'application/json; charset=utf-8','cache-control':'no-store'});
  res.end(JSON.stringify(payload));
}

const campaign=[['tutorial','튜토리얼',null],['chapter1','세이렌 해협','tutorial']];
transaction(()=>{
  // Created and backfilled together, including all records from older versions.
  if (!sql("SELECT 1 FROM sqlite_master WHERE type='table' AND name='personal_bests'").get()) {
    db.exec(`CREATE TABLE personal_bests(uid INTEGER NOT NULL REFERENCES users, map TEXT NOT NULL REFERENCES maps,
      bestMs INTEGER NOT NULL, PRIMARY KEY(uid,map));
      INSERT INTO personal_bests SELECT m.uid,r.map,min(r.ms) FROM members m JOIN runs r ON r.id=m.run
      WHERE r.finished=1 AND r.demo=0 AND r.mode='coop' AND r.size=2 AND instr(r.crew,',')=0 GROUP BY m.uid,r.map;`);
  }
  db.exec(`CREATE TRIGGER IF NOT EXISTS update_personal_best AFTER INSERT ON members BEGIN
    INSERT INTO personal_bests(uid,map,bestMs)
    SELECT NEW.uid,map,ms FROM runs WHERE id=NEW.run AND finished=1 AND demo=0 AND mode='coop'
      AND size=2 AND instr(crew,',')=0
    ON CONFLICT(uid,map) DO UPDATE SET bestMs=excluded.bestMs WHERE excluded.bestMs<personal_bests.bestMs;
  END;`);
  const columns=sql('PRAGMA table_info(missions)').all().map(c=>c.name);
  if(!columns.includes('missionCode'))db.exec("ALTER TABLE missions ADD COLUMN missionCode TEXT NOT NULL DEFAULT 'B1-1'");
  if(!columns.includes('concept'))db.exec("ALTER TABLE missions ADD COLUMN concept TEXT NOT NULL DEFAULT 'HTML'");
  installMissionBank(db);
  for(const [id,title,prerequisite] of campaign){
    sql('INSERT INTO maps VALUES(?,?,?) ON CONFLICT(id) DO UPDATE SET title=excluded.title,prerequisite=excluded.prerequisite').run(id,title,prerequisite);

    for(const [index,q] of makeCourse(id).quizzes.entries()){
      sql('INSERT OR IGNORE INTO missions(id,map,position,question,options,answer,explanation) VALUES(?,?,?,?,?,?,?)').run(id+'-'+q.id,id,index+1,q.question,JSON.stringify(q.options),q.answer,q.explanation);
    }
  }
});
function cookieDigest(req){
  const match=(req.headers.cookie||'').match(/(?:^|;\s*)row_session=([a-f0-9]{64})(?:;|$)/);
  return digest(match?.[1]||'');
}
export function currentUser(req){
  return sql('SELECT uid FROM sessions WHERE token=? AND expires>?').get(cookieDigest(req),Date.now())?.uid;
}
export function canPlay(uid,map){
  return !!sql('SELECT 1 FROM maps WHERE id=? AND (prerequisite IS NULL OR prerequisite IN (SELECT map FROM clears WHERE uid=?))').get(map,uid);
}
export function saveFinish(id,uid,race,revives){
  const boat=race.boats[0];
  return result({id,map:race.chapter,mode:'coop',players:[uid],ms:Math.round(boat.finishTime*1000),
    finished:true,demo:race.auto,wrong:boat.attempts.filter(a=>!a.correct).length,revives,collisions:boat.obstacleHits});
}

export const startQuizRace=(race,command)=>startWithQuiz(db,race,command);
