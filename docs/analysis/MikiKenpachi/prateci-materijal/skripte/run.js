// node run.js S phase filter parallel ids|survivors:<phase>|all
const {spawn}=require('child_process'),fs=require('fs');const [,,S,phase,filter,par,sel]=process.argv;
let L=[{id:'KONTROLA',n:0},...JSON.parse(fs.readFileSync(S+'/list.json'))];
if(sel.startsWith('survivors:')){const r=JSON.parse(fs.readFileSync(`${S}/res-${sel.slice(10)}.json`));L=L.filter(x=>r[x.id].failed===0||x.n===0)}
else if(sel!=='all')L=L.filter(x=>sel.split(',').includes(x.id));
const dll=S+'/mut/backend/Modules/Exploration/Exploration.Tests/bin/Debug/net10.0/Exploration.Tests.dll';const res={};const t0=Date.now();
const one=x=>new Promise(ok=>{const t=`${S}/tmp/${phase}-${x.id}`;fs.mkdirSync(t,{recursive:true});
 const a=['test',dll];if(filter!=='-')a.push('--filter',filter);
 const p=spawn('dotnet',a,{env:{...process.env,MUT:String(x.n),TEMP:t,TMP:t,EXPLORER_TEST_DATABASE:`Host=localhost;Port=5432;Database=mut-${phase}-${x.id.toLowerCase()};Username=postgres;Password=admin;Maximum Pool Size=12`}});
 let o='';p.stdout.on('data',d=>o+=d);p.stderr.on('data',d=>o+=d);
 p.on('close',c=>{const s=o.match(/Failed:\s+(\d+), Passed:\s+(\d+)/);res[x.id]={code:c,failed:s?+s[1]:-1,passed:s?+s[2]:0,tests:[...o.matchAll(/^\s+Failed (\S+)/gm)].map(m=>m[1].split('.').slice(-2).join('.'))};if(!s)res[x.id].out=o.slice(-1500);ok()})});
(async()=>{const q=[...L];await Promise.all(Array.from({length:+par},async()=>{while(q.length)await one(q.shift())}));
fs.writeFileSync(`${S}/res-${phase}.json`,JSON.stringify(res,null,1));
for(const x of L){const r=res[x.id];console.log(r.failed===0?'PREZIVEO':r.failed<0?'GRESKA':'uhvacen',x.id,`${r.failed}/${r.failed+r.passed}`,r.failed===0?x.d||'':r.tests.slice(0,2).join(' | '))}
console.log('sekundi',Math.round((Date.now()-t0)/1000))})();
