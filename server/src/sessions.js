// The sessions. The CSV only grows, and that is what keeps a repeated or late upload harmless.

const LIST_COLUMNS = `session_id AS sessionId, participant_code AS participantCode, link_config AS linkConfig,
  game_version AS gameVersion, test, complete, last_level AS lastLevel, started_at AS startedAt,
  ended_at AS endedAt, criada_em AS createdAt, atualizada_em AS updatedAt`;

/** What to do with an upload: "update", "ignore" (nothing new in it) or "conflict". */
export function compare(stored, upload) {
  // The same id with another participant is never the same session.
  if (stored.participantCode !== upload.participantCode || stored.startedAt !== upload.startedAt ||
      Boolean(stored.test) !== upload.test) return "conflict";

  if (upload.levels === stored.levels) return upload.complete && !stored.complete ? "update" : "ignore";
  // An older upload that arrived late. A complete one can't be older.
  if (stored.levels.startsWith(upload.levels)) return upload.complete ? "conflict" : "ignore";
  // Nothing is played after the end of a session.
  if (upload.levels.startsWith(stored.levels)) return stored.complete ? "conflict" : "update";
  return "conflict";
}

/** Stores an upload. Returns false when it doesn't continue what is already stored. */
export async function saveSession(db, upload, now = new Date().toISOString()) {
  // Two uploads of the same session can run together. Each write only happens if the row is still
  // the one that was compared; otherwise, compare again.
  for (let attempt = 0; attempt < 5; attempt++) {
    const stored = await db.prepare(
      `SELECT participant_code AS participantCode, started_at AS startedAt, test, complete,
        levels_csv AS levels, length(levels_csv) AS size FROM sessoes WHERE session_id = ?`,
    ).bind(upload.sessionId).first();

    if (stored) {
      const decision = compare(stored, upload);
      if (decision !== "update") return decision === "ignore";
    }
    const write = stored ? update(db, upload, stored, now) : insert(db, upload, now);
    if ((await write.run()).meta.changes > 0) return true;
  }
  throw new Error("The session kept changing while it was being stored");
}

function insert(db, upload, now) {
  return db.prepare(
    `INSERT INTO sessoes (session_id, participant_code, link_config, game_version, test, complete, last_level,
      started_at, ended_at, criada_em, atualizada_em, levels_csv, config_json)
     VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?) ON CONFLICT DO NOTHING`,
  ).bind(upload.sessionId, upload.participantCode, upload.linkConfig, upload.gameVersion, Number(upload.test),
    Number(upload.complete), upload.lastLevel, upload.startedAt, upload.endedAt, now, now, upload.levels, upload.config);
}

function update(db, upload, stored, now) {
  return db.prepare(
    `UPDATE sessoes SET link_config = ?, game_version = ?, complete = ?, last_level = ?, ended_at = ?,
      atualizada_em = ?, levels_csv = ?, config_json = ?
     WHERE session_id = ? AND length(levels_csv) = ? AND complete = ?`,
  ).bind(upload.linkConfig, upload.gameVersion, Number(upload.complete), upload.lastLevel, upload.endedAt,
    now, upload.levels, upload.config, upload.sessionId, stored.size, stored.complete);
}

/** Every session, without the files, the newest first. */
export async function listSessions(db) {
  const { results } = await db.prepare(`SELECT ${LIST_COLUMNS} FROM sessoes ORDER BY criada_em DESC`).all();
  return results.map(toSession);
}

/** One session with its two files, or null. */
export async function getSession(db, sessionId) {
  const row = await db.prepare(
    `SELECT ${LIST_COLUMNS}, levels_csv AS levels, config_json AS config FROM sessoes WHERE session_id = ?`,
  ).bind(sessionId).first();
  return row && toSession(row);
}

export async function deleteSession(db, sessionId) {
  const { meta } = await db.prepare("DELETE FROM sessoes WHERE session_id = ?").bind(sessionId).run();
  return meta.changes > 0;
}

const toSession = (row) => ({ ...row, test: Boolean(row.test), complete: Boolean(row.complete) });
