import assert from "node:assert/strict";
import { test } from "node:test";
import { startServer } from "./server.mjs";

test("the page opens without a password, and runs nothing from other sites", async () => {
  const server = await startServer();
  const page = await fetch(server.url);
  assert.equal(page.status, 200);
  assert.match(page.headers.get("Content-Security-Policy"), /script-src 'self'/);
  assert.match(await page.text(), /Resultados da pesquisa/);
  for (const file of ["app.js", "files.js", "zip.js", "style.css"]) {
    assert.equal((await fetch(new URL(file, server.url))).status, 200, file);
  }
  await server.stop();
});
