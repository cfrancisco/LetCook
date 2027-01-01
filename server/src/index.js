// Results server of Let's Cook. Contract: specs/001-config-geral-pesquisa/contracts/servidor.md
import { getConfig, listConfigs, nameOf, publishConfig } from "./configs.js";
import { createResearcher, disableResearcher, identify, listResearchers, ownerPasswordReady, readName, renewPassword }
  from "./researchers.js";
import { deleteSession, getSession, listSessions, saveSession } from "./sessions.js";
import { InvalidUpload, MAX_BYTES, readUpload } from "./upload.js";

// The game and the configuration page are on another site, GitHub Pages. Only their routes answer it.
const FROM_PAGES = true;

// [method, path, who may call it, handler, FROM_PAGES]. "todos" needs no password: the game is public.
const ROUTES = [
  ["PUT", /^\/api\/sessoes\/([^/]+)$/, "todos", putSession, FROM_PAGES],
  ["GET", /^\/api\/sessoes$/, "pesquisador", getSessions],
  ["GET", /^\/api\/sessoes\/([^/]+)$/, "pesquisador", getOneSession],
  ["DELETE", /^\/api\/sessoes\/([^/]+)$/, "responsavel", removeSession],
  ["GET", /^\/api\/configuracoes$/, "todos", getConfigs, FROM_PAGES],
  ["GET", /^\/api\/configuracoes\/([^/]+)$/, "todos", getOneConfig, FROM_PAGES],
  ["POST", /^\/api\/configuracoes$/, "pesquisador", postConfig, FROM_PAGES],
  ["GET", /^\/api\/pesquisadores$/, "responsavel", getResearchers],
  ["POST", /^\/api\/pesquisadores$/, "responsavel", postResearcher],
  ["POST", /^\/api\/pesquisadores\/([^/]+)\/senha$/, "responsavel", postPassword],
  ["DELETE", /^\/api\/pesquisadores\/([^/]+)$/, "responsavel", removeResearcher],
];

export { PasswordGuard } from "./guard.js";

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

  // The browser asks before sending something to another site.
  const allowed = routes.filter(([, , , , fromPages]) => fromPages).map(([method]) => method);
  if (request.method === "OPTIONS" && allowed.length) return withCors(new Response(null, { status: 204 }), env, allowed);

  const route = routes.find(([method]) => method === request.method);
  if (!route) return routes.length ? error(405, "Método não aceito.") : error(404, "Endereço não encontrado.");
  const [, pattern, who, handler, fromPages] = route;

  let response;
  try {
    response = await run(request, env, who, handler, pattern.exec(path)[1]);
  } catch (failure) {
    // Anything unexpected, such as the daily limit of the database: the game tries again later.
    console.error(failure);
    response = error(503, "O servidor não conseguiu responder agora. Tente de novo mais tarde.");
  }
  return fromPages ? withCors(response, env, allowed) : response;
}

async function run(request, env, who, handler, rawParameter) {
  let user = null;
  if (who !== "todos") {
    const identified = await identify(request, env);
    if (identified.wait) return tooManyPasswords(identified.wait);
    user = identified.user;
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
  const text = await readText(request);
  if (text === null) return tooBig();

  let upload;
  try {
    upload = readUpload(parameter, JSON.parse(text));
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

async function getConfigs({ db }) {
  return Response.json({ configs: await listConfigs(db) });
}

async function getOneConfig({ db, parameter }) {
  const text = await getConfig(db, parameter);
  if (text === null) return error(404, "Configuração não encontrada.");
  return new Response(text, { headers: { "Content-Type": "application/json; charset=utf-8" } });
}

async function postConfig({ request, db, user }) {
  const text = await readText(request);
  if (text === null) return tooBig();
  const name = nameOf(text);
  if (!name) return error(400, "Isto não é uma configuração do jogo.");
  const author = user.role === "responsavel" ? "Responsável" : user.name;
  if (await publishConfig(db, name, text, author)) return Response.json({ name }, { status: 201 });
  return error(409, "Já existe outra " + name + ". Uma configuração publicada não muda: use outro número.");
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

/** The body as text, or null when it is over the limit. */
async function readText(request) {
  if (Number(request.headers.get("Content-Length")) > MAX_BYTES) return null;
  const bytes = await request.arrayBuffer();
  return bytes.byteLength > MAX_BYTES ? null : new TextDecoder().decode(bytes);
}

function tooManyPasswords(seconds) {
  const minutes = Math.ceil(seconds / 60);
  const response = error(429, "Muitas senhas erradas nesta rede. Espere " + minutes +
    (minutes === 1 ? " minuto" : " minutos") + " e tente de novo.");
  response.headers.set("Retry-After", String(seconds));
  return response;
}

const tooBig = () => error(413, "O envio passa de 1 MB.");

const done = () => new Response(null, { status: 204 });

const error = (status, message, details) => Response.json({ erro: message, ...details }, { status });

function withCors(response, env, methods) {
  response.headers.set("Access-Control-Allow-Origin", env.PAGES_ORIGIN);
  response.headers.set("Access-Control-Allow-Methods", methods.join(", "));
  response.headers.set("Access-Control-Allow-Headers", "Authorization, Content-Type");
  response.headers.set("Access-Control-Max-Age", "86400");
  return response;
}
