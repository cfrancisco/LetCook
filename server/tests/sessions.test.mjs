import assert from "node:assert/strict";
import { after, before, test } from "node:test";
import { ended, OWNER_PASSWORD, session, startServer } from "./server.mjs";

let server;
before(async () => { server = await startServer(); });
after(() => server.stop());

const stored = async (id) => (await server.call("GET", "/api/sessoes/" + id, { password: OWNER_PASSWORD })).body;

test("the two files come back exactly as the game sent them", async () => {
  const sent = session({ phases: 2, config: ended });
  assert.equal((await server.send(sent)).status, 200);
  const { levels, config, createdAt, updatedAt, ...fields } = await stored(sent.id);
  assert.equal(levels, sent.upload.levels);
  assert.equal(config, sent.upload.config);
  assert.ok(Date.now() - Date.parse(createdAt) < 60000);
  assert.equal(updatedAt, createdAt);
  assert.deepEqual(fields, {
    sessionId: sent.id, participantCode: "K7M4QX", linkConfig: "configuracao-exemplo-1", gameVersion: "0.4.1.50",
    test: false, complete: true, lastLevel: 2, startedAt: "2027-02-03T14:05:09-03:00", endedAt: "2027-02-03T14:41:30-03:00",
  });
});

test("each upload adds the new phases, and the last one closes the session", async () => {
  const id = crypto.randomUUID();
  for (const phases of [0, 1, 2]) assert.equal((await server.send(session({ id, phases }))).status, 200);
  assert.equal((await stored(id)).complete, false);
  const last = session({ id, phases: 2, config: ended });
  assert.equal((await server.send(last)).status, 200);
  const result = await stored(id);
  assert.equal(result.complete, true);
  assert.equal(result.levels, last.upload.levels);
  assert.equal(result.config, last.upload.config);
});

test("before the training there is no last phase", async () => {
  const sent = session({ config: { played: [] } });
  await server.send(sent);
  assert.equal((await stored(sent.id)).lastLevel, null);
});

test("a repeated upload changes nothing, and phases lost on the way arrive with the next one", async () => {
  const id = crypto.randomUUID();
  await server.send(session({ id, phases: 2 }));
  const first = await stored(id);
  assert.equal((await server.send(session({ id, phases: 2 }))).status, 200);
  assert.deepEqual(await stored(id), first);
  await server.send(session({ id, phases: 5 }));
  assert.equal((await stored(id)).levels, session({ id, phases: 5 }).upload.levels);
});

test("a late upload never undoes a newer one, nor reopens a finished session", async () => {
  const id = crypto.randomUUID();
  await server.send(session({ id, phases: 3, config: ended }));
  const finished = await stored(id);
  for (const phases of [1, 3]) assert.equal((await server.send(session({ id, phases }))).status, 200);
  assert.deepEqual(await stored(id), finished);
  assert.equal((await server.send(session({ id, phases: 4 }))).status, 409);
});

test("uploads that arrive together keep the newest", async () => {
  const id = crypto.randomUUID();
  const sent = [0, 1, 2, 3, 4, 5].map((phases) => session({ id, phases }));
  sent.push(session({ id, phases: 5, config: ended }));
  const answers = await Promise.all(sent.reverse().map(server.send));
  assert.deepEqual(answers.map(({ status }) => status), sent.map(() => 200));
  assert.equal((await stored(id)).levels, sent[0].upload.levels);
  assert.equal((await stored(id)).complete, true);
});

test("two people never end up in the same session", async () => {
  const original = session();
  await server.send(original);
  const before = await stored(original.id);
  const others = [
    { config: { participantCode: "ZZZ999" } },
    { config: { startedAt: "2027-02-03T15:00:00-03:00" } },
    { config: { test: true } },
  ].map((change) => session({ id: original.id, phases: 2, ...change }));
  const otherRows = session({ id: original.id });
  otherRows.upload.levels = otherRows.upload.levels.replace("Ana", "Eva");
  for (const other of [...others, otherRows]) assert.equal((await server.send(other)).status, 409);
  assert.deepEqual(await stored(original.id), before);
});

test("what isn't the game's file is refused and not stored", async () => {
  const count = async () => (await server.call("GET", "/api/sessoes", { password: OWNER_PASSWORD })).body.sessions.length;
  const total = await count();
  const wrong = [
    { participantCode: "k7m4qx" }, { participantCode: "K7M4Q0" }, { participantCode: undefined },
    { linkConfig: "<b>oi</b>" }, { linkConfig: undefined }, { gameVersion: "=1+1" }, { test: "false" },
    { complete: null }, { startedAt: "03/02/2027 14:05" }, { startedAt: "2027-02-31T99:05:09-03:00" },
    { endedAt: undefined }, { played: null }, { played: [{ level: "1" }] }, { sessionId: crypto.randomUUID() },
  ];
  for (const config of wrong) {
    assert.equal((await server.send(session({ config }))).status, 400, JSON.stringify(config));
  }
  const { id, upload } = session();
  for (const body of [null, [], {}, { ...upload, levels: "a;b\n" }, { ...upload, levels: upload.levels + "\0" },
    { ...upload, config: "{" }, { ...upload, config: JSON.parse(upload.config) }]) {
    assert.equal((await server.call("PUT", "/api/sessoes/" + id, { body })).status, 400);
  }
  assert.equal((await server.call("PUT", "/api/sessoes/" + id, { raw: "{" })).status, 400);
  assert.equal((await server.call("PUT", "/api/sessoes/sessao-1", { body: upload })).status, 400);
  assert.equal(await count(), total);
});

test("an upload over 1 MB is refused", async () => {
  const big = session();
  big.upload.levels += "x".repeat(1024 * 1024);
  assert.equal((await server.send(big)).status, 413);
});

test("only the game's site may send from a browser", async () => {
  const path = "/api/sessoes/" + crypto.randomUUID();
  const asked = await server.call("OPTIONS", path);
  assert.equal(asked.status, 204);
  assert.equal(asked.headers.get("Access-Control-Allow-Origin"), "https://cfrancisco.github.io");
  assert.equal(asked.headers.get("Access-Control-Allow-Methods"), "PUT");
  // The game needs to read the refusals too, to know that it shouldn't repeat.
  assert.equal((await server.call("PUT", path, { body: {} })).headers.get("Access-Control-Allow-Origin"),
    "https://cfrancisco.github.io");
  assert.equal((await server.call("GET", path)).headers.get("Access-Control-Allow-Origin"), null);
});

test("when the database fails the game is told to try again", async () => {
  const broken = await startServer();
  await broken.db.prepare("DROP TABLE sessoes").run();
  const answer = await broken.send(session());
  assert.equal(answer.status, 503);
  assert.equal(answer.headers.get("Access-Control-Allow-Origin"), "https://cfrancisco.github.io");
  await broken.stop();
});
