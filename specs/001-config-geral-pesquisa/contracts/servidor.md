# Contrato: servidor de resultados (entrega 3)

Especificação de 01/01/2027. O servidor e a página estão em `server/`. No jogo, quem envia é
`TemplateData/results-upload.js`, na página, chamado por `Assets/Scripts/ResultsUpload.cs`.
Substitui o antigo `api.md`.

O jogo envia os resultados ao servidor no fim de cada fase. Cada pesquisador entra em uma página
com a senha dele e baixa tudo. Com a mesma senha, publica a configuração que montou, sem passar pelo
GitHub. O download no navegador do participante continua igual.

| Decidido pelo responsável | Proposto aqui |
|---|---|
| Todo pesquisador baixa os dados de todos | O jogo abre o questionário já com o código e a hora |
| Custo zero, na conta Cloudflare pessoal | Senha sorteada pela página, não inventada |
| Senha enviada por e-mail | Uma por pesquisador, mandada da caixa do responsável |
| Duas identificações: código, e dia com hora | Só liga sozinho quando as duas batem |
| Publicar a configuração por um botão, sem GitHub | Uma configuração publicada nunca muda |
| Dados fora do Brasil, porque não identificam ninguém | Servidor no leste da América do Norte |

## O que o jogo envia
Os mesmos dois arquivos de hoje, `_levels.csv` e `_config.json`, inteiros, a cada gravação: depois
do primeiro questionário, do treino e de cada fase, e no fim. São 13 envios em uma sessão de 10 fases.

```
PUT /api/sessoes/{sessionId}
{
  "levels": "level;nickname;...",
  "config": "{\n  \"sessionId\": \"...\", \"participantCode\": \"K7M4QX\", \"startedAt\": \"...\", ..."
}
```

- Os dois arquivos vão como **texto**, e o servidor guarda e devolve o texto como chegou. Assim, o que
  o pesquisador baixa é igual, letra por letra, ao arquivo baixado no navegador do participante.

- `sessionId` já existe no `_config.json` e identifica a sessão.
- O `_config.json` ganha três campos: `participantCode`, `startedAt` e `endedAt`. **O CSV não muda.**
- O servidor lê `test`, `complete`, `linkConfig`, `gameVersion` e a última fase de dentro do
  `config`. Nada é informado em dois lugares.
- No Editor do Unity o jogo não envia nada.

| Resposta | Quando | O que o jogo faz |
|---|---|---|
| 200 | Gravou, ou já tinha um envio igual ou mais novo | Marca como enviado |
| 400 | Arquivo que não é do jogo, ou `sessionId` diferente do endereço | Não repete; vale o download |
| 409 | O CSV não continua o que já está guardado, a sessão já terminou, ou o código, a hora de início ou o `test` são de outra sessão | Não repete; vale o download |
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

## Ligar o questionário ao jogo sem misturar pessoas
O questionário fica fora do jogo, no Google Forms, e é respondido depois da sessão. O jogo entrega
**duas identificações**, para uma cobrir a falha da outra:

| Identificação | Exemplo | Onde fica |
|---|---|---|
| **Código**, sorteado pelo jogo: 6 letras e números, sem os que se confundem (0 e O, 1 e I). Começa com letra e não tem vogal, para a planilha não ler `2E5678` como número nem `3MAR26` como data | `K7M4QX` | `participantCode` |
| **Dia e hora** do início e do fim, com segundos e fuso | `2027-02-03T14:05:09-03:00` | `startedAt` e `endedAt` |

As duas vão no `_config.json`, aparecem na lista da página, e o código e o início entram no nome dos
arquivos. `endedAt` fica `null` em uma sessão incompleta. O servidor também anota a hora dele, para o
caso de o relógio do participante estar errado.

### Ninguém digita nada (proposta)
No fim, a tela mostra o código e o botão **Abrir o questionário**. Ele abre o Google Forms com duas
perguntas já respondidas: o código e a hora de início. O Forms permite isso com um
[link pré-preenchido](https://support.google.com/docs/answer/2839588).

- O pesquisador cria o link no Forms, em **Preencher formulário**, escrevendo `CODIGO` e `INICIO`
  nas duas respostas, e o cola na configuração. O jogo troca as duas palavras pelos valores da sessão.
- O código também aparece antes do primeiro questionário do jogo, para copiar à mão se o botão falhar.
- O link fica no campo opcional `questionnaireUrl` da configuração ([`protocol.md`](protocol.md)). Sem
  ele, o fim mostra só o código.
- No "Sair" aparecem o aviso do envio e o código, sem o botão do questionário.

### Como ligar
| Ordem | O que bate | Resultado |
|---|---|---|
| 1 | Código e hora de início | Ligado |
| 2 | Só um dos dois | **Conferir** |
| 3 | Nenhum, mas uma única sessão terminou nos 30 minutos antes do envio do formulário | **Conferir** |
| 4 | Nenhum, e há várias sessões possíveis ou nenhuma | **Sem par** |

Só a linha 1 liga sozinha. **Conferir** mostra o par provável, e uma pessoa decide. Dois formulários
com o mesmo código também vão para **Conferir**.

A hora do envio, na linha 3, falha quando duas pessoas terminam quase juntas, quando alguém responde
mais tarde ou quando a sessão ficou incompleta. Por isso ela é o último recurso. No primeiro teste,
conferir se o fuso da planilha de respostas é o de Brasília.

A ligação é feita fora do servidor, com a planilha do Forms e o `sessoes.csv`, que vem no
**Baixar tudo** com código, início, fim e configuração de cada sessão.

### Para continuar anônimo
- Nem o jogo nem o questionário pedem nome ou e-mail, e a coleta de e-mails do Forms fica desligada.
  O servidor não grava o endereço IP.
- **O termo de consentimento tem o nome da pessoa, então o código não vai nele.** A data e a hora do
  termo também podem apontar para uma sessão. Ele fica guardado separado dos resultados, e os horários
  dos dois não são cruzados.
- Na coleta em laboratório, o mesmo código pode nomear as gravações dos outros equipamentos.
- Com o código, a pessoa pode pedir para apagar as respostas.

## Página dos pesquisadores
Fica no endereço do próprio servidor. Um campo de senha e, depois dele, a lista das sessões:
código, configuração, início, fim, última fase e se terminou.

- **Coleta** é a aba que abre. **Testes** é outra aba, com as sessões de `test: true`: as fases
  aleatórias, as sessões abertas pelo link de teste e as de um rascunho, que aparecem com a configuração
  `rascunho`. Nenhum download junta as duas.
- Filtro por configuração.
- **Baixar tudo** gera um `.zip` com os dois arquivos de cada sessão da aba e do filtro, mais o
  `sessoes.csv`. Cada arquivo se chama `<código>_<início>_levels.csv` ou `..._config.json`, com
  `teste_` ou `incompleta_` na frente, como hoje.
- Uma sessão incompleta aparece com a fase em que parou. Ela pode estar em andamento.

## Publicar uma configuração
Decidido pelo responsável em 01/01/2027: pedir aos pesquisadores que subam um arquivo no GitHub é
difícil demais. A página de configurações (`letscook-configuracoes`) ganha o botão **Publicar**:

1. O pesquisador monta a configuração, como hoje. A página confere todas as regras.
2. Clica em **Publicar** e digita a mesma senha que usa para baixar os resultados.
3. A página mostra o link do participante e o de teste, prontos para copiar.

- **Publicada, não muda e não é apagada.** Para corrigir, copia-se com um número novo. Assim ninguém
  troca sem querer o jogo de uma coleta em andamento. Publicar de novo o mesmo conteúdo não dá erro.
- Antes de publicar, **Testar antes de publicar** abre o jogo com o que está na tela, sem senha e sem
  passar pelo servidor ([`protocol.md`](protocol.md)).
- O nome continua `configuracao-<studyCode>-<configVersion>`, e o link do jogo continua igual.
- O servidor guarda o texto como chegou. Ele confere a senha, o nome e o tamanho. As regras dos
  valores ficam na página, antes de publicar, e no jogo, que confere tudo de novo ao abrir.
- A lista e o conteúdo são públicos, como hoje no GitHub: o jogo lê sem senha. Quem publicou fica
  anotado só no banco.

**Um lugar só.** O jogo e a página passam a ler as configurações do servidor. As que já estão no
GitHub são copiadas para ele antes da troca, com o mesmo nome, e os links já enviados continuam valendo.

**O porém:** se o servidor estiver fora, uma sessão nova não começa, e a tela do jogo avisa, como já
faz quando não consegue baixar. Hoje essa dependência é do GitHub. Uma sessão em andamento não para,
porque a configuração é baixada uma vez, no início.

## Senhas
- O responsável cria o pesquisador pelo nome. A página sorteia uma senha de 20 letras e números e a
  mostra **uma única vez**, para ele enviar do próprio e-mail junto com o endereço.
- O servidor guarda só o hash (SHA-256). Perdeu a senha: o responsável gera outra, e a antiga para
  de valer na hora. Saiu do projeto: desliga. Gerar outra senha para alguém desligado religa a pessoa.
- A senha fica só na memória da página. Recarregar pede de novo.
- O responsável entra com uma senha própria, de pelo menos 9 caracteres, guardada como segredo na
  Cloudflare (`SENHA_RESPONSAVEL`). Sem ela, ou com uma mais curta, ninguém entra como responsável.
  Só ele vê a parte de pesquisadores e o botão de apagar uma sessão.

- **Limite de tentativas:** 10 senhas erradas do mesmo endereço de internet em 10 minutos, e aquele
  endereço espera até completar os 10 minutos (429), mesmo com a senha certa. Vale para toda rota que
  pede senha, também a de publicar. Os envios do jogo não pedem senha e ficam de fora. Quem está em outra
  rede entra normalmente.

Por que 9 caracteres bastam: o responsável escolheu a senha dele em 01/01/2027, e quem a protege é o
limite. De um mesmo endereço cabem poucas tentativas por minuto, e de muitos endereços juntos o plano
grátis para em 100 mil requisições por dia. Uma senha curta mas comum continua sendo fraca.

Onde fica a contagem: na memória de um Durable Object, que atende uma chamada por vez, então a conta é
exata no mundo todo. Nada vai para o banco, porque o servidor não grava o endereço IP: 10 minutos depois
da última senha errada a contagem some. Publicar uma versão nova do servidor também zera. O limitador pronto da Cloudflare
(`ratelimits`) não serve aqui: conta por cidade, de forma aproximada, e não separa senha certa de errada.

Por que sorteada: uma senha inventada exige um hash lento de propósito, que não cabe nos 10 ms de
processamento do plano grátis. Com 20 caracteres sorteados, o hash rápido é seguro.

Por que o servidor não manda o e-mail: no plano grátis, a Cloudflare só envia para endereços
verificados na própria conta.

| Rota | Quem |
|---|---|
| `PUT /api/sessoes/{sessionId}` | jogo |
| `GET /api/sessoes` (lista) e `GET /api/sessoes/{sessionId}` (os dois arquivos) | pesquisador |
| `DELETE /api/sessoes/{sessionId}` | responsável |
| `GET /api/configuracoes` (nomes) e `GET /api/configuracoes/{nome}` (o arquivo) | todos |
| `POST /api/configuracoes` | pesquisador |
| `GET` e `POST /api/pesquisadores`, `POST /api/pesquisadores/{nome}/senha`, `DELETE /api/pesquisadores/{nome}` | responsável |

A senha vai no cabeçalho `Authorization`, nunca no endereço. Sem senha válida: 401.

## O que fica guardado
Três tabelas no D1:

- `sessoes`: `session_id` (chave), `participant_code`, `link_config`, `game_version`, `test`,
  `complete`, `last_level`, `started_at`, `ended_at`, `levels_csv`, `config_json`, `criada_em`,
  `atualizada_em`. As duas últimas são a hora do servidor.
- `pesquisadores`: `nome` (chave), `senha_hash`, `criada_em`, `desligada_em`.
- `configuracoes`: `nome` (chave), `conteudo`, `publicada_por`, `publicada_em`.

O código fica em `server/`, neste repositório, para o contrato e o jogo mudarem juntos. O
repositório é público: senhas, chaves e resultados nunca entram nele.

## Cabe no plano grátis?
Limites lidos nas páginas da Cloudflare em 01/01/2027:

| Limite grátis | Uma sessão usa | Cabem |
|---|---|---|
| 100 mil requisições por dia | menos de 30 | mais de 3 mil sessões por dia |
| 100 mil linhas gravadas por dia | menos de 20 | mais de 5 mil sessões por dia |
| 500 MB por banco | cerca de 30 KB | mais de 10 mil sessões |

- Os limites por dia são da **conta inteira**, divididos com os outros projetos que estiverem nela. Os
  500 MB são deste banco, dentro de 5 GB por conta. A folga acima supõe que os outros usam pouco.
- Cada pedido com senha também chama uma vez o contador de tentativas, que tem os próprios 100 mil por dia.
- Abrir a página não conta como requisição. **Baixar tudo** conta uma por sessão.
- Ao passar de um limite diário, o servidor devolve erro até as 21h de Brasília. Os envios ficam
  pendentes no jogo, como em uma queda de internet.
- A página do produto diz que não precisa de cartão para começar. Se o cadastro pedir, paramos ali.
- O banco guarda 7 dias de histórico para desfazer um erro. Por isso, uma sessão apagada só some
  de vez depois de 7 dias.

Fontes: [Workers](https://developers.cloudflare.com/workers/platform/limits/),
[D1](https://developers.cloudflare.com/d1/platform/limits/),
[preços do D1](https://developers.cloudflare.com/d1/platform/pricing/),
[cartão](https://www.cloudflare.com/products/workers/),
[limites de Durable Objects](https://developers.cloudflare.com/durable-objects/platform/pricing/),
[limitador pronto](https://developers.cloudflare.com/workers/runtime-apis/bindings/rate-limit/),
[região](https://developers.cloudflare.com/d1/configuration/data-location/),
[e-mail](https://developers.cloudflare.com/changelog/post/2026-11-24-email-sending-workers-free/).

## Riscos aceitos
- **Dados fora do Brasil.** O D1 não funciona na América do Sul. Aceito pelo responsável em
  01/01/2027, porque os dados não identificam ninguém.
- **Qualquer pessoa com o link do jogo pode enviar uma sessão**, porque o jogo é público. O servidor
  só aceita o formato do jogo, e o responsável apaga o que não for da coleta. Um ataque gastaria o
  limite do dia ou o espaço do banco, sem gerar cobrança.

## Só o responsável pode fazer
1. Dizer sim à criação do banco e do servidor na conta da Cloudflare.
2. Criar uma chave de acesso que só alcança o servidor `letscook` e salvá-la nos segredos do GitHub,
   para a publicação ser automática como a do jogo.
3. Definir a própria senha de responsável na Cloudflare.
4. Mandar a senha de cada pesquisador.
5. Criar o questionário no Google Forms, com as perguntas do código e da hora de início.

O passo a passo dos itens 2 e 3 está em `server/README.md`.

## Pronto quando
1. Uma sessão jogada no link de participante aparece completa em **Coleta**, com o mesmo conteúdo
   dos arquivos baixados no navegador.
2. Uma sessão do link de teste ou de um rascunho, e qualquer fase aleatória, aparecem só em **Testes**.
3. Internet desligada na fase 3 e religada na 5: o servidor termina com todas as fases, sem linha
   repetida.
4. Internet desligada até o fim: o aviso aparece, os arquivos são baixados, e reabrir o jogo com
   internet completa o envio.
5. Aba fechada na fase 4: a sessão aparece como incompleta, com as fases 1 a 3.
6. Senha errada ou desligada não mostra nada, e a senha de pesquisador não abre a parte do
   responsável.
7. O botão do fim abre o questionário com o código e a hora certos, e os dois batem com o
   `sessoes.csv`.
8. Um formulário com o código apagado e outro com o código trocado caem em **Conferir**, e nenhum é
   ligado sozinho.

9. Uma configuração publicada pelo botão abre no jogo pelos dois links, sem ninguém mexer no GitHub.
10. Tentar publicar outro conteúdo com um nome já usado é recusado, e o link continua abrindo o mesmo jogo.
11. O link da `configuracao-exemplo-1`, publicada pelo GitHub, continua funcionando.

## Fora desta entrega
- Esconder da lista as configurações antigas.
- Continuar uma sessão depois de recarregar a página.
- Gráficos, uma planilha única com todas as sessões e o registro de quem baixou o quê.
