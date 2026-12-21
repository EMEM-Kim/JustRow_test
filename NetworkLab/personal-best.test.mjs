import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import test from 'node:test';

test('profile keeps only the personal non-demo fastest time and links to setup',async()=>{
  const dir=await mkdtemp(join(tmpdir(),'justrow-best-'));
  const file=join(dir,'records.sqlite');
  const env={...process.env,PORT:'0',HOST:'127.0.0.1',ROW_DB:file};
  delete env.MISSION_CHECKLIST_PASSWORD;
  async function start(){
    const server=spawn(process.execPath,['NetworkLab/server.mjs'],{env,stdio:['ignore','pipe','inherit']});
    const [chunk]=await once(server.stdout,'data');
    return {server,base:String(chunk).match(/http:\/\/[^ ]+/)[0]};
  }
  async function stop(server){
    const exit=once(server,'exit');
    server.kill();
    await exit;
  }
  let {server,base}=await start();
  try{
    const credentials={username:'profile_test',password:'test-password'};
    for(const action of ['register','login']){
      const res=await fetch(base+'/records/'+action,{method:'POST',body:JSON.stringify(credentials)});
      assert.equal(res.status,200);
      if(action==='login')credentials.cookie=res.headers.get('set-cookie').split(';')[0];
    }
    const read=async route=>await (await fetch(base+'/records/'+route,{headers:{cookie:credentials.cookie}})).json();
    const getTimes=async()=> (await read('me/bests')).map(row=>row.bestMs);
    const user=await read('me');
    assert.deepEqual(await getTimes(),[null,null]);
    const db=new DatabaseSync(file);
    try{
      const insert=db.prepare("INSERT INTO runs VALUES(?,'tutorial',?, ?,2,?,?,?,0,0,0)");
      const member=db.prepare('INSERT INTO members VALUES(?,?)');
      for(const [id,ms,finished,demo,mode] of [['first',22000,1,0,'coop'],['slower',25000,1,0,'coop'],['demo',100,1,1,'coop'],['failed',200,0,0,'coop'],['versus',300,1,0,'versus']]){
        insert.run(id,mode,String(user.id),ms,finished,demo);
        member.run(id,user.id);
      }
      assert.deepEqual(await getTimes(),[22000,null]);
      insert.run('faster','coop',String(user.id),18000,1,0);
      member.run('faster',user.id);
      assert.deepEqual(await getTimes(),[18000,null]);
      db.exec('DROP TRIGGER update_personal_best; DROP TABLE personal_bests');
    } finally { db.close(); }
    await stop(server);
    ({server,base}=await start());
    assert.deepEqual(await getTimes(),[18000,null]);
    const page=await (await fetch(base+'/records/account')).text();
    assert.equal([...page.matchAll(/href="\.\.\/\?setup=1"/g)].length,2);
    assert.match(page,/맵별 최고 클리어 시간/);
    assert.doesNotMatch(page,/\/ranking\?/);
  }finally{await stop(server);await rm(dir,{recursive:true,force:true});}
});
