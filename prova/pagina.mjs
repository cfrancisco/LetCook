import { navegador, ligar } from "./jogo.mjs";
export const PAGINA = "https://cfrancisco.github.io/letscook-configuracoes/";
/** Preenche como um pesquisador: 2 fases de 20 s, treino de 15 s, chef na velocidade 6. */
export async function preencher(p, nome) {
  const por = async (sel, v) => { await p.locator(sel).fill(String(v)); await p.keyboard.press("Tab"); };
  if (nome) await por("#author", nome);
  await por("#phase-count", 2);
  await por('[data-path="training.end.seconds"]', 15);
  for (const i of [0, 1]) { await por(`[data-path="phases.${i}.end.seconds"]`, 20); await por(`[data-path="phases.${i}.chefSpeed"]`, 6); }
  for (const [a, n] of Object.entries({ Ana: 1, Breno: 1, Carlos: 0, Danilo: 0, Eva: 0 })) await por(`[data-path="gamesPerAssistant.${a}"]`, n);
}
export async function abrirJogo(context, p, nome) {
  const [nova] = await Promise.all([context.waitForEvent("page"), p.click("#test-draft")]);
  console.log("ABRIU", nova.url(), "opener", await nova.evaluate(() => window.opener));
  return ligar(context.browser(), nova, nome);
}
export async function pronto(g) {
  await g.log("[Protocol]", 240000); await g.espera(9000); console.log(g.linhas.filter((l) => l.includes("[Protocol]")).join(" | "));
}
export { navegador, ligar };
