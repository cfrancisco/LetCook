// Who may read the results. The passwords are drawn here, never invented by a person: that is what
// makes a fast hash safe. Only the hash is stored.

const PASSWORD_LETTERS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // 32, without 0, O, 1 and I
const PASSWORD_LENGTH = 20;
const MIN_OWNER_PASSWORD = 16;

export const ownerPasswordReady = (env) => (env.SENHA_RESPONSAVEL ?? "").length >= MIN_OWNER_PASSWORD;

/** { role: "responsavel" }, { role: "pesquisador", name } or null. */
export async function identify(request, env) {
  const password = readPassword(request);
  if (!password) return null;
  if (ownerPasswordReady(env) && await equal(password, env.SENHA_RESPONSAVEL)) return { role: "responsavel" };

  const row = await env.DB.prepare("SELECT nome FROM pesquisadores WHERE senha_hash = ? AND desligada_em IS NULL")
    .bind(await hash(normalize(password))).first();
  return row && { role: "pesquisador", name: row.nome };
}

export async function listResearchers(db) {
  const { results } = await db.prepare(
    "SELECT nome, criada_em AS createdAt, desligada_em AS disabledAt FROM pesquisadores ORDER BY nome",
  ).all();
  return results;
}

/** The password of a new researcher, or null when the name is taken. */
export async function createResearcher(db, name, now = new Date().toISOString()) {
  const password = drawPassword();
  const { meta } = await db.prepare(
    "INSERT INTO pesquisadores (nome, senha_hash, criada_em) VALUES (?, ?, ?) ON CONFLICT DO NOTHING",
  ).bind(name, await hash(normalize(password)), now).run();
  return meta.changes > 0 ? password : null;
}

/** Another password, which also turns a disabled researcher back on. Null when there is no such name. */
export async function renewPassword(db, name) {
  const password = drawPassword();
  const { meta } = await db.prepare("UPDATE pesquisadores SET senha_hash = ?, desligada_em = NULL WHERE nome = ?")
    .bind(await hash(normalize(password)), name).run();
  return meta.changes > 0 ? password : null;
}

export async function disableResearcher(db, name, now = new Date().toISOString()) {
  const { meta } = await db.prepare(
    "UPDATE pesquisadores SET desligada_em = coalesce(desligada_em, ?) WHERE nome = ?",
  ).bind(now, name).run();
  return meta.changes > 0;
}

/** The name as it is stored, or null when it isn't one. */
export function readName(value) {
  if (typeof value !== "string") return null;
  const name = value.normalize("NFC").trim().replace(/\s+/g, " ");
  return /^[\p{L}\p{N}][\p{L}\p{N} .'-]{0,59}$/u.test(name) ? name : null;
}

/** 20 characters in groups of 5, which are easier to read: ABCDE-FGHJK-LMNPQ-RSTUV. */
export function drawPassword() {
  const bytes = crypto.getRandomValues(new Uint8Array(PASSWORD_LENGTH));
  // 256 is a multiple of 32, so every letter has the same chance.
  const letters = Array.from(bytes, (byte) => PASSWORD_LETTERS[byte % PASSWORD_LETTERS.length]).join("");
  return letters.match(/.{5}/g).join("-");
}

// The page encodes the password because a header only carries plain letters.
function readPassword(request) {
  const [, encoded] = /^Bearer (\S{1,600})$/.exec(request.headers.get("Authorization") ?? "") ?? [];
  try {
    return encoded ? decodeURIComponent(encoded) : null;
  } catch {
    return null;
  }
}

// Spaces, hyphens and small letters don't matter in a password copied from an e-mail.
const normalize = (password) => password.replace(/[\s-]/g, "").toUpperCase();

const digest = (text) => crypto.subtle.digest("SHA-256", new TextEncoder().encode(text));

async function hash(text) {
  return Array.from(new Uint8Array(await digest(text)), (byte) => byte.toString(16).padStart(2, "0")).join("");
}

// Takes the same time whatever the difference is.
async function equal(a, b) {
  return crypto.subtle.timingSafeEqual(await digest(a), await digest(b));
}
