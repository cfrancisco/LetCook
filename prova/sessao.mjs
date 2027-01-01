import { readFileSync } from "node:fs";
import { navegador, preencher, abrirJogo, pronto, PAGINA } from "./pagina.mjs"; import { jogar } from "./partida.mjs";
const { browser, context, pedidos } = await navegador(0.5);
const p = await context.newPage(); await p.goto(PAGINA); await p.waitForFunction(() => document.querySelector("#published").options.length === 2);
await preencher(p, null); // sem nome
const g = await abrirJogo(context, p, "s"); await pronto(g); await g.foto("inicio");
await jogar(g, "sessao", { ajudantes: ["Ana", "Ana", "Breno"] }).catch((e) => console.log("ERRO", e.message));
for (const f of g.arquivos) { const t = readFileSync(f, "utf8"); console.log("ARQUIVO", f, t.length);
  if (f.endsWith("_config.json")) { const c = JSON.parse(t); console.log("CONFIG", JSON.stringify({ studyCode: c.studyCode, configVersion: c.configVersion, test: c.test, complete: c.complete, linkConfig: c.linkConfig, versao: c.gameVersion, fases: c.phases.length, jogadas: c.played.map((f) => [f.level, f.chefSpeed, f.end.seconds, f.assistant?.name]) })); }
  else console.log("CSV linhas", t.trim().split("\n").length, t.trim().split("\n").map((l) => l.split(";").slice(0, 2).join(" ")).join(" | ")); }
console.log("SERVIDOR", pedidos.join(", ")); process.exit(0);
