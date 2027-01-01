# Contrato: servidor de resultados (entrega 3)

**Proposta de 01/01/2027.** Nada foi criado ainda: nem código, nem conta. Substitui o antigo
`api.md`.

O jogo envia os resultados ao servidor no fim de cada fase. Cada pesquisador entra em uma página
com a senha dele e baixa tudo. O download no navegador do participante continua igual.

| Já decidido pelo responsável | Proposto aqui, a confirmar |
|---|---|
| Todo pesquisador baixa os dados de todos | Código do participante, criado pelo jogo |
| Custo zero, na conta Cloudflare pessoal | Senha sorteada pela página, não inventada |
| Uma senha por pesquisador, enviada por e-mail | O e-mail sai da caixa do responsável, não do servidor |

## O que o jogo envia
Os mesmos dois arquivos de hoje, `_levels.csv` e `_config.json`, inteiros, a cada gravação: depois
do primeiro questionário, do treino e de cada fase, e no fim. São 13 envios em uma sessão de 10 fases.

```
PUT /api/sessoes/{sessionId}
{ "levels": "level;nickname;...", "config": { "sessionId": "...", "participantCode": "K7M4QX", ... } }
```

- `sessionId` já existe no `_config.json` e identifica a sessão.
- `participantCode` é o único campo novo no `_config.json`. **O CSV não muda.**
- O servidor lê `test`, `complete`, `linkConfig`, `gameVersion` e a última fase de dentro do
  `config`. Nada é informado em dois lugares.
- No Editor do Unity o jogo não envia nada.

| Resposta | Quando | O que o jogo faz |
|---|---|---|
| 200 | Gravou, ou já tinha um envio igual ou mais novo | Marca como enviado |
| 400 | Arquivo que não é do jogo, ou `sessionId` diferente do endereço | Não repete; vale o download |
| 409 | O CSV não continua o que já está guardado | Não repete; vale o download |
| 413 | Mais de 1 MB | Não repete; vale o download |
| Sem resposta, 429 ou 5xx | Internet ou servidor fora | Tenta de novo |

**Por que não duplica nem perde linhas:** o CSV só cresce. O servidor aceita um envio se ele começa
com o que já está guardado, e ignora um envio antigo que chegou atrasado. `complete` nunca volta de
`true` para `false`.

## Se a internet cair
O servidor nunca impede ninguém de jogar. Cada fase é gravada primeiro no navegador, como hoje, e
só depois enviada.

| Situação | O que acontece |
|---|---|
| Cai no meio da sessão | O jogo continua. Tenta de novo a cada 30 s e no fim de cada fase. Basta o último envio chegar, porque ele leva tudo. |
| Ainda fora no fim, ou no "Sair" | A tela mostra "Enviando suas respostas, não feche esta página". Depois de 30 s, avisa que não conseguiu e pede para mandar ao pesquisador os arquivos baixados. Continua tentando enquanto a página estiver aberta. |
| A pessoa fecha a aba | As fases já enviadas estão no servidor. As pendentes são enviadas quando o jogo for aberto de novo no mesmo navegador. |
| O envio chegou, mas a resposta se perdeu | O jogo repete, e o servidor responde 200 sem duplicar. |

**O que ainda se perde:** a fase em andamento, como hoje. E também as fases pendentes, se a pessoa
fechar a aba sem internet e nunca mais abrir o jogo naquele navegador, ou se usar janela anônima.

## Código do participante (proposta)
- O jogo sorteia 6 letras e números, sem os que se confundem (0 e O, 1 e I). Exemplo: `K7M4QX`.
- Aparece antes do primeiro questionário e no fim, com o aviso: "Anote este código. Com ele você
  pode pedir para apagar suas respostas."
- O jogo não pede nome, apelido nem e-mail, e o servidor não grava o endereço IP.
- O código não vai para o termo de consentimento. Se fosse, o termo ligaria o nome da pessoa às
  respostas, e os dados deixariam de ser anônimos.
- Um código repetido não mistura ninguém: quem separa as sessões é o `sessionId`.

## Página dos pesquisadores
Fica no endereço do próprio servidor. Um campo de senha e, depois dele, a lista das sessões:
código, configuração, data, última fase e se terminou.

- **Coleta** é a aba que abre. **Testes** é outra aba, com as sessões de `test: true`. Nenhum
  download junta as duas.
- Filtro por configuração.
- **Baixar tudo** gera um `.zip` com os dois arquivos de cada sessão da aba e do filtro. Cada arquivo
  se chama `<código>_<data e hora>_levels.csv` ou `..._config.json`, com `teste_` ou `incompleta_`
  na frente, como hoje.
- Uma sessão incompleta aparece com a fase em que parou. Ela pode estar em andamento.

### Senhas
- O responsável cria o pesquisador pelo nome. A página sorteia uma senha de 20 letras e números e a
  mostra **uma única vez**, para ele enviar do próprio e-mail junto com o endereço.
- O servidor guarda só o hash (SHA-256). Perdeu a senha: o responsável gera outra, e a antiga para
  de valer na hora. Saiu do projeto: desliga.
- A senha fica só na memória da página. Recarregar pede de novo.
- O responsável entra com uma senha própria, guardada como segredo na Cloudflare. Só ele vê a parte
  de pesquisadores e o botão de apagar uma sessão.

Por que sorteada: uma senha inventada exige um hash lento de propósito, que não cabe nos 10 ms de
processamento do plano grátis. Com 20 caracteres sorteados, o hash rápido é seguro.

Por que o servidor não manda o e-mail: no plano grátis, a Cloudflare só envia para endereços
verificados na própria conta.

| Rota | Quem |
|---|---|
| `PUT /api/sessoes/{sessionId}` | jogo |
| `GET /api/sessoes` (lista) e `GET /api/sessoes/{sessionId}` (os dois arquivos) | pesquisador |
| `DELETE /api/sessoes/{sessionId}` | responsável |
| `GET` e `POST /api/pesquisadores`, `POST /api/pesquisadores/{nome}/senha`, `DELETE /api/pesquisadores/{nome}` | responsável |

A senha vai no cabeçalho `Authorization`, nunca no endereço. Sem senha válida: 401.

## O que fica guardado
Duas tabelas no D1:

- `sessoes`: `session_id` (chave), `participant_code`, `link_config`, `game_version`, `test`,
  `complete`, `last_level`, `levels_csv`, `config_json`, `criada_em`, `atualizada_em`.
- `pesquisadores`: `nome` (chave), `senha_hash`, `criada_em`, `desligada_em`.

O código fica em `server/`, neste repositório, para o contrato e o jogo mudarem juntos. O
repositório é público: senhas, chaves e resultados nunca entram nele.

## Cabe no plano grátis?
Limites lidos nas páginas da Cloudflare em 01/01/2027:

| Limite grátis | Uma sessão usa | Cabem |
|---|---|---|
| 100 mil requisições por dia | menos de 30 | mais de 3 mil sessões por dia |
| 100 mil linhas gravadas por dia | menos de 20 | mais de 5 mil sessões por dia |
| 500 MB por banco | cerca de 30 KB | mais de 10 mil sessões |

- Ao passar de um limite diário, o servidor devolve erro até as 21h de Brasília. Os envios ficam
  pendentes no jogo, como em uma queda de internet.
- A página do produto diz que não precisa de cartão para começar. Se o cadastro pedir, paramos ali.
- O banco guarda 7 dias de histórico para desfazer um erro. Por isso, uma sessão apagada só some
  de vez depois de 7 dias.

Fontes: [Workers](https://developers.cloudflare.com/workers/platform/limits/),
[D1](https://developers.cloudflare.com/d1/platform/limits/),
[preços do D1](https://developers.cloudflare.com/d1/platform/pricing/),
[cartão](https://www.cloudflare.com/products/workers/),
[região](https://developers.cloudflare.com/d1/configuration/data-location/),
[e-mail](https://developers.cloudflare.com/changelog/post/2026-11-24-email-sending-workers-free/).

## Riscos aceitos
- **Dados fora do Brasil.** O D1 não funciona na América do Sul. A proposta é o leste da América do
  Norte. Falta conferir se o termo aprovado pelo CEP cobre isso.
- **Qualquer pessoa com o link do jogo pode enviar uma sessão**, porque o jogo é público. O servidor
  só aceita o formato do jogo, e o responsável apaga o que não for da coleta. Um ataque gastaria o
  limite do dia ou o espaço do banco, sem gerar cobrança.

## Só o responsável pode fazer
1. Abrir a conta na Cloudflare, no plano grátis, e escolher o nome que entra no endereço
   (`letscook.<nome>.workers.dev`).
2. Criar uma chave de acesso limitada a Workers e D1 e salvá-la nos segredos do GitHub, para a
   publicação ser automática como a do jogo.
3. Definir a própria senha de responsável na Cloudflare.
4. Mandar a senha de cada pesquisador.
5. Confirmar com o orientador que o termo cobre dados anônimos guardados fora do Brasil.

Os itens 1 a 3 ganham um passo a passo no PR do servidor. O 5 vem antes da primeira coleta real.

## Pronto quando
1. Uma sessão jogada no link de participante aparece completa em **Coleta**, com o mesmo conteúdo
   dos arquivos baixados no navegador.
2. Uma fase aleatória do link de teste aparece só em **Testes**.
3. Internet desligada na fase 3 e religada na 5: o servidor termina com todas as fases, sem linha
   repetida.
4. Internet desligada até o fim: o aviso aparece, os arquivos são baixados, e reabrir o jogo com
   internet completa o envio.
5. Aba fechada na fase 4: a sessão aparece como incompleta, com as fases 1 a 3.
6. Senha errada ou desligada não mostra nada, e a senha de pesquisador não abre a parte do
   responsável.

## Fora desta entrega
- Configurações no servidor: continuam no `letscook-configuracoes`.
- Continuar uma sessão depois de recarregar a página.
- Gráficos, uma planilha única com todas as sessões e o registro de quem baixou o quê.
