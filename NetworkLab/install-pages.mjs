import fs from 'node:fs';
import {mapFiles} from './map-index.mjs';
import {fileURLToPath} from 'node:url';
for(const [source,dest] of [['index.html','lab.html'],['client.html','client.html'],['public-index.html','index.html'],['public-index.html','lobby.html']])fs.copyFileSync(fileURLToPath(new URL(source,import.meta.url)),fileURLToPath(new URL('../Builds/Web/'+dest,import.meta.url)));
fs.cpSync(fileURLToPath(new URL('fonts/',import.meta.url)),fileURLToPath(new URL('../Builds/Web/fonts/',import.meta.url)),{recursive:true});
console.log('Chapter lobby and lab pages installed');

fs.cpSync(fileURLToPath(new URL('art/',import.meta.url)),fileURLToPath(new URL('../Builds/Web/art/',import.meta.url)),{recursive:true});

fs.mkdirSync(new URL('../Builds/Web/maps/',import.meta.url),{recursive:true});
for(const name of ["courses.mjs","simulation.mjs","local-play.mjs","obstacles.mjs","map-list.mjs",...mapFiles])fs.copyFileSync(fileURLToPath(new URL(name,import.meta.url)),fileURLToPath(new URL('../Builds/Web/'+name,import.meta.url)));
