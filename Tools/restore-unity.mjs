import {existsSync,copyFileSync,mkdirSync,statSync,constants,readFileSync} from 'node:fs';
import {dirname,resolve,relative,isAbsolute} from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
const root=fileURLToPath(new URL('../',import.meta.url));
const files=JSON.parse(readFileSync(new URL('unity-inputs.json',import.meta.url),'utf8'));
const source=process.argv[2] && resolve(process.argv[2]);
let missing=0,different=0,copied=0;
for(const [name,expected] of Object.entries(files)){
 const target=resolve(root,name);
 if(!name.startsWith('Assets/')||name.includes('..')||isAbsolute(name)||relative(root,target).startsWith('..'))throw Error(name);
 const input=source&&resolve(source,name);
 if(!existsSync(target)&&input&&existsSync(input)&&statSync(input).isFile()){
  mkdirSync(dirname(target),{recursive:true});
  copyFileSync(input,target,constants.COPYFILE_EXCL);copied++;
 }
 if(!existsSync(target)){if(missing++<10)console.error('Missing:',name);continue;}
 if(createHash('sha256').update(readFileSync(target)).digest('hex')!==expected){
  if(different++<10)console.warn('Different version:',name);
 }
}
console.log({files:Object.keys(files).length,copied,missing,different});
if(missing||different)process.exitCode=1;
