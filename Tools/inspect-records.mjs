import {DatabaseSync} from 'node:sqlite';
import {fileURLToPath} from 'node:url';

const file=process.env.ROW_DB || fileURLToPath(new URL('../Records/game-records.sqlite',import.meta.url));
const db=new DatabaseSync(file,{readOnly:true});
try {
  for(const [name,query] of Object.entries({
    accounts:'SELECT id,name FROM users ORDER BY id',
    missions:'SELECT id,missionCode,concept,map,position,question FROM missions ORDER BY map,position',
    draws:"SELECT id,map,scope,json_array_length(gates) AS gates FROM quiz_rounds ORDER BY created DESC LIMIT 10",
    clears:'SELECT u.name,c.map FROM clears c JOIN users u ON u.id=c.uid ORDER BY u.id,c.map',
    finishes:'SELECT u.name,r.map,r.ms,r.wrong,r.revives,r.collisions,r.demo FROM runs r JOIN members m ON m.run=r.id JOIN users u ON u.id=m.uid ORDER BY r.rowid DESC LIMIT 30',
    personalBest:'SELECT u.name,r.map,MIN(r.ms) AS bestMs FROM runs r JOIN members m ON m.run=r.id JOIN users u ON u.id=m.uid WHERE r.finished=1 AND r.demo=0 AND r.mode=\'coop\' AND r.size=2 AND instr(r.crew,\',\')=0 GROUP BY u.id,r.map ORDER BY r.map,bestMs,u.id'
  })){
    console.log(name);
    console.table(db.prepare(query).all());
  }
} finally {db.close();}
