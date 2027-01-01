# Validação de ponta a ponta

Pré-requisitos: Unity 6000.6.6f1, Node.js, conta Cloudflare (só para publicar).
Comandos exatos entram quando `server/` existir.

1. **16:9**: abrir o build em 1920x1080, 1280x720 e uma janela estreita. Clicar nos cantos e no
   centro do grid. Esperado: mesmos valores (diferença até 2) e pointer só sobre o grid.
2. **Padrão**: sem `?config`, jogar uma fase. Esperado: 90 s, 1 pedido a cada 10 s, sem bônus,
   sem expiração.
3. **Configuração**: publicar fase 1 com 30 s e chef 6; abrir o link. Esperado: valores aplicados
   e `_config.json` com eles.
4. **Validação**: publicar meta 50 com prato de 20. Esperado: recusa com explicação.
5. **Servidor de resultados**: seguir "Pronto quando" em
   [contracts/servidor.md](./contracts/servidor.md).
6. **Configuração fora do ar**: abrir link com `?config` sem rede. Esperado: aviso, jogo não começa.
7. **Alface e painel**: ligar os dois, entregar saladas e sopas, conferir as contagens.
