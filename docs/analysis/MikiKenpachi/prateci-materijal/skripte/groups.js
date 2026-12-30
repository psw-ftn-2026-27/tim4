const {spawn}=require('child_process'),fs=require('fs');const S=process.argv[2];const L=JSON.parse(fs.readFileSync(S+'/list.json'));const n=i=>L.find(x=>x.id===i).n;
const G={g1:'E12,E14,E15,E17,E31,V01,V02,V03,V04,S06',g2:'S01,U01,U02,W03,D01,P06,P07,P09,T02,E18',g3:'T04,T05,T06,T07,N04,N05,N06,N07,Q03,Q04'};
const skip='FullyQualifiedName!~Unit.&FullyQualifiedName!~Integration.TourExecutions&FullyQualifiedName!~Integration.TourReplanning&';
const half=['FullyQualifiedName~Integration.TourBrowsing|FullyQualifiedName~Integration.Narration|FullyQualifiedName~Integration.TourPlanning',skip+'FullyQualifiedName!~Integration.TourBrowsing&FullyQualifiedName!~Integration.Narration&FullyQualifiedName!~Integration.TourPlanning'];
const dll=S+'/mut/backend/Modules/Exploration/Exploration.Tests/bin/Debug/net10.0/Exploration.Tests.dll';
for(const g in G)half.forEach((f,h)=>{const k=g+h,t=S+'/tmp/'+k;fs.mkdirSync(t,{recursive:true});
const p=spawn('dotnet',['test',dll,'--filter',f],{env:{...process.env,MUT:G[g].split(',').map(n).join(','),TEMP:t,TMP:t,EXPLORER_TEST_DATABASE:`Host=localhost;Port=5432;Database=mut-${k};Username=postgres;Password=admin;Maximum Pool Size=12`}});let o='';p.stdout.on('data',d=>o+=d);p.on('close',()=>console.log(k,(o.match(/(Failed|Passed)!.*/)||[o.slice(-500)])[0],[...o.matchAll(/^\s+Failed (\S+)/gm)].map(m=>m[1].split('.').slice(-2).join('.')).join(' | ')))})
