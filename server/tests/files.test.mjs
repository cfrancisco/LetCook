import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { baseName, filesOf, sessionsCsv } from "../site/files.js";
import { zip } from "../site/zip.js";

const session = {
  sessionId: "9522a9e9-dfc9-447e-8c04-7b77f0caa0d4", participantCode: "K7M4QX", linkConfig: null, gameVersion: "0.4.1.50",
  test: false, complete: true, lastLevel: 10, startedAt: "2027-02-03T14:05:09-03:00", endedAt: "2027-02-03T14:41:30-03:00",
  createdAt: "2027-02-03T17:08:00.000Z", updatedAt: "2027-02-03T17:41:31.000Z", levels: "level;nickname;\n", config: "{}",
};

test("the names carry the code, the start and the game's prefixes", () => {
  assert.equal(baseName(session), "K7M4QX_2027-02-03_14-05-09");
  assert.equal(baseName({ ...session, complete: false }), "incompleta_K7M4QX_2027-02-03_14-05-09");
  assert.equal(baseName({ ...session, complete: false, test: true }), "incompleta_teste_K7M4QX_2027-02-03_14-05-09");
});

test("sessoes.csv has the two identifications of each session", () => {
  const [header, ended, stopped] = sessionsCsv([session, { ...session, complete: false, endedAt: null, lastLevel: null }])
    .trim().split("\n").map((line) => line.split(";"));
  const value = (line, column) => line[header.indexOf(column)];
  assert.equal(value(ended, "codigo"), "K7M4QX");
  assert.equal(value(ended, "inicio"), "2027-02-03T14:05:09-03:00");
  assert.equal(value(ended, "configuracao"), "padrao-do-jogo");
  assert.equal(value(ended, "terminou"), "sim");
  assert.deepEqual([value(stopped, "fim"), value(stopped, "ultima_fase"), value(stopped, "terminou")], ["", "", "nao"]);
  assert.equal(header.length, ended.length);
});

test("unzip opens the .zip and finds the same files", async () => {
  const files = [...filesOf([session]), { name: "acentuação.txt", text: "não é só ASCII 🍳" }];
  const folder = mkdtempSync(join(tmpdir(), "letscook-"));
  try {
    writeFileSync(join(folder, "a.zip"), Buffer.from(await new Blob(zip(files)).arrayBuffer()));
    execFileSync("unzip", ["-q", "a.zip"], { cwd: folder });
    for (const { name, text } of files.slice(0, 3)) assert.equal(readFileSync(join(folder, name), "utf8"), text);
    assert.match(execFileSync("unzip", ["-p", "a.zip", "acentua*"], { cwd: folder, encoding: "utf8" }), /^não é só ASCII 🍳$/);
  } finally {
    rmSync(folder, { recursive: true });
  }
});
