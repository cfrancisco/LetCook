import assert from "node:assert/strict";
import { after, before, test } from "node:test";
import { OWNER_PASSWORD, session, startServer } from "./server.mjs";

let server;
before(async () => { server = await startServer(); });
after(() => server.stop());

const owner = (method, path, body) => server.call(method, path, { password: OWNER_PASSWORD, body });
const canRead = async (password) => (await server.call("GET", "/api/sessoes", { password })).status === 200;

test("without a valid password nothing is shown", async () => {
  const { id } = session();
  let address = 0; // another one each time: attempts.test.mjs is about the limit
  for (const password of [undefined, "", "errada", "AAAAA-AAAAA-AAAAA-AAAAA"]) {
    for (const [method, path] of [["GET", "/api/sessoes"], ["GET", "/api/sessoes/" + id], ["DELETE", "/api/sessoes/" + id],
      ["GET", "/api/pesquisadores"], ["POST", "/api/pesquisadores"], ["POST", "/api/pesquisadores/Ana/senha"],
      ["DELETE", "/api/pesquisadores/Ana"]]) {
      const answer = await server.call(method, path, { password, ip: "198.51.100." + address++ });
      assert.equal(answer.status, 401, method + " " + path);
      assert.deepEqual(Object.keys(answer.body), ["erro", "ownerPasswordReady"]);
    }
  }
});

test("a researcher reads every session, and nothing of the owner's part", async () => {
  const sent = session();
  await server.send(sent);
  const password = await server.newResearcher("Adriana");
  assert.match(password, /^([A-HJ-NP-Z2-9]{5}-){3}[A-HJ-NP-Z2-9]{5}$/);
  const list = await server.call("GET", "/api/sessoes", { password });
  assert.deepEqual(list.body.user, { role: "pesquisador", name: "Adriana" });
  assert.equal(list.body.sessions[0].sessionId, sent.id);
  assert.equal(list.body.sessions[0].levels, undefined);
  assert.equal((await server.call("GET", "/api/sessoes/" + sent.id, { password })).body.levels, sent.upload.levels);
  for (const [method, path] of [["DELETE", "/api/sessoes/" + sent.id], ["GET", "/api/pesquisadores"],
    ["POST", "/api/pesquisadores"], ["POST", "/api/pesquisadores/Adriana/senha"], ["DELETE", "/api/pesquisadores/Adriana"]]) {
    assert.equal((await server.call(method, path, { password })).status, 403, method + " " + path);
  }
});

test("a password copied with spaces, or typed in small letters, still works", async () => {
  const password = await server.newResearcher("Bruno");
  assert.ok(await canRead("  " + password.toLowerCase().replaceAll("-", " ") + "\n"));
});

test("another password stops the old one, and turning off stops both", async () => {
  const first = await server.newResearcher("José d'Ávila");
  const path = "/api/pesquisadores/" + encodeURIComponent("José d'Ávila");
  const second = (await owner("POST", path + "/senha")).body.senha;
  assert.deepEqual([await canRead(first), await canRead(second)], [false, true]);
  assert.equal((await owner("DELETE", path)).status, 204);
  assert.equal(await canRead(second), false);
  const third = (await owner("POST", path + "/senha")).body.senha;
  assert.deepEqual([await canRead(second), await canRead(third)], [false, true]);
});

test("the password is shown once: the list and the database don't have it", async () => {
  const password = await server.newResearcher("Carla");
  const { body } = await owner("GET", "/api/pesquisadores");
  assert.deepEqual(Object.keys(body.researchers.find(({ nome }) => nome === "Carla")), ["nome", "createdAt", "disabledAt"]);
  const rows = JSON.stringify((await server.db.prepare("SELECT * FROM pesquisadores").all()).results);
  assert.ok(!rows.includes(password) && !rows.includes(password.replaceAll("-", "")));
});

test("names: one per person, and only letters, numbers and a little punctuation", async () => {
  assert.equal((await owner("POST", "/api/pesquisadores", { nome: " Diego  Lima " })).body.nome, "Diego Lima");
  assert.equal((await owner("POST", "/api/pesquisadores", { nome: "diego lima" })).status, 409);
  for (const nome of ["", "   ", "<b>", "a/b", "x".repeat(61), 5, null]) {
    assert.equal((await owner("POST", "/api/pesquisadores", { nome })).status, 400, String(nome));
  }
  assert.equal((await owner("POST", "/api/pesquisadores/Ninguem/senha")).status, 404);
  assert.equal((await owner("DELETE", "/api/pesquisadores/Ninguem")).status, 404);
});

test("only the owner deletes a session", async () => {
  const sent = session();
  await server.send(sent);
  assert.equal((await owner("DELETE", "/api/sessoes/" + sent.id)).status, 204);
  assert.equal((await owner("GET", "/api/sessoes/" + sent.id)).status, 404);
  assert.equal((await owner("DELETE", "/api/sessoes/" + sent.id)).status, 404);
});

test("without an owner password, or with a short one, there is no owner", async () => {
  for (const ownerPassword of ["", "curta"]) {
    const unset = await startServer({ ownerPassword });
    const answer = await unset.call("GET", "/api/pesquisadores", { password: ownerPassword });
    assert.equal(answer.status, 401);
    assert.equal(answer.body.ownerPasswordReady, false);
    await unset.stop();
  }
});

test("unknown addresses and methods", async () => {
  assert.equal((await owner("GET", "/api/outra")).status, 404);
  assert.equal((await owner("POST", "/api/sessoes")).status, 405);
});
