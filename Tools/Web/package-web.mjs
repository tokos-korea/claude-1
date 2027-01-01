// Run from the Unity project root after a WebGL build to Builds/WebDraft.
import { readFileSync, readdirSync, mkdirSync, writeFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';

const input = 'Builds/WebDraft/Build';
const output = process.argv[2] || 'Builds/WebPublish';
const art = 'Assets/_Game/Resources/DawnArt';
const files = readdirSync(input);
const pick = suffix => {
  const names = files.filter(name => name.endsWith(suffix));
  if (names.length !== 1) throw Error('Expected one ' + suffix + ' in ' + files.join(', '));
  return readFileSync(join(input,names[0]));
};
const parts = {};
const config = {
  companyName: 'DefaultCompany', productName: '클로드로 “재밌는 게임 만들어줘” 해서 만든 겜',
  productVersion: '1.0'
};
const limit = 24 * 1024 * 1024;
const emitted = new Set();
function emit(path, data) {
  if (data.length > limit) throw Error(path + ' exceeds deployment budget');
  writeFileSync(join(output,path),data);
  emitted.add(path);
  console.log(path, data.length);
  return path;
}
function fingerprint(data) {
  return createHash('sha256').update(data).digest('hex').slice(0,16);
}
mkdirSync(join(output,'Build'),{recursive:true});
const loader = pick('.loader.js');
const loaderUrl = emit('Build/' + fingerprint(loader) + '.loader.js',loader);
for(const [key,suffix] of [['dataUrl','.data'],['frameworkUrl','.framework.js'],['codeUrl','.wasm']]){
  const data = pick(suffix+'.unityweb');
  const raw = gunzipSync(data);
  if (key === 'codeUrl' && raw.readUInt32LE(0) !== 0x6d736100) throw Error('Invalid wasm');
  const name = 'Build/' + fingerprint(data) + suffix + '.unityweb';
  if (data.length <= limit) config[key] = emit(name,data);
  else {
    parts[key] = [];
    for (let i=0;i<data.length;i+=limit) {
      const chunk = data.subarray(i,i+limit);
      const path = emit(name + '.part' + parts[key].length,chunk);
      parts[key].push({path, size:chunk.length});
    }
  }
}
const html=readFileSync('Tools/Web/player.html','utf8')
  .replace('__CONFIG__',JSON.stringify(config))
  .replace('__PARTS__',JSON.stringify(parts))
  .replace('__LOADER__',JSON.stringify(loaderUrl));
emit('index.html',Buffer.from(html));
for (const [from,to] of [[art+'/Daybreak.png','dawn.png'], [art+'/Wordmark.png','title.png'],
  ['Assets/_Game/Resources/DawnWeb/OFL.txt','OFL.txt']]) emit(to,readFileSync(from));
emit('_headers',Buffer.from('/Build/*\n  Cache-Control: public, max-age=31536000, immutable\n/\n  Cache-Control: no-cache\n/index.html\n  Cache-Control: no-cache\n'));
emit('404.html',Buffer.from('<!doctype html><html lang="ko"><meta charset="utf-8"><title>404</title><a href="/">게임으로 돌아가기</a></html>'));
// Also allow the existing Pages npm run build / dist preset without installing Vite.
const copy = "const fs=require('node:fs');fs.mkdirSync('dist',{recursive:true});for(const f of ['Build','index.html','404.html','_headers','dawn.png','title.png','OFL.txt'])fs.cpSync(f,'dist/'+f,{recursive:true})";
emit('package.json',Buffer.from(JSON.stringify({name:'dawn-web',private:true,version:'1.0.0',scripts:{build:'node -e "' + copy + '"'}},null,2)+'\n'));
for (const file of readdirSync(join(output,'Build'))) {
  if(!emitted.has('Build/'+file)) throw Error('Use a fresh output folder. Found a stale asset: ' + file);
}
