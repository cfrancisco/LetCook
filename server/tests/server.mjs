// Runs the server on this computer, in Cloudflare's own runtime, with an empty database.
import { createTestHarness } from "wrangler";

export const OWNER_PASSWORD = "senha só dos testes: não é usada";

export async function startServer({ ownerPassword = OWNER_PASSWORD } = {}) {
  const server = createTestHarness({
    workers: [{
      configPath: new URL("../wrangler.jsonc", import.meta.url),
      secrets: ownerPassword ? { SENHA_RESPONSAVEL: ownerPassword } : {},
    }],
  });
  const { url } = await server.listen();
  const worker = server.getWorker();
  await worker.applyD1Migrations("DB");

  async function call(method, path, { password, body, raw, ip } = {}) {
    const headers = ip ? { "CF-Connecting-IP": ip } : {};
    if (password !== undefined) headers.Authorization = "Bearer " + encodeURIComponent(password);
    const response = await server.fetch(path, {
      method, headers, body: raw ?? (body === undefined ? undefined : JSON.stringify(body)),
    });
    const text = await response.text();
    return { status: response.status, headers: response.headers, body: text ? JSON.parse(text) : null };
  }

  return {
    call,
    url,
    db: (await worker.getEnv()).DB,
    send: (session) => call("PUT", "/api/sessoes/" + session.id, { body: session.upload }),
    newResearcher: async (name) =>
      (await call("POST", "/api/pesquisadores", { password: OWNER_PASSWORD, body: { nome: name } })).body.senha,
    stop: () => server.close(),
  };
}

const HEADER = "level;nickname;movement Speed;probality To Sleep;\n";

/** A session as the game sends it after its first `phases` phases. 0: only the training. */
export function session({ id = crypto.randomUUID(), phases = 1, config = {} } = {}) {
  const levels = HEADER + "-1;;1;30;\n" + Array.from({ length: phases + 1 }, (_, level) =>
    HEADER + level + ";Ana;4;10;\n" + level + ";Ana;4;10;\n").join("");
  const record = {
    schemaVersion: 1,
    sessionId: id,
    gameVersion: "0.4.1.50",
    linkConfig: "configuracao-exemplo-1",
    participantCode: "K7M4QX",
    startedAt: "2027-02-03T14:05:09-03:00",
    endedAt: null,
    test: false,
    complete: false,
    played: Array.from({ length: phases + 1 }, (_, level) => ({ level })),
    ...config,
  };
  // The game writes 1.0 where JavaScript would write 1, so the text has to be kept as it came.
  const text = JSON.stringify(record, null, 2).replace('"schemaVersion": 1,', '"schemaVersion": 1.0,');
  return { id, upload: { levels, config: text } };
}

export const ended = { complete: true, endedAt: "2027-02-03T14:41:30-03:00" };
