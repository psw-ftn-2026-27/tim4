const B='http://localhost:5000/api';import fs from 'fs';
const img=process.argv[2];
async function c(t,m,p,b){const f=b instanceof FormData;const r=await fetch(B+p,{method:m,headers:{...(t&&{Authorization:'Bearer '+t}),...(!f&&b&&{'Content-Type':'application/json'})},body:f?b:b?JSON.stringify(b):undefined});const x=await r.text();if(!r.ok)console.log(m,p,r.status,x.slice(0,300));try{return JSON.parse(x)}catch{return x}}
const login=async e=>(await c(null,'POST','/identity/login',{email:e,password:process.env.DEMO_PASSWORD})).accessToken;
const a=await login('explorer1@explorer.dev'),adm=await login('admin1@explorer.dev'),b=await login('explorer2@explorer.dev');
const defs=[['Tajne Petrovaradinskog podgrađa',120,'Easy',['istorija','arhitektura']],['Večernja šetnja kejom i pričama o Dunavu od Štranda do Ribarskog ostrva',80,'Easy',['priroda','reka']],['Salaši i vetrenjače',300,'Moderate',['priroda','hrana']],['Manastiri Fruške gore',5000,'Hard',['istorija','priroda']]];
let i=0;for(const [n,p,d,tags] of defs){const t=await c(a,'POST','/exploration/tours',{name:n,description:'Šetnja kroz mesta koja se retko nalaze u vodičima, sa pričama ljudi koji tu žive. '.repeat(3),difficulty:d,tags,recommendedGroupSizeMin:1,recommendedGroupSizeMax:6});
for(let k=0;k<3;k++){const f=new FormData();const o={Name:'Tačka '+(k+1),Description:'Opis tačke '+(k+1),Secret:'Tajna '+(k+1),Latitude:45.24+i*.01+k*.002,Longitude:19.84+i*.01+k*.003,IsVisibleWithoutPurchase:k===0,TourLengthInKm:k*.4};for(const x in o)f.append(x,String(o[x]));f.append('image',new Blob([fs.readFileSync(img)],{type:'image/jpeg'}),'t.jpg');await c(a,'POST',`/exploration/tours/${t.id}/key-points`,f)}
await c(a,'POST',`/exploration/tours/${t.id}/transport-times`,{transport:'Walking',minutes:45});await c(a,'POST',`/exploration/tours/${t.id}/publish`,{pricingType:'Paid',pricingAmount:p});i++}
const ps=await c(a,'GET','/payment/discounts/products');console.log(ps);
const day=n=>new Date(Date.now()+n*864e5).toISOString().slice(0,10);
const id=s=>(ps.find(x=>JSON.stringify(x).includes(s))||{});const pid=x=>x.id??x.productId;
await c(a,'POST','/payment/discounts',{productIds:[pid(id('Večernja'))],percent:25,firstDay:day(0),lastDay:day(7)});
await c(a,'POST','/payment/coupons',{discountPercent:10,validUntil:day(30),productId:pid(id('Tajne'))});
console.log(JSON.stringify(await c(a,'GET','/payment/coupons')));
await c(adm,'POST','/payment/wallet/users/20000000-0000-0000-0000-000000000002/payments',{amount:350});
console.log(await c(b,'GET','/payment/wallet/balance'),JSON.stringify(await c(b,'GET','/exploration/tours')).slice(0,900));
