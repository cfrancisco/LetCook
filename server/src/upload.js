// What the game sends, checked before anything is stored. See contracts/servidor.md.

export const MAX_BYTES = 1024 * 1024;

const SESSION_ID = /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/;
const CODE = /^[2-9A-HJ-NP-Z]{6}$/;
const CONFIG_NAME = /^(?=.{1,100}$)[a-z0-9]+(-[a-z0-9]+)*$/; // same rule as config-link.js
const VERSION = /^[\w.-]{1,40}$/;
const DATE_TIME = /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(Z|[+-]\d\d:\d\d)$/;
const CSV_START = "level;nickname;";

/** The file isn't the game's. The message goes to whoever is testing, never to the participant. */
export class InvalidUpload extends Error {}

/**
 * The row of a session, from the text of its two files.
 * The config arrives as text, and is stored as it came, so the download is equal to the game's file.
 */
export function readUpload(sessionId, body) {
  check(SESSION_ID.test(sessionId), "sessionId");
  check(isObject(body), "envio");
  const { levels, config: configText } = body;
  check(isText(levels) && levels.startsWith(CSV_START), "levels");
  check(isText(configText), "config");

  const config = parse(configText);
  check(isObject(config), "config");
  check(config.sessionId === sessionId, "sessionId do config");
  check(matches(CODE, config.participantCode), "participantCode");
  check(config.linkConfig === null || matches(CONFIG_NAME, config.linkConfig), "linkConfig");
  check(matches(VERSION, config.gameVersion), "gameVersion");
  check(typeof config.test === "boolean", "test");
  check(typeof config.complete === "boolean", "complete");
  check(isDateTime(config.startedAt), "startedAt");
  check(config.endedAt === null || isDateTime(config.endedAt), "endedAt");
  check(Array.isArray(config.played), "played");
  const levelsPlayed = config.played.map((phase) => phase?.level);
  check(levelsPlayed.every((level) => Number.isInteger(level) && level >= 0 && level <= 1000), "played");

  return {
    sessionId,
    participantCode: config.participantCode,
    linkConfig: config.linkConfig,
    gameVersion: config.gameVersion,
    test: config.test,
    complete: config.complete,
    lastLevel: levelsPlayed.length ? Math.max(...levelsPlayed) : null,
    startedAt: config.startedAt,
    endedAt: config.endedAt,
    levels,
    config: configText,
  };
}

function check(condition, what) {
  if (!condition) throw new InvalidUpload("Não é um arquivo do jogo: " + what + ".");
}

function parse(text) {
  try {
    return JSON.parse(text);
  } catch {
    throw new InvalidUpload("Não é um arquivo do jogo: config.");
  }
}

const isObject = (value) => typeof value === "object" && value !== null && !Array.isArray(value);
// SQLite measures a text only up to a NUL, and the game never writes one.
const isText = (value) => typeof value === "string" && value !== "" && !value.includes("\0");
const matches = (pattern, value) => typeof value === "string" && pattern.test(value);
const isDateTime = (value) => matches(DATE_TIME, value) && !Number.isNaN(Date.parse(value));
