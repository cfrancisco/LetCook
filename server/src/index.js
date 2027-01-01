// Results server of Let's Cook. Contract: specs/001-config-geral-pesquisa/contracts/servidor.md
import { createResearcher, disableResearcher, identify, listResearchers, ownerPasswordReady, readName, renewPassword }
  from "./researchers.js";
import { deleteSession, getSession, listSessions, saveSession } from "./sessions.js";
import { InvalidUpload, MAX_BYTES, readUpload } from "./upload.js";

// [method, path, who may call it, handler]. "jogo" is anyone: the game is public.
const ROUTES = [
  ["PUT", /^\/api\/sessoes\/([^/]+)$/, "jogo", putSession],
  ["GET", /^\/api\/sessoes$/, "pesquisador", getSessions],
  ["GET", /^\/api\/sessoes\/([^/]+)$/, "pesquisador", getOneSession],
  ["DELETE", /^\/api\/sessoes\/([^/]+)$/, "responsavel", removeSession],
  ["GET", /^\/api\/pesquisadores$/, "responsavel", getResearchers],
  ["POST", /^\/api\/pesquisadores$/, "responsavel", postResearcher],
  ["POST", /^\/api\/pesquisadores\/([^/]+)\/senha$/, "responsavel", postPassword],
  ["DELETE", /^\/api\/pesquisadores\/([^/]+)$/, "responsavel", removeResearcher],
];

export default {
  async fetch(request, env) {
    const response = await answer(request, env);
    response.headers.set("Cache-Control", "no-store");
    response.headers.set("X-Content-Type-Options", "nosniff");
    return response;
  },
};

async function answer(request, env) {
  const path = new URL(request.url).pathname;
  const routes = ROUTES.filter(([, pattern]) => pattern.test(path));
  const forGame = routes.some(([, , who]) => who === "jogo");

  // The game is on another site, so the browser asks before sending.
  if (request.method === "OPTIONS" && forGame) return withCors(new Response(null, { status: 204 }), env);

  const route = routes.find(([method]) => method === request.method);
  if (!route) return routes.length ? error(405, "Método não aceito.") : error(404, "Endereço não encontrado.");
  const [, pattern, who, handler] = route;

  let response;
  try {
    response = await run(request, env, who, handler, pattern.exec(path)[1]);
  } catch (failure) {
    // Anything unexpected, such as the daily limit of the database: the game tries again later.
    console.error(failure);
    response = error(503, "O servidor não conseguiu responder agora. Tente de novo mais tarde.");
  }
  return who === "jogo" ? withCors(response, env) : response;
}

async function run(request, env, who, handler, rawParameter) {
  let user = null;
  if (who !== "jogo") {
    user = await identify(request, env);
    if (!user) return error(401, "Senha não reconhecida.", { ownerPasswordReady: ownerPasswordReady(env) });
    if (who === "responsavel" && user.role !== "responsavel") return error(403, "Só o responsável pode fazer isso.");
  }
  let parameter;
  try {
    parameter = rawParameter && decodeURIComponent(rawParameter);
  } catch {
    return error(400, "Endereço inválido.");
  }
  return handler({ request, env, db: env.DB, user, parameter });
}

async function putSession({ request, db, parameter }) {
  const tooBig = () => error(413, "O envio passa de 1 MB.");
  if (Number(request.headers.get("Content-Length")) > MAX_BYTES) return tooBig();
  const bytes = await request.arrayBuffer();
  if (bytes.byteLength > MAX_BYTES) return tooBig();

  let upload;
  try {
    upload = readUpload(parameter, JSON.parse(new TextDecoder().decode(bytes)));
  } catch (problem) {
    if (problem instanceof InvalidUpload) return error(400, problem.message);
    if (problem instanceof SyntaxError) return error(400, "Não é um arquivo do jogo: envio.");
    throw problem;
  }
  if (await saveSession(db, upload)) return Response.json({ ok: true });
  return error(409, "O envio não continua o que já está guardado.");
}

async function getSessions({ db, user }) {
  return Response.json({ user, sessions: await listSessions(db) });
}

async function getOneSession({ db, parameter }) {
  const session = await getSession(db, parameter);
  return session ? Response.json(session) : error(404, "Sessão não encontrada.");
}

async function removeSession({ db, parameter }) {
  return await deleteSession(db, parameter) ? done() : error(404, "Sessão não encontrada.");
}

async function getResearchers({ db }) {
  return Response.json({ researchers: await listResearchers(db) });
}

async function postResearcher({ request, db }) {
  const name = readName((await request.json().catch(() => null))?.nome);
  if (!name) return error(400, "Escreva um nome de até 60 letras.");
  const senha = await createResearcher(db, name);
  return senha ? Response.json({ nome: name, senha }, { status: 201 }) : error(409, "Já existe alguém com esse nome.");
}

async function postPassword({ db, parameter }) {
  const senha = await renewPassword(db, parameter);
  return senha ? Response.json({ nome: parameter, senha }) : error(404, "Pesquisador não encontrado.");
}

async function removeResearcher({ db, parameter }) {
  return await disableResearcher(db, parameter) ? done() : error(404, "Pesquisador não encontrado.");
}

const done = () => new Response(null, { status: 204 });

const error = (status, message, details) => Response.json({ erro: message, ...details }, { status });

function withCors(response, env) {
  response.headers.set("Access-Control-Allow-Origin", env.GAME_ORIGIN);
  response.headers.set("Access-Control-Allow-Methods", "PUT");
  response.headers.set("Access-Control-Allow-Headers", "Content-Type");
  response.headers.set("Access-Control-Max-Age", "86400");
  return response;
}
