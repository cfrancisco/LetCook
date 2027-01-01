// The published configurations. One is never changed nor deleted: a running study can't get other
// values by accident. The rules of the values stay in the page, which checks before publishing, and
// in the game, which checks again and doesn't start with a wrong one.

const STUDY_CODE = /^(?=.{1,40}$)[a-z0-9]+(-[a-z0-9]+)*$/; // same rule as toCode, in the page

/** The name that goes in the link, or null when the text isn't a configuration. */
export function nameOf(text) {
  let config;
  try {
    config = JSON.parse(text);
  } catch {
    return null;
  }
  const { studyCode, configVersion, phases } = config ?? {};
  const valid = typeof studyCode === "string" && STUDY_CODE.test(studyCode) &&
    Number.isSafeInteger(configVersion) && configVersion >= 0 && Array.isArray(phases);
  return valid ? "configuracao-" + studyCode + "-" + configVersion : null;
}

/** Returns false when the name is taken by another content. Publishing the same one twice is fine. */
export async function publishConfig(db, name, text, author, now = new Date().toISOString()) {
  const { meta } = await db.prepare(
    "INSERT INTO configuracoes (nome, conteudo, publicada_por, publicada_em) VALUES (?, ?, ?, ?) ON CONFLICT DO NOTHING",
  ).bind(name, text, author, now).run();
  return meta.changes > 0 || await getConfig(db, name) === text;
}

/** The text exactly as it was published, or null. */
export async function getConfig(db, name) {
  return await db.prepare("SELECT conteudo FROM configuracoes WHERE nome = ?").bind(name).first("conteudo");
}

/** The names, the newest first. Who published stays in the database: this list is public. */
export async function listConfigs(db) {
  const { results } = await db.prepare(
    "SELECT nome AS name, publicada_em AS publishedAt FROM configuracoes ORDER BY publicada_em DESC",
  ).all();
  return results;
}
