# Modelo de dados

## Resultados no servidor
Sessões e pesquisadores: tabelas em [contracts/servidor.md](./contracts/servidor.md).

## Configurações
Arquivos no repositório `letscook-configuracoes`, um por versão, no formato de
[contracts/protocol.md](./contracts/protocol.md).

## Validação (na página ao criar, e no jogo ao ler)
- Tempo, velocidades, intervalo, máximo de pedidos e pontos: maiores que zero.
- Máximo de pedidos simultâneos até 5 (limite do painel a confirmar).
- Fases com ajudante = soma dos jogos por ajudante.
- Bônus de rapidez exige expiração ligada (o bônus é calculado sobre o tempo do pedido).
- Fim por pontuação: meta múltipla dos pontos por prato; aviso se bônus ou expiração ligados.
- Ajudante perfeito ou velocidade do ajudante exigem fase com ajudante.
