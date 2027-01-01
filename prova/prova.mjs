import { chromium } from "playwright"; import { existsSync, readFileSync } from "node:fs";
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
async function responder(p,fase){ await clique(p,-250,0); await foto(p,fase+"-quadro"); await clique(p,515,-76); await p.waitForTimeout(700); for(let i=0;i<10;i++) await clique(p,360,282-74*i); await foto(p,fase+"-eapb"); await clique(p,0,-452); await p.waitForTimeout(700); if(fase!=="inicio"){ for(let i=0;i<4;i++) await clique(p,420,302-170*i); await foto(p,fase+"-fase"); await clique(p,0,-450);} await p.waitForTimeout(1500); }
const guardada=async code=>{const l=(await s.call("GET","/api/sessoes",{password:pw})).body.sessions; const x=l.find(y=>y.participantCode===code); return x&&{...x,...(await s.call("GET","/api/sessoes/"+x.sessionId,{password:pw})).body};};
function compara(nome,g){ if(!g) return log(nome,"não está no servidor"); const csv=downloads.find(d=>d[0].endsWith("_levels.csv")),cfg=downloads.find(d=>d[0].endsWith("_config.json")); log(nome,{baixados:downloads.map(d=>d[0]),csvIgual:csv?.[1]===g.levels,configIgual:cfg?.[1]===g.config,test:g.test,complete:g.complete,inicio:g.startedAt,fim:g.endedAt,fase:g.lastLevel,versao:g.gameVersion,linhas:g.levels.trim().split("\n").length}); downloads=[]; }
// 1. participante: código antes do primeiro questionário, e o primeiro envio
let p=await open("?config=configuracao-prova-1"); await clique(p,-313,0); await p.waitForTimeout(800); const inicio=await painel(p); log("código",inicio); await foto(p,"1-codigo"); await p.click("#results-continue").catch(e=>log(e.message.slice(0,100)));
await responder(p,"inicio"); await foto(p,"2-depois-do-primeiro"); log("puts",puts); const g1=await guardada(inicio.codigo); log("primeiro envio",g1&&{test:g1.test,complete:g1.complete,fase:g1.lastLevel}); await p.close();
// 2. fase de teste até o fim, com internet
p=await open("?config=configuracao-prova-1&teste=1"); puts.length=0;
const fase=async()=>{await clique(p,-313,-196); for(let i=0;i<4;i++){await p.waitForTimeout(5000); await foto(p,"t"+i);} };
await fase(); await responder(p,"teste"); let f=await painel(p); log("fim",f,puts); await foto(p,"3-fim"); compara("fim",await guardada(f.codigo));
await p.click("#results-continue").catch(e=>log(e.message.slice(0,100))); await p.waitForTimeout(500); await foto(p,"4-depois-do-painel"); await clique(p,0,-225); await p.waitForTimeout(4000); await foto(p,"5-inicio");
// 3. outra sessão na mesma aba, sem internet até o fim, e a página reaberta
puts.length=0; down=true; await fase(); await responder(p,"queda"); f=await painel(p); log("sem internet",f); await foto(p,"6-enviando"); await p.waitForTimeout(31000); log("30 s depois",await painel(p),puts); await foto(p,"7-nao-enviou"); const codigo=f.codigo; await p.close(); down=false; puts.length=0;
p=await open("?config=configuracao-prova-1"); log("reaberto",puts); compara("reaberto",await guardada(codigo));
await b.close(); await s.stop(); process.exit(0);
