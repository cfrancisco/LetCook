import { chromium } from "playwright-core";
import { appendFileSync, existsSync } from "node:fs";
const TIPOS = { html: "text/html", js: "text/javascript", css: "text/css", json: "application/json", webp: "image/webp", woff2: "font/woff2", ttf: "font/ttf", wasm: "application/wasm" };
/** A pagina (branch) e o jogo (build da branch), os dois no endereco de verdade. O servidor so responde a lista. */
export async function navegador(escala, tela = { width: 1280, height: 760 }) {
  const browser = await chromium.launch({ channel: "chrome", args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist", "--mute-audio"] });
  const context = await browser.newContext({ viewport: tela, deviceScaleFactor: escala, acceptDownloads: true, locale: "pt-BR", timezoneId: "America/Sao_Paulo" });
  const pasta = (base, dir) => context.route(base + "**", async (r) => { const u = new URL(r.request().url()); const f = dir + (decodeURIComponent(u.pathname.slice(new URL(base).pathname.length)) || "index.html");
    existsSync(f) ? r.fulfill({ path: f, contentType: TIPOS[f.split(".").pop()] ?? "application/octet-stream" }) : r.fulfill({ status: 404, body: "" }); });
  await pasta("https://cfrancisco.github.io/LetCook/", process.env.RAIZ + "/jogo/");
  await pasta("https://cfrancisco.github.io/letscook-configuracoes/", process.env.RAIZ + "/pagina/site/");
  const pedidos = [];
  await context.route("https://letscook.francisco-a-cabelo.workers.dev/**", (r) => { const u = new URL(r.request().url()); pedidos.push(r.request().method() + " " + u.pathname);
    return u.pathname === "/api/configuracoes" ? r.fulfill({ json: { configs: [{ name: "configuracao-exemplo-1" }] }, headers: { "access-control-allow-origin": "*" } }) : r.abort(); });
  return { browser, context, pedidos };
}
export function ligar(browser, page, nome) {
  const linhas = []; const t0 = Date.now(); const arquivos = [];
  page.on("dialog", (d) => { console.log("DIALOGO", d.message().slice(0, 500)); d.dismiss(); });
  page.on("pageerror", (e) => console.log("ERRO", e.message.slice(0, 300)));
  page.on("console", (m) => { const l = m.text().trim().split("\n")[0].slice(0, 220); linhas.push(l); appendFileSync("/tmp/out/console-" + nome + ".txt", ((Date.now() - t0) / 1000).toFixed(1) + " " + l + "\n"); });
  page.on("download", async (d) => { const f = "/tmp/out/" + nome + "_" + d.suggestedFilename(); await d.saveAs(f); arquivos.push(f); console.log("BAIXOU", d.suggestedFilename()); });
  let n = 0;
  const g = { page, browser, linhas, arquivos,
    diz: (s) => console.log(((Date.now() - t0) / 1000).toFixed(0) + "s", s),
    espera: (ms) => page.waitForTimeout(ms),
    foto: async (s) => { const f = nome + "-" + String(++n).padStart(2, "0") + "-" + s + ".jpg"; await page.screenshot({ path: "/tmp/out/" + f, type: "jpeg", quality: 80, timeout: 60000 }); g.diz("foto " + f); },
    clique: async (x, y) => { await page.mouse.move(x, y); await page.waitForTimeout(400); await page.mouse.down(); await page.waitForTimeout(500); await page.mouse.up(); await page.waitForTimeout(500); },
    tecla: async (k, ms = 300) => { await page.keyboard.down(k); await page.waitForTimeout(ms); await page.keyboard.up(k); await page.waitForTimeout(400); },
    log: async (texto, ms = 60000, desde = 0) => { const fim = Date.now() + ms; while (Date.now() < fim) { if (linhas.slice(desde).some((l) => l.includes(texto))) return true; await page.waitForTimeout(200); } g.diz("NAO VEIO: " + texto); return false; },
  };
  return g;
}
export async function questionario(g, rotulo, { perguntas }) {
  const enviado = async (texto, acao) => { for (let t = 0; t < 5; t++) { const m = g.linhas.length; await acao(); if (await g.log(texto, 4000, m)) return true; } return false; };
  await g.foto(rotulo + "-emoji");
  await enviado("Open round questionnaire", async () => { await g.clique(560, 380); await g.clique(977, 412); }); await g.espera(1500);
  // A pagina das emocoes so avanca cheia: repete os cliques ate a seguinte abrir (ou, antes do tutorial, ate gravar).
  const emocoes = async () => { for (let i = 0; i < 9; i++) await g.clique(640 + i * 40, 173 + Math.round(i * 49.3)); };
  if (!perguntas) { const ok = await enviado("[DatabaseToCsv] Round questionnaire", async () => { await emocoes(); await g.foto(rotulo + "-eapb"); await g.clique(640, 662); }); if (!ok) { console.log("PAROU no questionario"); await g.browser.close(); process.exit(1); } return; }
  await emocoes(); await emocoes(); await g.foto(rotulo + "-eapb"); await g.clique(640, 662); await g.espera(2000);
  await enviado("[DatabaseToCsv] Round questionnaire", async () => { for (let i = 0; i < perguntas; i++) await g.clique(700 + i * 60, Math.round(159 + (i * (perguntas === 5 ? 400 : 340)) / (perguntas - 1))); await g.foto(rotulo + "-rodada"); await g.clique(640, 660); });
}
