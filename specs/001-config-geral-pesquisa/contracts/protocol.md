# Contrato: configuração resolvida (schemaVersion 1)

```json
{
  "schemaVersion": 1,
  "studyCode": "padrao",
  "configVersion": 0,
  "gamesPerAssistant": { "Ana": 2, "Breno": 2, "Carlos": 2, "Danilo": 2, "Eva": 2 },
  "assistants": {
    "Ana": { "speed": 4, "sleepChance": 0.1, "chopSeconds": 3, "helpFace": "Happy" },
    "Breno": { "speed": 1, "sleepChance": 0.6, "chopSeconds": 3, "helpFace": "Angry" },
    "Carlos": { "speed": 2, "sleepChance": 0.2, "chopSeconds": 3, "helpFace": "Confused" },
    "Danilo": { "speed": 3, "sleepChance": 0.3, "chopSeconds": 3, "helpFace": "Happy" },
    "Eva": { "speed": 1, "sleepChance": 0.6, "chopSeconds": 3, "helpFace": "Angry" }
  },
  "lastDeliveriesPanel": { "enabled": false, "size": 30 },
  "training": { "...": "mesmos campos de uma fase, sem index; end.seconds = 120" },
  "phases": [
    {
      "index": 1,
      "hasAssistant": true,
      "end": { "type": "time", "seconds": 90 },
      "chefSpeed": 4,
      "assistantSpeed": null,
      "perfectAssistant": false,
      "openPassage": false,
      "chefDelivery": false,
      "orders": { "intervalSeconds": 10, "maxConcurrent": 3 },
      "expiration": { "enabled": false, "seconds": 120, "penalty": 10 },
      "pointsPerPlate": 20,
      "speedBonus": false,
      "lettuce": false
    }
  ]
}
```

- `end.type`: `time` (com `seconds`) ou `score` (com `targetScore`). Só um.
- `hasAssistant`: com `false`, a fase não tem ajudante: a tela de escolha não aparece, ninguém gasta
  jogo, o chef corta na tábua e entrega. Exige `openPassage: true`, `assistantSpeed: null` e
  `perfectAssistant: false`. Vale
  também para o treino.
- `chefDelivery`: com `true`, há um segundo balcão de entrega do lado do chef, na parede da esquerda,
  no lugar de dois balcões comuns. Ele é igual ao do lado do ajudante, que continua lá, e vale o
  mesmo. Combina com qualquer outra opção da fase. É o único campo que pode faltar: sem ele, `false`,
  e os arquivos feitos antes dele continuam valendo.
- `openPassage`: com `true`, saem os 2 balcões roxos mais à esquerda e o chef passa para o outro
  lado. Opcional nas fases com ajudante. O ajudante continua no lado dele.
- `gamesPerAssistant`: quantas fases cada ajudante joga. A soma é o número de fases com ajudante.
- `assistants`: valores de cada ajudante, iguais na sessão toda (partes 3 e 4 da lista).
  - `speed`: velocidade de caminhada.
  - `sleepChance`: chance de dormir a cada pedido, de 0 a 1, com até duas casas.
  - `chopSeconds`: duração da barra de corte. Depois dela o ajudante ainda espera 1 s fixo antes
    de pegar o alimento (eram 2 s até 1º de janeiro de 2027).
  - `helpFace`: rosto quando atende (`Happy`, `Confused` ou `Angry`).
- Ajudantes novos: qualquer outro nome em `assistants` é um ajudante a mais, com os mesmos campos e
  `outfit`, e com o seu lugar em `gamesPerAssistant`. Os cinco do jogo continuam obrigatórios (com 0
  jogos, não podem ser escolhidos). São até 10 ao todo.
  - Nome: de 1 a 12 letras, com espaço ou hífen só no meio, sem repetir outro.
  - `outfit`: cores do chapéu (`hat`) e da roupa (`clothes`), como `"#7B3FE4"`. A página sorteia uma
    vez, quando o pesquisador adiciona o ajudante, e o arquivo guarda: todo participante vê o mesmo.
    Só os ajudantes novos têm esse campo.

```json
"gamesPerAssistant": { "Ana": 2, "...": 2, "Fábio": 1 },
"assistants": {
  "Ana": { "...": "os cinco do jogo, sem outfit" },
  "Fábio": { "speed": 3, "sleepChance": 0.2, "chopSeconds": 2, "helpFace": "Happy",
             "outfit": { "hat": "#7B3FE4", "clothes": "#F2F2F2" } }
}
```
- `assistantSpeed: null`: cada ajudante usa a própria velocidade (`assistants`). Um número vale
  para qualquer ajudante naquela fase.
- `perfectAssistant`: com `true`, quem for escolhido nunca dorme naquela fase e anda na velocidade 4,
  ou em `assistantSpeed` se houver um número. O participante continua escolhendo, e o ajudante só age
  quando recebe um pedido. O tempo de corte, o rosto e o nome são os do próprio ajudante, e nada na
  tela diz que ele é perfeito. Vale também para o treino.
- `expiration.seconds`: tempo fixo, o mesmo para todo pedido e depois de cada expiração.
- `expiration.penalty`: pontos perdidos a cada expiração (número positivo).
- `lettuce`: a alface nesta fase (o treino tem o seu). Ligada, exige `lettucePoints`, os pontos do
  prato de alface; desligada, esse campo não pode aparecer. Por isso os arquivos antigos continuam
  valendo. Com ela:
  - a caixa de alface ocupa o balcão à direita da panela vermelha, e a alface já sai cortada;
  - o prato leva 2 alfaces, sem panela, e não mistura com sopa;
  - o pedido de alface tem a mesma chance dos outros (1 em 3);
  - o ajudante não prepara alface. Ele entrega o prato quando recebe o pedido, como as sopas.
- O padrão tem 10 fases como a do exemplo.
- `lastDeliveriesPanel`: com `enabled`, a tela mostra, no canto superior direito, quantas das últimas
  `size` entregas foram de cada prato, só com o símbolo e o número. Vale para a sessão toda: conta
  desde o treino, não zera entre as fases, e zera quando começa outro participante. Com menos de
  `size` entregas, conta as que existem.
- `questionnaireUrl`, opcional: o link pré-preenchido do Google Forms, com `CODIGO` e `INICIO` nas duas
  respostas. No fim, o jogo mostra o botão "Abrir o questionário" e troca as duas palavras pelo código e
  pela hora de início da sessão ([`servidor.md`](servidor.md)). Sem o campo, não há botão.
- `schemaVersion` desconhecida: o jogo avisa e não começa.

## Onde fica e quando é lido
O jogo lê a configuração uma vez, ao abrir, e usa até o fim da sessão. O link do jogo diz qual:

| Link | Configuração usada |
|---|---|
| `.../LetCook/` | O arquivo embutido, `Assets/Resources/protocol-default.json`. Mudou o arquivo, precisa gerar um build novo. |
| `.../LetCook/?config=configuracao-adriana-1` | O arquivo com esse nome no servidor, publicado pela [página de configurações](https://cfrancisco.github.io/letscook-configuracoes/) ([`servidor.md`](servidor.md)). Não precisa de build novo. |
| `.../LetCook/?config=configuracao-adriana-1&teste=1` | A mesma. Este é o link de teste: a tela inicial mostra o botão "Iniciar fase aleatória", que o link do participante não tem, e a sessão inteira é gravada como teste. Sem `config`, `?teste=1` faz o mesmo com o padrão do jogo. |
| `.../LetCook/?config=rascunho` | O que o pesquisador está editando na página de configurações, antes de publicar. |

- **Rascunho.** O botão **Testar antes de publicar** guarda o que está na tela no `localStorage`, na chave
  `letscook-rascunho`, como `{ "savedAt": "<dia e hora em ISO 8601>", "text": "<o arquivo>" }`, e abre esse
  link. A página e o jogo ficam no mesmo endereço (`cfrancisco.github.io`), então o jogo lê a mesma chave.
  - Só funciona no navegador de quem está editando. Em outro, ou sem rascunho, o jogo avisa e não começa.
  - Vale sempre o último clique no botão. O rascunho não vence: a tela inicial mostra o nome, o dia e a
    hora em que ele foi guardado. Recarregar o jogo abre o mesmo.
  - A sessão inteira é gravada como teste (veja o registro, abaixo), e a tela inicial tem o botão
    "Iniciar fase aleatória".
  - `rascunho` nunca é o nome de uma publicada, porque todas começam com `configuracao-`.
- A tela inicial mostra o nome da configuração do link. O participante também vê esse nome.
- Antes, o jogo só lia o arquivo embutido.
- A página do jogo baixa a configuração do link antes de abrir o jogo. Se o nome está errado, o
  arquivo não existe ou a internet falha, ela avisa, oferece tentar de novo e o jogo não começa.
  O padrão nunca entra no lugar.
- O nome é formado por `studyCode` e `configVersion`: `configuracao-<studyCode>-<configVersion>`,
  com letras minúsculas sem acento, números e hífen.
- O endereço das configurações fica em `Assets/WebGLTemplates/LetsCook16x9/TemplateData/config-link.js`.

## Validação
O jogo não corrige nem completa nada. Com qualquer problema, mostra a lista e não começa:
- campo faltando, desconhecido ou repetido;
- tempo, velocidades, `chopSeconds`, intervalo ou pontos que não sejam maiores que zero;
- `sleepChance` fora de 0 a 1; `maxConcurrent` fora de 1 a 5;
- soma de `gamesPerAssistant` diferente do número de fases com ajudante;
- fase sem ajudante com `openPassage: false`, `assistantSpeed` ou `perfectAssistant: true`;
- treino com ajudante quando nenhuma fase tem (ninguém poderia ser escolhido);
- mais de 10 ajudantes, nome de ajudante inválido ou repetido, ou cor que não seja `#RRGGBB`;
- `index` fora de ordem (1, 2, 3...);
- `speedBonus` ligado com `expiration` desligada;
- `targetScore` que não é múltiplo de `pointsPerPlate`, ou junto com `seconds`;
- `questionnaireUrl` que não começa com `https://docs.google.com/forms/`, ou sem `CODIGO` e `INICIO` como
  respostas;
- `lettuce` ligada sem `lettucePoints` maior que zero, ou `lettucePoints` com ela desligada.

Permitido, com aviso no console: fase por pontuação com bônus ou expiração ligados, ou com
alface que vale outra quantidade de pontos; expiração que
não cabe no tempo da fase.

## Registro da sessão (config.json)
Gravado como `<data e hora>_config.json`, ao lado de `_levels.csv`, e reescrito a cada fase. É a
configuração acima, mais `sessionId`, `participantCode` (o código que o participante vê), `startedAt` e
`endedAt` (dia e hora com segundos e fuso; `endedAt` é `null` se a sessão parou antes), `gameVersion`, `linkConfig` (o nome que veio no link, ou
`null` se foi a embutida), `test` (`true` na fase aleatória e em toda sessão aberta pelo link de teste ou por um rascunho), `complete` (`false` se a
sessão parou antes do fim) e, em `played[]`, uma entrada por fase jogada:
- `level`: o mesmo número do CSV (0 é o treino);
- os campos da fase, como na configuração;
- `assistant`: o ajudante escolhido e os valores efetivos dele naquela fase (`name`, `speed`,
  `sleepChance`, `chopSeconds`, `helpFace`), ou `null` na fase sem ajudante;
- `deliveries`: os pratos entregues na fase, na ordem. Cada um tem `dish` (`Tomato`, `Onion` ou
  `Lettuce`) e `by`, quem colocou no balcão de entrega: `chef` ou `assistant`. Por exemplo,
  `[{ "dish": "Tomato", "by": "assistant" }, { "dish": "Lettuce", "by": "chef" }]`. A quantidade é a
  mesma de `numberOfDelivery` no CSV: um prato que não atende a nenhum pedido não entra. Sessões
  gravadas antes desta versão não têm o campo.

No CSV, a fase sem ajudante fica com as colunas do ajudante vazias e sem linhas de pedido a ele. A
pergunta "trocar de ajudante" não aparece e a coluna `Vontade_TrocarAjudante` recebe `NA`.

A coluna `personality` dos cinco do jogo é fixa: `Good` para Ana e Danilo, `Neutral` para Carlos e
`Bad` para Breno e Eva. A de um ajudante novo sai desta conta, a mesma da coluna "Perfil" da página:

    speed x (1 - sleepChance) + rosto        (Happy +1, Confused 0, Angry -1)

A partir de 2,35 é `Good` (facilitador), até 0,5 é `Bad` (detrator) e entre os dois é `Neutral`. Por
exemplo, 3 x (1 - 0,2) + 0 = 2,4, que é `Good`. Valem os valores próprios do ajudante, e não a
velocidade ou o sono que uma fase troca: o rótulo é o mesmo na sessão toda. Os números da conta ficam
em `assistants`, no `config.json`, e dá para recalcular depois.

Os dois arquivos começam com `teste_` quando `test` é `true`. Os de uma sessão interrompida pelo botão
"Sair" são baixados com `incompleta_` no começo do nome.
