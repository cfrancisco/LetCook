// The names of the downloaded files, and the table that links a session to its questionnaire.

export const DEFAULT_CONFIG = "padrao-do-jogo"; // no configuration in the link

/** K7M4QX_2027-02-03_14-05-09, with the same prefixes the game uses in its own download. */
export function baseName(session) {
  const start = session.startedAt.slice(0, 19).replace("T", "_").replaceAll(":", "-");
  return (session.complete ? "" : "incompleta_") + (session.test ? "teste_" : "") + session.participantCode + "_" + start;
}

/** Everything that goes in the .zip: two files per session, and sessoes.csv. */
export function filesOf(sessions) {
  const files = sessions.flatMap((session) => [
    { name: baseName(session) + "_levels.csv", text: session.levels },
    { name: baseName(session) + "_config.json", text: session.config },
  ]);
  return [{ name: "sessoes.csv", text: sessionsCsv(sessions) }, ...files];
}

const yesNo = (value) => (value ? "sim" : "nao");

const COLUMNS = [
  ["codigo", (session) => session.participantCode],
  ["inicio", (session) => session.startedAt],
  ["fim", (session) => session.endedAt ?? ""],
  ["configuracao", (session) => session.linkConfig ?? DEFAULT_CONFIG],
  ["ultima_fase", (session) => session.lastLevel ?? ""],
  ["terminou", (session) => yesNo(session.complete)],
  ["teste", (session) => yesNo(session.test)],
  ["versao_do_jogo", (session) => session.gameVersion],
  // The server's clock, for when the participant's is wrong.
  ["primeiro_envio_utc", (session) => session.createdAt],
  ["ultimo_envio_utc", (session) => session.updatedAt],
  ["sessao", (session) => session.sessionId],
  ["arquivos", (session) => baseName(session)],
];

/** One line per session, with ; like the game's CSV. No value can hold a ; because the server checks them. */
export function sessionsCsv(sessions) {
  const lines = sessions.map((session) => COLUMNS.map(([, value]) => value(session)).join(";"));
  return [COLUMNS.map(([name]) => name).join(";"), ...lines].join("\n") + "\n";
}
