import assert from "node:assert/strict";
import { after, before, test } from "node:test";
import { Attempts, MAX_WRONG, network, WINDOW_MS } from "../src/attempts.js";
import { session, startServer } from "./server.mjs";

const NINE = "nove-letr"; // the shortest the owner may have
let server;
before(async () => { server = await startServer({ ownerPassword: NINE }); });
after(() => server.stop());

const enter = (password, ip) => server.call("GET", "/api/sessoes", { password, ip });

test("the owner's password may have 9 characters, and not 8", async () => {
  assert.equal((await enter(NINE, "192.0.2.1")).body.user.role, "responsavel");
  const short = await startServer({ ownerPassword: NINE.slice(1) });
  const answer = await short.call("GET", "/api/sessoes", { password: NINE.slice(1) });
  assert.equal(answer.status, 401);
  assert.equal(answer.body.ownerPasswordReady, false);
  await short.stop();
});

test("after 10 wrong passwords an address waits, even with the right one, on every route", async () => {
  const ip = "192.0.2.2";
  const { body: { senha } } = await server.call("POST", "/api/pesquisadores", { password: NINE, body: { nome: "Ana" } });
  // All at once: none gets through before the count.
  const answers = await Promise.all(Array.from({ length: 30 }, (_, i) => enter("errada " + i, ip)));
  assert.equal(answers.filter(({ status }) => status === 401).length, MAX_WRONG);
  assert.equal(answers.filter(({ status }) => status === 429).length, 20);

  for (const password of [NINE, senha, "errada"]) {
    for (const [method, path] of [["GET", "/api/sessoes"], ["GET", "/api/sessoes/x"], ["DELETE", "/api/sessoes/x"],
      ["POST", "/api/configuracoes"], ["GET", "/api/pesquisadores"], ["POST", "/api/pesquisadores"],
      ["POST", "/api/pesquisadores/Ana/senha"], ["DELETE", "/api/pesquisadores/Ana"]]) {
      const { status, body, headers } = await server.call(method, path, { password, ip });
      assert.equal(status, 429, method + " " + path);
      assert.deepEqual(body, { erro: "Muitas senhas erradas nesta rede. Espere 10 minutos e tente de novo." });
      assert.ok(Number(headers.get("Retry-After")) > 590);
    }
  }
  // The configuration page is on another site and has to be able to read the message.
  const blocked = await server.call("POST", "/api/configuracoes", { password: NINE, ip });
  assert.equal(blocked.headers.get("Access-Control-Allow-Origin"), "https://cfrancisco.github.io");

  // Whoever is somewhere else, and the game anywhere, goes on.
  assert.equal((await enter(NINE, "192.0.2.3")).status, 200);
  assert.equal((await enter(senha, "192.0.2.3")).status, 200);
  const sent = session();
  assert.equal((await server.call("PUT", "/api/sessoes/" + sent.id, { body: sent.upload, ip })).status, 200);
  assert.equal((await server.call("GET", "/api/configuracoes", { ip })).status, 200);
});

test("right passwords, and calls without one, never count", async () => {
  const ip = "192.0.2.4";
  for (let i = 0; i < 9; i++) await enter("errada", ip);
  const many = await Promise.all(Array.from({ length: 40 }, () => enter(NINE, ip)));
  assert.ok(many.every(({ status }) => status === 200));
  for (let i = 0; i < 5; i++) assert.equal((await enter(undefined, ip)).status, 401);
  assert.equal((await enter(NINE, ip)).status, 200);
});

test("nothing about the addresses is stored", async () => {
  await enter("errada", "192.0.2.55");
  const tables = (await server.db.prepare("SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE '%cf%'").all()).results;
  for (const { name } of tables) {
    const rows = JSON.stringify((await server.db.prepare(`SELECT * FROM "${name}"`).all()).results);
    assert.ok(!rows.includes("192.0.2"), name);
  }
});

test("the wait ends 10 minutes after the first wrong password, and doesn't grow", () => {
  const attempts = new Attempts();
  for (let i = 0; i < MAX_WRONG; i++) assert.equal(attempts.judge("a", false, 1000 * i), 0);
  assert.equal(attempts.judge("a", true, 60_000), 540);
  assert.equal(attempts.judge("a", false, WINDOW_MS - 1), 1);
  assert.equal(attempts.judge("b", true, WINDOW_MS - 1), 0);
  assert.equal(attempts.judge("a", true, WINDOW_MS), 0);
});

test("an IPv6 address counts by its network", () => {
  assert.equal(network("203.0.113.7"), "203.0.113.7");
  const same = ["2001:db8:1:2:3:4:5:6", "2001:db8:1:2::9", "2001:db8:1:2:ffff::"].map(network);
  assert.deepEqual(new Set(same), new Set(["2001:db8:1:2"]));
  assert.equal(network("2001:db8::1"), "2001:db8:0:0");
  assert.equal(network("::1"), "0:0:0:0");
});
