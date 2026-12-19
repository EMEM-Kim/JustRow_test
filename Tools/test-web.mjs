import {fork} from "node:child_process";
import {once} from "node:events";
import fs from "node:fs";
import assert from "node:assert/strict";
import {createHash} from "node:crypto";
import {setTimeout as sleep} from "node:timers/promises";
fs.mkdirSync("Evidence",{recursive:true});
const port=Number(process.env.TEST_PORT||19873);
const origin="http://127.0.0.1:"+port;
const server=fork("NetworkLab/server.mjs",[],{env:{...process.env,HOST:"127.0.0.1",PORT:String(port)}});
try{
 for(let i=0;i<50;i++){
  if(server.exitCode!==null)throw Error("Server failed to start");
  try{if((await fetch(origin+"/health")).ok)break;}catch{}
  await sleep(100);
 }
 for(const name of ["index.html","client.html","Build/Web.loader.js","Build/Web.framework.js","Build/Web.wasm","Build/Web.data","maps/demo.mjs","art/ui/start.mp4"]){
  const res=await fetch(origin+"/"+name);
  assert.equal(res.status,200,name);
  const digest=b=>createHash("sha256").update(b).digest("hex");
  assert.equal(digest(new Uint8Array(await res.arrayBuffer())),digest(fs.readFileSync("Builds/Web/"+name)),name);
 }
 const client=fork("NetworkLab/chapter2-network-test.mjs",[],{env:{...process.env,ROWING_TEST_SOCKET:origin.replace("http:","ws:")+"/rowing"}});
 const [code]=await once(client,"exit");
 assert.equal(code,0);
}finally{server.kill();}
