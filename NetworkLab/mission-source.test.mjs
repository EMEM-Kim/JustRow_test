import test from 'node:test';
import assert from 'node:assert/strict';
import { DatabaseSync } from 'node:sqlite';
import { readFileSync } from 'node:fs';
import { installMissionBank } from '../Records/mission-bank.mjs';
import { saveSources, approve } from '../Records/mission-source.mjs';

test('source refresh is idempotent and publishing requires a reviewed current revision',()=>{
  const db = new DatabaseSync(':memory:');
  try {
    db.exec(readFileSync(new URL('../Records/schema.sql',import.meta.url),'utf8'));
    db.exec("ALTER TABLE missions ADD COLUMN missionCode TEXT DEFAULT 'B1-1'; ALTER TABLE missions ADD COLUMN concept TEXT DEFAULT 'HTML'");
    installMissionBank(db);
    const source = {code:'B12-1',title:'새 미션',body:'새 원문'};
    assert.equal(saveSources(db,[source]),1);
    assert.equal(saveSources(db,[{...source,body:'새   원문'}]),0);
    const revision = db.prepare('SELECT revision FROM mission_sources').get().revision;
    const count = ()=>db.prepare('SELECT count(*) AS n FROM missions WHERE missionCode=?').get(source.code).n;
    assert.equal(count(),0);
    const q = {concept:'배열',question:'새 문제?',options:['가','나'],answer:0,explanation:'가가 맞습니다.'};
    const draft = {code:source.code,revision,questions:[q,{...q,question:'새   문제?'}]};
    assert.throws(()=>approve(db,{...draft,questions:[q,{...q,answer:3}]}));
    assert.equal(count(),0);
    assert.equal(approve(db,draft),1);
    assert.equal(approve(db,draft),0);
    assert.equal(saveSources(db,[{...source,body:'수정 원문'}]),1);
    assert.throws(()=>approve(db,draft),/버전/);
    assert.equal(count(),1);
  } finally { db.close(); }
});
