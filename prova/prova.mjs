import { chromium } from "playwright"; import { existsSync, readFileSync } from "node:fs"; import { inflateSync } from "node:zlib";
import { startServer } from "../server/tests/server.mjs";
const J="https://cfrancisco.github.io/LetCook/", S="https://letscook.francisco-a-cabelo.workers.dev", site=new URL("../site/",import.meta.url).pathname;
const log=(...a)=>console.log("PROVA",...a.map(x=>typeof x==="string"?x:JSON.stringify(x)));
const s=await startServer(); const pw=await s.newResearcher("Prova");
const config=JSON.parse(readFileSync(new URL("config.json",import.meta.url),"utf8"));
const b=await chromium.launch({args:["--use-gl=swiftshader","--enable-webgl","--ignore-gpu-blocklist"]});
const c=await b.newContext({viewport:{width:1280,height:760},timezoneId:"America/Sao_Paulo",acceptDownloads:true});
let down=false; const puts=[];
await c.route(J+"**",r=>{const u=new URL(r.request().url()); const f=site+(u.pathname.replace("/LetCook/","")||"index.html"); existsSync(f)?r.fulfill({path:f}):r.fulfill({status:404,body:""});});
await c.route(S+"/**",async r=>{const q=r.request(),u=new URL(q.url()); if(u.pathname.startsWith("/api/configuracoes/")) return r.fulfill({json:config,headers:{"access-control-allow-origin":"*"}}); if(down){puts.push("caiu");return r.abort();}
  const a=await fetch(new URL(u.pathname,s.url),{method:q.method(),body:q.postData()}); puts.push(a.status); r.fulfill({status:a.status,headers:Object.fromEntries(a.headers),body:Buffer.from(await a.arrayBuffer())});});
let downloads=[];
async function open(query){ const p=await c.newPage(); p.on("pageerror",e=>log("ERR",e.message)); p.on("console",m=>{if(/Exception|Error|\[Results\]/.test(m.text())&&!/ERR_FAILED/.test(m.text())) log("console",m.text().slice(0,300));});
  p.on("download",async d=>{downloads.push([d.suggestedFilename(),readFileSync(await d.path(),"utf8")]);});
  await p.goto(J+query); await p.waitForFunction(()=>document.querySelector("#unity-loading-bar").style.display==="none",null,{timeout:180000}); await p.waitForTimeout(6000); return p; }
const foto=async(p,n)=>console.log("ARQ "+n+" "+(await p.screenshot({type:"jpeg",quality:60})).toString("base64"));
const clique=async(p,x,y)=>{await p.mouse.move(640+x*2/3,361-y*2/3); await p.waitForTimeout(150); await p.mouse.down(); await p.waitForTimeout(150); await p.mouse.up(); await p.waitForTimeout(250);};
const painel=p=>p.evaluate(()=>({aberto:document.querySelector("#results-panel").style.display==="flex",titulo:document.querySelector("#results-title").innerText,estado:document.querySelector("#results-status").innerText,codigo:document.querySelector("#results-code").innerText,ajuda:document.querySelector("#results-help").innerText,link:document.querySelector("#results-questionnaire").hidden?null:document.querySelector("#results-questionnaire").href,continuar:!document.querySelector("#results-continue").disabled}));
async function responder(p,fase){ await clique(p,-250,0); await foto(p,fase+"-quadro"); await clique(p,515,-76); await p.waitForTimeout(700); for(let i=0;i<9;i++) await clique(p,360,282-74*i); await foto(p,fase+"-eapb"); await clique(p,0,-452); await p.waitForTimeout(700); if(fase!=="inicio"){ for(let i=0;i<4;i++) await clique(p,420,302-170*i); await foto(p,fase+"-fase"); await clique(p,0,-450);} await p.waitForTimeout(1500); }
const guardada=async code=>{const l=(await s.call("GET","/api/sessoes",{password:pw})).body.sessions; const x=l.find(y=>y.participantCode===code); return x&&{...x,...(await s.call("GET","/api/sessoes/"+x.sessionId,{password:pw})).body};};
function compara(nome,g){ if(!g) return log(nome,"não está no servidor"); const csv=downloads.find(d=>d[0].endsWith("_levels.csv")),cfg=downloads.find(d=>d[0].endsWith("_config.json")); log(nome,{baixados:downloads.map(d=>d[0]),csvIgual:csv?.[1]===g.levels,configIgual:cfg?.[1]===g.config,test:g.test,complete:g.complete,inicio:g.startedAt,fim:g.endedAt,fase:g.lastLevel,versao:g.gameVersion,linhas:g.levels.trim().split("\n").length}); downloads=[]; }

async function pixel(p,x,y){ const b=await p.screenshot({type:"png",clip:{x,y,width:1,height:1}}); let o=8,z=[]; while(o<b.length){const n=b.readUInt32BE(o),k=b.toString("latin1",o+4,o+8); if(k==="IDAT") z.push(b.subarray(o+8,o+8+n)); o+=12+n;} return [...inflateSync(Buffer.concat(z)).subarray(1,4)]; }
async function quadro(p){ for(let i=0;i<90;i++){ const a=await pixel(p,460,400), b2=await pixel(p,243,420); if(a.every(v=>v>250)&&b2[0]>230&&b2[2]<200) return true; await p.waitForTimeout(1000);} log("o quadro não apareceu"); return false; }
if (process.env.PUBLICADA) { const q=await b.newPage(); const errs=[]; q.on("console",m=>{if(/Exception/.test(m.text())) errs.push(m.text().slice(0,80));}); await q.goto(J); await q.waitForFunction(()=>document.querySelector("#unity-loading-bar").style.display==="none",null,{timeout:180000}); await q.waitForTimeout(8000); log("versão publicada, exceções ao abrir",errs); await q.close(); }
const p=await open("?config=configuracao-prova-1"); await clique(p,-313,0); await p.waitForTimeout(800); const code=(await painel(p)).codigo; await p.click("#results-continue");
await responder(p,"inicio"); await p.waitForTimeout(3000); for(let i=0;i<14;i++){ await clique(p,825,0); await p.waitForTimeout(500); if(i%3===0) await foto(p,"tutorial"+i); }
for (const n of ["treino","fase1","fase2"]) { if(n==="fase1") down=true; if(n==="fase2") down=false; await quadro(p); await p.waitForTimeout(500); await responder(p,n); log(n,puts); await foto(p,n+"-depois"); if(n==="fase2") break;
  await p.waitForTimeout(3000); await clique(p,...JSON.parse(readFileSync(new URL("seguir.json",import.meta.url)))); await p.waitForTimeout(2500); await foto(p,n+"-seguir"); await clique(p,0,-210); await p.waitForTimeout(2500); await foto(p,n+"-comecar"); }
await p.waitForTimeout(1500); const f=await painel(p); log("fim",f,puts); await foto(p,"fim"); compara("sessão inteira",await guardada(code));
await p.click("#results-continue"); await p.waitForTimeout(1000); await foto(p,"creditos"); await b.close(); await s.stop(); process.exit(0);
