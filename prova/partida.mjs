import { questionario } from "./jogo.mjs";
// plano.ajudantes[i]: quem joga a fase i (0 = treino); null = sem ajudante. plano.jogar(g, i): o que fazer dentro da fase.
export async function jogar(g, nome, plano) {
  await g.clique(430, 360); await g.espera(3000);
  await questionario(g, "antes", { perguntas: 0 });
  for (let i = 0; i < 14 && !g.linhas.some((l) => l.includes("Go to Select Assistant")); i++) { await g.tecla("KeyD"); await g.espera(500); }
  let marca = g.linhas.length;
  await g.espera(4000);
  for (let i = 0; i < plano.ajudantes.length; i++) {
    const quem = plano.ajudantes[i]; const r = "f" + i;
    if (quem === null) { await g.foto(r + "-aviso"); marca = g.linhas.length; await g.clique(640, 500); }
    else {
      const mostra = () => [...g.linhas].reverse().find((l) => l.includes("Showing Nickname"))?.match(/Nickname: (.*?) +with/)?.[1];
      for (let k = 0; k < 12 && mostra() !== quem; k++) await g.tecla("KeyD");
      await g.espera(500); await g.foto(r + "-escolha"); marca = g.linhas.length; await g.tecla("Enter");
    }
    await g.log(">> Starting level", 20000, marca); await g.espera(14000); await g.foto(r + "-comeco");
    if (plano.jogar) await plano.jogar(g, i, r);
    if (!(await g.log("Open Feedback Menu", 900000, marca))) break; await g.espera(3000);
    await questionario(g, r, { perguntas: quem === null ? 4 : 5 });
    await g.espera(1500); marca = g.linhas.length; await g.foto(r + "-estrelas"); for (let t = 0; t < 4 && !g.linhas.slice(marca).some((l) => /Loading Assistant|End of the session/.test(l)); t++) { await g.clique(488, 538); await g.espera(3000); if (plano.ajudantes[i + 1] === null) break; }
  }
  await g.log("End of the session", 15000); await g.espera(6000); await g.foto("fim"); await g.espera(3000);
  console.log(nome, "arquivos", g.arquivos.join(" ")); await g.browser.close();
}
