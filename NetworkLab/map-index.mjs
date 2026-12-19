import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
const dir=fileURLToPath(new URL('./maps/',import.meta.url));
const ids=fs.readdirSync(dir).filter(f=>/^[a-z][a-z0-9_-]*\.mjs$/.test(f)).sort().map(f=>f.slice(0,-4));
const src=ids.map((id,i)=>"import map"+i+" from './maps/"+id+".mjs';").join('\n')+
  '\nexport const maps=new Map(['+ids.map((id,i)=>"['"+id+"',map"+i+"]").join(',')+']);\n';
fs.writeFileSync(new URL('./map-list.mjs',import.meta.url),src);
export const mapFiles=ids.map(id=>'maps/'+id+'.mjs');
