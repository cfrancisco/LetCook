import assert from "node:assert/strict";
import { after, before, test } from "node:test";
import { OWNER_PASSWORD, startServer } from "./server.mjs";

let server;
let password;
before(async () => {
  server = await startServer();
  password = await server.newResearcher("Adriana");
});
after(() => server.stop());

const file = (change = {}) =>
  JSON.stringify({ schemaVersion: 1, studyCode: "adriana", configVersion: 1, phases: [], ...change }, null, 2) + "\n";
const publish = (raw, by = password) => server.call("POST", "/api/configuracoes", { password: by, raw });
const read = async (name) => (await fetch(new URL("/api/configuracoes/" + name, server.url))).text();

test("the game reads, without a password, exactly what the page published", async () => {
  const answer = await publish(file());
  assert.equal(answer.status, 201);
  assert.deepEqual(answer.body, { name: "configuracao-adriana-1" });
  assert.equal(await read("configuracao-adriana-1"), file());
  assert.equal((await server.call("GET", "/api/configuracoes/configuracao-adriana-2")).status, 404);
});

test("a published configuration never changes", async () => {
  const original = file({ studyCode: "jessica" });
  await publish(original);
  // The answer was lost and the person clicked again.
  assert.equal((await publish(original)).status, 201);
  for (const by of [password, OWNER_PASSWORD]) {
    assert.equal((await publish(file({ studyCode: "jessica", phases: [{}] }), by)).status, 409);
  }
  for (const method of ["PUT", "DELETE"]) {
    assert.equal((await server.call(method, "/api/configuracoes/configuracao-jessica-1", { password: OWNER_PASSWORD })).status, 405);
  }
  assert.equal(await read("configuracao-jessica-1"), original);
  assert.equal((await publish(file({ studyCode: "jessica", configVersion: 2, phases: [{}] }))).status, 201);
});

test("two people with the same name at the same time: only one is published", async () => {
  const sent = [1, 2, 3].map((size) => file({ studyCode: "juntas", phases: Array(size).fill({}) }));
  const answers = await Promise.all(sent.map((text) => publish(text)));
  assert.deepEqual(answers.map(({ status }) => status).sort(), [201, 409, 409]);
  assert.equal(await read("configuracao-juntas-1"), sent[answers.findIndex(({ status }) => status === 201)]);
});

test("publishing needs a valid password", async () => {
  for (const by of ["", "errada"]) assert.equal((await publish(file({ studyCode: "semsenha" }), by)).status, 401);
  assert.equal((await server.call("GET", "/api/configuracoes/configuracao-semsenha-1")).status, 404);
});

test("what isn't a configuration is refused", async () => {
  for (const change of [{ studyCode: "Adriana" }, { studyCode: "a b" }, { studyCode: "" }, { studyCode: "x".repeat(41) },
    { studyCode: undefined }, { configVersion: -1 }, { configVersion: "1" }, { configVersion: 1.5 }, { phases: undefined }]) {
    assert.equal((await publish(file(change))).status, 400, JSON.stringify(change));
  }
  for (const raw of ["", "{", "null", "[]"]) assert.equal((await publish(raw)).status, 400, raw);
  assert.equal((await publish(file({ phases: ["x".repeat(1024 * 1024)] }))).status, 413);
});

test("the public list has the names, and not who published", async () => {
  const answer = await server.call("GET", "/api/configuracoes");
  assert.ok(answer.body.configs.some(({ name }) => name === "configuracao-adriana-1"));
  for (const config of answer.body.configs) assert.deepEqual(Object.keys(config), ["name", "publishedAt"]);
});

test("the configuration page may publish from its own site, and read why it was refused", async () => {
  const asked = await server.call("OPTIONS", "/api/configuracoes");
  assert.equal(asked.status, 204);
  assert.equal(asked.headers.get("Access-Control-Allow-Methods"), "GET, POST");
  assert.match(asked.headers.get("Access-Control-Allow-Headers"), /Authorization/);
  for (const answer of [asked, await publish(file(), "errada"), await server.call("GET", "/api/configuracoes/x")]) {
    assert.equal(answer.headers.get("Access-Control-Allow-Origin"), "https://cfrancisco.github.io");
  }
});
