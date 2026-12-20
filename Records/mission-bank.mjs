import {readFileSync} from 'node:fs';

const catalog=JSON.parse(readFileSync(new URL('mission-bank.json',import.meta.url),'utf8'));

// Called inside the account server's startup transaction.
export function installMissionBank(db){
  // Imported questions belong to a mission, and can be drawn on any map.
  if(db.prepare('PRAGMA table_info(missions)').all().find(c=>c.name==='map').notnull){
    db.exec(`
      CREATE TABLE missions_new(
        id TEXT PRIMARY KEY, map TEXT REFERENCES maps, position INTEGER NOT NULL,
        question TEXT NOT NULL, options TEXT NOT NULL, answer INTEGER NOT NULL,
        explanation TEXT NOT NULL, missionCode TEXT NOT NULL DEFAULT 'B1-1',
        concept TEXT NOT NULL DEFAULT 'HTML', UNIQUE(map,position)
      );
      INSERT INTO missions_new(id,map,position,question,options,answer,explanation,missionCode,concept)
        SELECT id,map,position,question,options,answer,explanation,missionCode,concept FROM missions;
      DROP TABLE missions;
      ALTER TABLE missions_new RENAME TO missions;
    `);
  }
  db.exec('CREATE TABLE IF NOT EXISTS mission_catalog(code TEXT PRIMARY KEY,title TEXT NOT NULL)');
  const addGroup=db.prepare('INSERT INTO mission_catalog VALUES(?,?) ON CONFLICT(code) DO UPDATE SET title=excluded.title');
  const addQuestion=db.prepare(`
    INSERT INTO missions(id,map,position,missionCode,concept,question,options,answer,explanation)
    VALUES(?,NULL,?,?,?,?,?,?,?)
    ON CONFLICT(id) DO UPDATE SET position=excluded.position,missionCode=excluded.missionCode,
      concept=excluded.concept,question=excluded.question,options=excluded.options,
      answer=excluded.answer,explanation=excluded.explanation
  `);
  for(const group of catalog){
    addGroup.run(group.code,group.title);
    for(const [index,q] of group.questions.entries()){
      addQuestion.run(q.id,index+1,group.code,q.concept,q.question,JSON.stringify(q.options),q.answer,q.explanation);
    }
  }
}
