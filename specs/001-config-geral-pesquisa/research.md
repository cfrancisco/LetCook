# Pesquisa (Fase 0)

## Hospedagem
- **Decisão**: o jogo continua no GitHub Pages. API e página dos pesquisadores em um Cloudflare
  Worker, com banco D1. Atualização de 01/01/2027:
  cada pesquisador entra com uma senha própria, sem o Cloudflare Access (ver
  [servidor.md](./contracts/servidor.md)).
- **Motivo**: o build tem 85 MB e o limite por arquivo estático do Workers é 25 MiB.
- **Limites do plano grátis** (páginas oficiais, 27/12/2026): 100 mil requisições/dia, 10 ms de
  CPU por requisição; D1 com 5 milhões de linhas lidas e 100 mil escritas por dia, 5 GB no total.
  Arquivos estáticos não contam.
  Ao estourar o limite diário, o D1 devolve erro até 00:00 UTC.
  Fontes: developers.cloudflare.com/workers/platform/{pricing,limits}, /d1/platform/pricing.
- **Alternativas**: Firebase e Supabase atendem, mas não foram comparados a fundo; servidor
  próprio foi descartado pela manutenção.
- **Verificado em 01/01/2027**: cada banco do D1 grátis vai até 500 MB, e o D1 não funciona na
  América do Sul. O responsável aceitou os dados fora do Brasil, porque não identificam ninguém.

## Configuração resolvida no servidor
- **Decisão**: o pesquisador edita "geral + exceções por fase"; o servidor grava também a versão
  expandida, com todos os valores de cada fase. O jogo lê só a expandida.
- **Motivo**: a mistura fica em um lugar só, testável; o registro da sessão é o próprio objeto.
- Versões publicadas são imutáveis.

## Envio de resultados
- **Decisão**: depois de cada escrita, o jogo envia o arquivo inteiro (PUT idempotente). Envios
  pendentes são repetidos, inclusive ao reabrir o jogo. O download no navegador continua.
- **Motivo**: reenviar não duplica linhas e não depende de ordem.

## 16:9 e emojigrid
- Achado: o build em LetCook/dist/web usa um canvas fixo de 960x600 (16:10), e o grid aceita cliques em um
  retângulo fixo em pixels (x 500 a 1050, y 175 a 725), calculando o valor com x 500 a 1050 e
  y 180 a 720. É a causa provável dos três defeitos relatados.
- **Decisão**: modelo de página próprio que centraliza um canvas 16:9 com faixas; área clicável e
  valor calculados no retângulo visível do grid, normalizados de -50 a +50; cursor pointer
  definido pela página quando o mouse está sobre o grid.
- **Em aberto**: a resolução da janela do Unity na coleta antiga não é conhecida, e os valores
  gravados não permitem deduzi-la, porque o retângulo fixo já os limita à faixa.
- **Dados antigos** (agregado de 20 arquivos, 179 pares nível/resposta, inclui testes de 10/2026):
  X = -141 e Y = -83 correspondem a nenhum clique (posição 0,0). Excluir da análise.
- **Decisão**: sem clique no grid, a versão nova não permite enviar a resposta.

## Outros achados no código
- Expiração: o tempo inicial acumula a cada reaproveitamento (`Order.Setup`).
- Prato não aceita ingrediente solto (`Plate`); só a alface passou a ser aceita.
- `LevelManager` tem lista fixa de 12 posições; precisa virar lista vinda da configuração.
- Parâmetros de assistente são assets: não alterar em execução; calcular o valor efetivo.
- O Undercooked original tem o ícone e a figura da caixa de alface, mas nunca teve o modelo 3D. O do
  jogo foi feito por `scripts/alface/gerar_modelo.py`, que diz como trocar por outro.
