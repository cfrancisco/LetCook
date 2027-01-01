import { writeFileSync } from "node:fs";
import { navegador, ligar, preencher, abrirJogo, pronto, PAGINA } from "./pagina.mjs";
const { browser, context, pedidos } = await navegador(1, { width: 1440, height: 1000 });
const p = await context.newPage(); p.on("pageerror", (e) => console.log("ERRO", e.message)); p.on("dialog", (d) => d.accept());
const foto = (n, alvo = p) => alvo.screenshot({ path: "/tmp/out/" + n + ".png" });
const botao = () => p.evaluate(() => ({ testar: !document.querySelector("#test-draft").disabled, publicar: !document.querySelector("#publish").disabled, lista: document.querySelector("#play-test").innerText }));
await p.goto(PAGINA); await p.waitForFunction(() => document.querySelector("#published").options.length === 2);
console.log("sem nome, padrao", await botao()); await foto("pagina-sem-nome");
// Sem rascunho neste navegador.
const vazio = await context.newPage(); await vazio.goto("https://cfrancisco.github.io/LetCook/?config=rascunho"); await vazio.waitForTimeout(1500); await foto("jogo-sem-rascunho", vazio); await vazio.close();
await p.selectOption("#published", "configuracao-exemplo-1"); console.log("escolhida", await botao());
await preencher(p, "Adriana"); console.log("com nome", await botao()); await p.evaluate(() => scrollTo(0, 0)); await foto("pagina");
await p.fill('[data-path="phases.0.chefSpeed"]', "0"); await p.keyboard.press("Tab"); console.log("com problema", await botao()); await p.evaluate(() => scrollTo(0, 0)); await foto("pagina-com-problema");
await p.fill('[data-path="phases.0.chefSpeed"]', "6"); await p.keyboard.press("Tab");
await p.setViewportSize({ width: 390, height: 844 }); await p.locator("#test-draft").scrollIntoViewIfNeeded(); await foto("pagina-celular"); await p.setViewportSize({ width: 1440, height: 1000 });
const g = await abrirJogo(context, p, "g"); await g.page.setViewportSize({ width: 1280, height: 760 }); await g.page.waitForTimeout(1500); await foto("jogo-carregando", g.page);
await pronto(g); await foto("jogo-inicio", g.page);
console.log("GUARDADO", await p.evaluate(() => JSON.stringify(Object.entries(localStorage).map(([k, v]) => [k, v.length, JSON.parse(v).savedAt]))));
// Recarregar abre o mesmo rascunho; um rascunho que o jogo recusa mostra os problemas.
await p.evaluate(() => { const d = JSON.parse(localStorage["letscook-rascunho"]); d.text = d.text.replace('"chefSpeed": 6', '"chefSpeed": 0'); d.savedAt = "2026-12-20T15:30:00.000Z"; localStorage["letscook-rascunho"] = JSON.stringify(d); });
g.linhas.length = 0; await g.page.reload(); await g.log("chefSpeed", 240000); await g.espera(6000); console.log(g.linhas.filter((l) => l.includes("[Protocol]")).join(" | ")); await foto("jogo-rascunho-com-problema", g.page);
console.log("SERVIDOR", pedidos.join(", ")); await browser.close(); process.exit(0);
