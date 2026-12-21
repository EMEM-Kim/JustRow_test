import { createHash } from 'node:crypto';

export const normalize = value => value.normalize('NFKC').trim().replace(/\s+/gu, ' ');
export function setupSources(db) {
  db.exec(`CREATE TABLE IF NOT EXISTS mission_sources (
    code TEXT PRIMARY KEY, title TEXT NOT NULL, body TEXT NOT NULL,
    revision TEXT NOT NULL, approvedRevision TEXT, changed INTEGER NOT NULL
  );
  CREATE TABLE IF NOT EXISTS mission_sync (id INTEGER PRIMARY KEY CHECK(id=1), success INTEGER NOT NULL);`);
}
export function saveSources(db, sources) {
  if (!sources.length) throw Error('미션 목록이 비어 있습니다.');
  setupSources(db);
  const save = db.prepare(`INSERT INTO mission_sources(code,title,body,revision,changed) VALUES(?,?,?,?,?)
    ON CONFLICT(code) DO UPDATE SET title=excluded.title,body=excluded.body,revision=excluded.revision,
    changed=excluded.changed WHERE mission_sources.revision<>excluded.revision`);
  const seen = new Set();
  db.exec('BEGIN IMMEDIATE');
  try {
    let changed = 0;
    for (const {code,title,body} of sources) {
      if (seen.has(code) || !code || !title.trim() || !body.trim()) throw Error('원문 코드가 중복되거나 본문이 비었습니다: '+code);
      seen.add(code);
      const revision = createHash('sha256').update(JSON.stringify([normalize(title),normalize(body)])).digest('hex');
      changed += save.run(code,title,body,revision,Date.now()).changes;
    }
    db.prepare('INSERT OR REPLACE INTO mission_sync VALUES(1,?)').run(Date.now());
    db.exec('COMMIT');
    return changed;
  } catch (e) { db.exec('ROLLBACK'); throw e; }
}

export function approve(db, draft) {
  db.exec('BEGIN IMMEDIATE');
  try {
    const source = db.prepare('SELECT * FROM mission_sources WHERE code=?').get(draft.code);
    if (!source || source.revision !== draft.revision) throw Error('현재 원문 버전과 일치하지 않습니다.');
    if (!Array.isArray(draft.questions) || !draft.questions.length) throw Error('검토한 문항이 필요합니다.');
    const existing = new Set(db.prepare('SELECT question FROM missions').all().map(row=>normalize(row.question)));
    db.prepare('INSERT INTO mission_catalog VALUES(?,?) ON CONFLICT(code) DO UPDATE SET title=excluded.title').run(source.code,source.title);
    const add = db.prepare('INSERT INTO missions(id,missionCode,position,concept,question,options,answer,explanation) VALUES(?,?,?,?,?,?,?,?)');
    let count = 0;
    for (const q of draft.questions) {
      if (![q.question,q.concept,q.explanation].every(s=>typeof s==='string' && s.trim()) ||
          !Array.isArray(q.options) || q.options.length!==2 || !q.options.every(s=>typeof s==='string' && s.trim()) ||
          normalize(q.options[0])===normalize(q.options[1]) || ![0,1].includes(q.answer)) throw Error('선택지·정답·해설을 확인하세요.');
      const key = normalize(q.question);
      if (existing.has(key)) continue;
      const id = 'review-' + createHash('sha256').update(key).digest('hex');
      add.run(id,source.code,++count,q.concept,q.question,JSON.stringify(q.options),q.answer,q.explanation);
      existing.add(key);
    }
    db.prepare('UPDATE mission_sources SET approvedRevision=revision WHERE code=?').run(source.code);
    db.exec('COMMIT');
    return count;
  } catch(e) { db.exec('ROLLBACK'); throw e; }
}
