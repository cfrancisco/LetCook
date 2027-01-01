# Servidor de resultados do Let's Cook

Recebe do jogo os resultados de cada fase, mostra aos pesquisadores uma página para baixar tudo e
guarda as configurações que eles publicam.
O contrato, com as decisões e os motivos, está em
[`contracts/servidor.md`](../specs/001-config-geral-pesquisa/contracts/servidor.md).

Roda na Cloudflare, no plano grátis: um Worker e um banco D1, os dois chamados `letscook`.

**Este repositório é público.** Senhas, chaves e resultados nunca entram aqui.

| Pasta | O que é |
|---|---|
| `src/` | O servidor: `index.js` tem as rotas, `upload.js` confere o que o jogo manda, `sessions.js` grava sem duplicar, `configs.js` guarda as configurações, `researchers.js` cuida das senhas e `guard.js` limita as tentativas erradas |
| `site/` | A página dos pesquisadores, com o visual da página de configurações |
| `migrations/` | As tabelas do banco |
| `tests/` | `npm test` roda o servidor de verdade no computador, com um banco vazio |

## Passo a passo do responsável
Uma vez só. O banco e um servidor vazio já existem na conta, os dois com o nome `letscook`.

### 1. A sua senha
1. No painel da Cloudflare, abra **Workers & Pages** e clique em **letscook**.
2. Abra **Settings** e, em **Variables and Secrets**, clique em **Add**.
3. Em **Type**, escolha **Secret**. Em **Variable name**, escreva `SENHA_RESPONSAVEL`.
4. Em **Value**, ponha uma senha nova com 9 caracteres ou mais. Prefira uma sorteada pelo seu
   gerenciador de senhas, e guarde lá: a Cloudflare não mostra de novo.
5. Clique em **Deploy**.

### 2. A chave que publica sozinha
1. No painel da Cloudflare, abra **Manage Account > Account API Tokens** e clique em **Create Token**.
2. Dê o nome `letscook-github`. Em alcance, escolha **Specified Workers** e marque só o **letscook**.
   Em função, escolha **Editor**. Assim a chave não alcança os outros projetos da conta nem os bancos.
3. Crie e copie a chave. Ela só aparece uma vez.
4. No GitHub, neste repositório, abra **Settings > Secrets and variables > Actions** e clique em
   **New repository secret**. Em **Name**, escreva `CLOUDFLARE_API_TOKEN`. Em **Secret**, cole a chave.
5. Ainda no GitHub, abra **Actions > Servidor de resultados** e clique em **Run workflow**. Isso
   publica pela primeira vez.

Enquanto a chave não existir, nada é publicado: o GitHub só roda os testes. Depois dela, cada mudança
em `server/` que entra na `master` vai ao ar sozinha, se os testes passarem.

Não mande a senha nem a chave por mensagem, para ninguém.

## No seu computador
```sh
npm ci
npm test
echo 'SENHA_RESPONSAVEL=qualquer-uma-com-9-letras' > .dev.vars
npm run dev
```

## Mudar as tabelas
Crie um arquivo novo em `migrations/`, sem editar os que já existem. A chave do GitHub não alcança o
banco de propósito, então a mudança é aplicada à mão, antes de o código novo entrar na `master`:
`npx wrangler d1 migrations apply letscook --remote`.
