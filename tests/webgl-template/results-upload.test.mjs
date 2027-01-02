// node --test
// The part of the WebGL page that sends the results and keeps what could not be sent.
import assert from "node:assert/strict";
import { test } from "node:test";
import "../../Assets/WebGLTemplates/LetsCook16x9/TemplateData/results-upload.js";

const { createQueue, questionnaireLink, localTime } = globalThis.letsCookResults;
const ID = "3f2b1c4d-0000-4000-8000-000000000001";
const config = JSON.stringify({ sessionId: ID });

/** localStorage, as much as the queue uses. */
function memory(entries = {}) {
  const map = new Map(Object.entries(entries));
  return {
    map, get length() { return map.size; }, key: (i) => [...map.keys()][i],
    getItem: (key) => map.get(key) ?? null, setItem: (key, value) => map.set(key, value), removeItem: (key) => map.delete(key),
  };
}

/** A server that answers the given statuses in order, then the last one forever. 0 is no internet. */
function server(...statuses) {
  const received = [];
  const fetchUrl = async (url, { method, body }) => {
    received.push({ url, method, ...JSON.parse(body) });
    const status = statuses.length > 1 ? statuses.shift() : statuses[0];
    if (!status) throw new TypeError("Failed to fetch");
    return { status };
  };
  return { received, fetchUrl };
}

const collect = (states) => (id, state) => states.push(state);

test("sends the two files as they are and forgets them", async () => {
  const { received, fetchUrl } = server(200);
  const storage = memory(), states = [];
  await createQueue(fetchUrl, storage, collect(states)).send("level;nickname;\n", config);
  assert.deepEqual(received, [{
    url: "https://letscook.francisco-a-cabelo.workers.dev/api/sessoes/" + ID, method: "PUT", levels: "level;nickname;\n", config,
  }]);
  assert.deepEqual(states, ["enviando", "enviado"]);
  assert.equal(storage.length, 0);
});

test("without internet or server keeps the newest files and sends only them later", async () => {
  const { received, fetchUrl } = server(0, 503, 429, 200);
  const storage = memory(), states = [];
  const queue = createQueue(fetchUrl, storage, collect(states));
  await queue.send("1", config);
  await queue.send("12", config);
  await queue.send("123", config);
  assert.equal(queue.state(ID), "enviando");
  assert.equal(JSON.parse(storage.getItem("letscook-envio-" + ID)).levels, "123");
  await queue.retry();
  await queue.retry(); // nothing left
  assert.deepEqual(received.map((r) => r.levels), ["1", "12", "123", "123"]);
  assert.deepEqual(states, ["enviando", "enviado"]);
  assert.equal(storage.length, 0);
});

test("files saved during a send go right after it", async () => {
  let answer;
  const received = [];
  const fetchUrl = (url, { body }) => { received.push(JSON.parse(body).levels); return new Promise((ok) => { answer = ok; }); };
  const states = [], storage = memory();
  const queue = createQueue(fetchUrl, storage, collect(states));
  const first = queue.send("1", config);
  queue.send("12", config);
  assert.deepEqual(received, ["1"]);
  answer({ status: 200 });
  await new Promise((ok) => setTimeout(ok));
  assert.deepEqual(received, ["1", "12"]);
  assert.equal(queue.state(ID), "enviando");
  answer({ status: 200 });
  await first;
  assert.equal(queue.state(ID), "enviado");
  assert.equal(storage.length, 0);
});

test("does not repeat what the server refused", async () => {
  const log = console.error;
  console.error = () => {};
  try {
    for (const status of [400, 409, 413]) {
      const { received, fetchUrl } = server(status);
      const storage = memory();
      const queue = createQueue(fetchUrl, storage, () => {});
      await queue.send("1", config);
      await queue.retry();
      assert.equal(queue.state(ID), "recusado");
      assert.equal(received.length, 1);
      assert.equal(storage.length, 0);
    }
  } finally {
    console.error = log;
  }
});

test("opening the game again sends what a closed page left", async () => {
  const storage = memory({ other: "x" });
  await createQueue(server(0).fetchUrl, storage, () => {}).send("1", config);
  const { received, fetchUrl } = server(200);
  await createQueue(fetchUrl, storage, () => {}).resume();
  assert.deepEqual(received.map((r) => r.levels), ["1"]);
  assert.deepEqual([...storage.map.keys()], ["other"]);
});

test("works without browser storage", async () => {
  const blocked = { get length() { throw new Error("no"); }, getItem() { throw new Error("no"); }, setItem() { throw new Error("no"); } };
  for (const storage of [null, blocked]) {
    const queue = createQueue(server(0, 200).fetchUrl, storage, () => {});
    await queue.resume();
    await queue.send("1", config);
    await queue.retry();
    assert.equal(queue.state(ID), "enviado");
  }
});

test("a server that never answers counts as no internet", async () => {
  let calls = 0;
  const hanging = (url, { signal }) => { calls++; return new Promise((_, no) => signal.addEventListener("abort", () => no(signal.reason))); };
  const queue = createQueue(hanging, memory(), () => {}, 10);
  await queue.send("1", config);
  await queue.retry();
  assert.equal(calls, 2);
  assert.equal(queue.state(ID), "enviando");
});

test("the questionnaire opens with the code and the start of the session", () => {
  const session = { participantCode: "K7M4QX", startedAt: "2027-02-03T14:05:09+01:00" };
  const url = "https://docs.google.com/forms/d/e/CODIGO1/viewform?usp=pp_url&entry.1=CODIGO&entry.2=INICIO";
  const link = new URL(questionnaireLink({ ...session, questionnaireUrl: url }));
  assert.equal(link.searchParams.get("entry.1"), "K7M4QX");
  assert.equal(link.searchParams.get("entry.2"), "2027-02-03T14:05:09+01:00");
  assert.match(link.pathname, /CODIGO1/);
  assert.equal(questionnaireLink(session), null);
  assert.equal(questionnaireLink({ ...session, questionnaireUrl: "javascript:alert(1)//=CODIGO" }), null);
});

test("the time has the time zone, as the server wants it", () => {
  const date = new Date(2027, 1, 3, 4, 5, 9);
  for (const [minutes, zone] of [[180, "-03:00"], [0, "+00:00"], [-330, "+05:30"], [210, "-03:30"]]) {
    date.getTimezoneOffset = () => minutes;
    assert.equal(localTime(date), "2027-02-03T04:05:09" + zone);
  }
});
