// node --test
// The part of the WebGL page that downloads the configuration named in the link.
import assert from "node:assert/strict";
import { test } from "node:test";
import "../../Assets/WebGLTemplates/LetsCook16x9/TemplateData/config-link.js";

const { load, loadingMessage } = globalThis.letsCookConfigLink;
const response = (status, body = "") => ({ ok: status === 200, status, text: async () => body });
const never = () => assert.fail("nothing to download");

test("a link without a name uses the embedded configuration", async () => {
  for (const search of ["", "?", "?utm_source=mail"]) {
    assert.deepEqual(await load(search, never), { name: null, text: null });
  }
});

test("downloads the file named in the link", async () => {
  let asked;
  const chosen = await load("?config=configuracao-adriana-1", async (url) => { asked = url; return response(200, "{}"); });
  assert.equal(asked, "https://letscook.francisco-a-cabelo.workers.dev/api/configuracoes/configuracao-adriana-1");
  assert.deepEqual(chosen, { name: "configuracao-adriana-1", text: "{}" });
});

test("the link of a test phase loads the same configuration", async () => {
  const chosen = await load("?config=configuracao-adriana-1&teste=1", async () => response(200, "{}"));
  assert.equal(chosen.name, "configuracao-adriana-1");
});

// What the configuration page leaves (site/draft.js, there).
function withDraft(value, action) {
  globalThis.localStorage = { getItem: (key) => key === "letscook-rascunho" ? value : null };
  return Promise.resolve(action()).finally(() => { delete globalThis.localStorage; });
}

test("the draft comes from the browser, and never from the server", async () => {
  const savedAt = new Date(2027, 0, 1, 21, 5).toISOString();
  await withDraft(JSON.stringify({ savedAt, text: "{}" }), async () => {
    assert.deepEqual(await load("?config=rascunho", never), { name: "rascunho", text: "{}", savedAt: "01/01 às 21:05" });
  });
  await withDraft(JSON.stringify({ text: "{}" }), async () => {
    assert.equal((await load("?config=rascunho", never)).savedAt, "");
  });
});

test("without a draft the game doesn't start, and says what to do", async () => {
  for (const value of [null, "", "null", "{", "{}", '{"text":" "}', '{"text":1}']) {
    await withDraft(value, () => assert.rejects(load("?config=rascunho", never), /Testar antes de publicar/, String(value)));
  }
  await assert.rejects(load("?config=rascunho", never), /Testar antes de publicar/, "storage blocked");
});

test("says which configuration is being loaded", () => {
  assert.equal(loadingMessage("?config=rascunho"), "Carregando o rascunho…");
  assert.equal(loadingMessage("?config=configuracao-adriana-1"), "Carregando a configuração adriana-1…");
  for (const search of ["", "?teste=1", "?config=../x"]) assert.equal(loadingMessage(search), "", search);
});

test("refuses a name that is not a file of the repository", async () => {
  for (const search of ["?config=", "?config", "?config=../x", "?config=Adriana", "?config=a%2Fb", "?config=a-", "?config=a&config=b"]) {
    await assert.rejects(load(search, never), /link/, search);
  }
});

test("says why the configuration did not come", async () => {
  const link = "?config=configuracao-adriana-1";
  await assert.rejects(load(link, async () => response(404)), /adriana-1 não foi encontrada/);
  await assert.rejects(load(link, async () => response(503)), /erro 503/);
  await assert.rejects(load(link, async () => response(200, " ")), /vazio/);
  await assert.rejects(load(link, async () => { throw new TypeError("Failed to fetch"); }), /Verifique a internet/);
  await assert.rejects(load(link, async () => ({ ...response(200), text: async () => { throw new Error("cut"); } })), /Verifique a internet/);
});

test("gives up on a server that never answers", async () => {
  const hanging = (url, { signal }) => new Promise((_, reject) => signal.addEventListener("abort", () => reject(signal.reason)));
  await assert.rejects(load("?config=a", hanging, 20), /Verifique a internet/);
});
