import {serve,launch,log} from "./comum.mjs";
await serve(8080,{"/letscook-configuracoes/":"prova/site"});const b=await launch();
const c=await b.newContext({viewport:{width:1440,height:1000},locale:"pt-BR",acceptDownloads:true});const p=await c.newPage();
p.on("console",m=>log("console",m.type(),m.text()));p.on("pageerror",e=>log("ERRO",e.message));p.on("dialog",d=>d.accept());
await p.goto("http://localhost:8080/letscook-configuracoes/");await p.waitForTimeout(800);
await p.screenshot({path:"resultado/pagina-inicio.png",fullPage:true});
const f=s=>p.locator(`[data-path="${s}"]`);
await p.fill("#author","Adriana");await p.fill("#phase-count","6");await p.screenshot({path:"resultado/pagina-problema.png"});
await f("gamesPerAssistant.Danilo").fill("0");await f("gamesPerAssistant.Eva").fill("0");
await p.locator('[data-all="1"]').fill("60");await f("phases.2.end.type").selectOption("score");await f("phases.2.end.targetScore").fill("100");
await f("phases.4.chefSpeed").fill("5.5");await f("assistants.Ana.sleepChance").fill("25");
await p.locator("h1").click();
log("problemas",await p.locator(".problems li").allTextContents(),"avisos",await p.locator(".warnings li").allTextContents());
await p.screenshot({path:"resultado/pagina-pronta.png",fullPage:true});
const [d]=await Promise.all([p.waitForEvent("download"),p.click("#download")]);log("baixou",d.suggestedFilename());await d.saveAs("resultado/"+d.suggestedFilename());
await p.screenshot({path:"resultado/pagina-baixado.png"});
await p.selectOption("#published","configuracao-exemplo-1");log("link",await p.getAttribute("#play","href"));
await p.click("#use-as-base");await p.waitForTimeout(300);log("base",await p.textContent("#file-name"));
await p.setInputFiles("#open-file","resultado/configuracao-adriana-1.json");await p.waitForTimeout(300);log("aberto",await p.textContent("#file-name"),await p.inputValue("#phase-count"),await f("phases.4.chefSpeed").inputValue());
// typing letters and a comma in a number
await f("phases.0.chefSpeed").click();await p.keyboard.press("Control+A");await p.keyboard.type("4,5");log("vírgula",await f("phases.0.chefSpeed").inputValue(),await p.locator(".problems li").allTextContents());await f("phases.0.chefSpeed").fill("4x");log("letra",await f("phases.0.chefSpeed").inputValue(),await p.locator(".problems li").allTextContents());await f("phases.0.chefSpeed").fill("4.5");await p.locator("h1").click();log("ponto",await f("phases.0.chefSpeed").inputValue(),await p.locator("#download").isEnabled());
await p.click(".wide",{trial:true}).catch(()=>{});
log("largura",await p.evaluate(()=>[document.documentElement.scrollWidth,innerWidth]));
for(const w of [1100,390]){await p.setViewportSize({width:w,height:900});await p.waitForTimeout(200);log("largura "+w,await p.evaluate(()=>[document.documentElement.scrollWidth,innerWidth]));await p.screenshot({path:`resultado/pagina-${w}.png`,fullPage:true})}
await b.close();process.exit(0);
