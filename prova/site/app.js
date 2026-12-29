import { ASSISTANTS, check, describe, nameOf, parse, toCode, toText } from "./protocol.js";

const GAME = "https://cfrancisco.github.io/LetCook/";
const REPOSITORY = "https://github.com/cfrancisco/letscook-configuracoes";
const FACES = [["Happy", "Feliz"], ["Confused", "Confuso"], ["Angry", "Bravo"]];

// Columns of the phases table. "path" is relative to the phase; "all" is what the row "Todas" writes.
const PHASE_COLUMNS = [
  { title: "Termina por", kind: "end" },
  { title: "Duração ou meta", unit: "s ou pontos", path: (phase) => phase.end.type === "score" ? "end.targetScore" : "end.seconds" },
  { title: "Chef", unit: "velocidade", path: () => "chefSpeed" },
  { title: "Ajudante", unit: "velocidade", path: () => "assistantSpeed", empty: "própria" },
  { title: "Novo pedido a cada", unit: "s", path: () => "orders.intervalSeconds" },
  { title: "Pedidos ao mesmo tempo", unit: "1 a 5", path: () => "orders.maxConcurrent" },
  { title: "Expira", kind: "checkbox", path: () => "expiration.enabled" },
  { title: "Prazo", unit: "s", path: () => "expiration.seconds", needsExpiration: true },
  { title: "Perde", unit: "pontos", path: () => "expiration.penalty", needsExpiration: true },
  { title: "Pontos por prato", path: () => "pointsPerPlate" },
  { title: "Bônus de rapidez", kind: "checkbox", path: () => "speedBonus", needsExpiration: true },
];
const ASSISTANT_COLUMNS = [
  { title: "Jogos", unit: "vezes que pode ser escolhido", path: (name) => "gamesPerAssistant." + name },
  { title: "Velocidade", path: (name) => "assistants." + name + ".speed" },
  { title: "Chance de dormir", unit: "%", path: (name) => "assistants." + name + ".sleepChance", percent: true },
  { title: "Tempo de corte", unit: "s", path: (name) => "assistants." + name + ".chopSeconds" },
  { title: "Rosto quando ajuda", kind: "face", path: (name) => "assistants." + name + ".helpFace" },
];

const $ = (id) => document.getElementById(id);
let defaults;           // the game's own configuration, read once
let config;             // what is being edited; may hold invalid values while typing
let published = [];     // [{ name, studyCode, configVersion }]
let changed = false;    // edited since the last download

// ---------------------------------------------------------------------------
// Paths like "phases.0.end.seconds"
// ---------------------------------------------------------------------------

const read = (source, path) => path.split(".").reduce((value, key) => value?.[key], source);

function write(path, value) {
  const keys = path.split(".");
  const last = keys.pop();
  keys.reduce((target, key) => target[key], config)[last] = value;
}

const defaultAt = (path) => path.startsWith("phases.")
  // Every phase of the default is the same, and the session may have more phases than it.
  ? read(defaults, path.replace(/^phases\.\d+/, "phases.0"))
  : read(defaults, path);

// ---------------------------------------------------------------------------
// Building the tables
// ---------------------------------------------------------------------------

function element(tag, properties = {}, ...children) {
  const node = Object.assign(document.createElement(tag), properties);
  node.append(...children);
  return node;
}

function headerRow(first, columns) {
  return element("thead", {}, element("tr", {}, element("th", { scope: "col", textContent: first }),
    ...columns.map((column) => element("th", { scope: "col" }, column.title,
      ...(column.unit ? [element("small", { textContent: column.unit })] : [])))));
}

function input(column, path, label) {
  let node;
  if (column.kind === "face") {
    node = element("select", {}, ...FACES.map(([value, text]) => element("option", { value, textContent: text })));
  } else if (column.kind === "end") {
    node = element("select", {}, element("option", { value: "time", textContent: "tempo" }),
      element("option", { value: "score", textContent: "pontos" }));
  } else if (column.kind === "checkbox") {
    node = element("input", { type: "checkbox" });
  } else {
    node = element("input", { type: "text", inputMode: "decimal", autocomplete: "off", placeholder: column.empty ?? "" });
    node.dataset.number = column.percent ? "percent" : "";
  }
  node.dataset.path = path;
  node.setAttribute("aria-label", label);
  return node;
}

function buildAssistants() {
  $("assistants").replaceChildren(headerRow("Nome", ASSISTANT_COLUMNS), element("tbody", {},
    ...ASSISTANTS.map((name) => element("tr", {}, element("th", { scope: "row", textContent: name }),
      ...ASSISTANT_COLUMNS.map((column) => element("td", {}, input(column, column.path(name), name + ", " + column.title)))))));
}

function buildPhases() {
  const row = (label, path, phase) => {
    const line = element("tr", {}, element("th", { scope: "row", textContent: label }));
    for (const column of PHASE_COLUMNS) {
      const field = column.kind === "end" ? "end.type" : column.path(phase);
      const cell = element("td", {}, input(column, path + "." + field, label + ", " + column.title));
      if (column.needsExpiration) cell.dataset.expiration = path;
      line.append(cell);
    }
    return line;
  };
  const all = element("tr", { className: "all" }, element("th", { scope: "row", textContent: "Todas" }));
  PHASE_COLUMNS.forEach((column, i) => {
    const node = input(column, "", "Todas as fases, " + column.title);
    delete node.dataset.path;
    node.dataset.all = i;
    if (node.tagName === "SELECT") node.prepend(element("option", { value: "", textContent: "vários", disabled: true, hidden: true }));
    all.append(element("td", {}, node));
  });
  $("phases").replaceChildren(headerRow("Fase", PHASE_COLUMNS), element("tbody", {},
    row("Treino", "training", config.training), all,
    ...config.phases.map((phase, i) => row(String(i + 1), "phases." + i, phase))));
}

// ---------------------------------------------------------------------------
// Showing the values
// ---------------------------------------------------------------------------

function show(node, value) {
  if (node.type === "checkbox") node.checked = value === true;
  else if (!("number" in node.dataset)) node.value = value ?? "";
  // Don't fight the typing, and keep on the screen what was typed and isn't a number.
  else if (node === document.activeElement || Number.isNaN(value)) return;
  else node.value = showNumber(node.dataset.number === "percent" && typeof value === "number" ? Number((value * 100).toFixed(4)) : value);
}

const showNumber = (value) => String(value ?? "").replace(".", ",");

function refresh() {
  for (const node of document.querySelectorAll("[data-path]")) {
    const value = read(config, node.dataset.path);
    show(node, value);
    if (node.closest("table")) node.parentElement.classList.toggle("changed", value !== defaultAt(node.dataset.path));
  }
  for (const node of document.querySelectorAll("[data-all]")) {
    const column = PHASE_COLUMNS[node.dataset.all];
    const values = config.phases.map((phase) => column.kind === "end" ? phase.end.type : read(phase, column.path(phase)));
    // 60 seconds and 60 points are not the same thing.
    const same = values.every((value) => value === values[0]) &&
      (column.kind === "end" || new Set(config.phases.map((phase) => column.path(phase))).size === 1);
    if (node.type === "checkbox") node.indeterminate = !same;
    else if ("number" in node.dataset) node.placeholder = same ? column.empty ?? "" : "vários";
    show(node, same ? values[0] : undefined);
  }
  for (const cell of document.querySelectorAll("[data-expiration]")) {
    cell.classList.toggle("unused", read(config, cell.dataset.expiration).expiration.enabled !== true);
  }
  if ($("phase-count") !== document.activeElement) $("phase-count").value = config.phases.length;
  refreshTicket();
}

function refreshTicket() {
  const { problems, warnings } = check(config);
  for (const problem of problems) if (problem.path === "studyCode") problem.message = "escreva um nome";
  if (config.configVersion === 0) {
    problems.push({ path: "configVersion", label: describe("configVersion"), message: "comece do 1; o 0 é o padrão do jogo" });
  }
  const name = config.studyCode ? nameOf(config) : "";
  $("file-name").textContent = name ? name + ".json" : "sem nome";
  if (published.some((item) => item.name === name)) {
    warnings.unshift("Já existe uma configuração publicada com este nome. Use outro número, para não misturar resultados.");
  }

  for (const node of document.querySelectorAll("[aria-invalid]")) node.removeAttribute("aria-invalid");
  for (const { path } of problems) {
    const fields = path === "gamesPerAssistant"
      ? document.querySelectorAll('[data-path^="gamesPerAssistant."]') : [fieldOf(path)].filter(Boolean);
    for (const field of fields) field.setAttribute("aria-invalid", "true");
  }

  const byTime = [config.training, ...config.phases].filter((phase) => phase.end.type === "time");
  const byScore = config.phases.length + 1 - byTime.length;
  const seconds = byTime.reduce((total, phase) => total + (Number(phase.end.seconds) || 0), 0);
  const games = ASSISTANTS.reduce((total, assistant) => total + (Number(config.gamesPerAssistant[assistant]) || 0), 0);
  $("summary").replaceChildren(...[
    ["Fases", "treino + " + config.phases.length],
    ["Tempo jogando", duration(seconds) + (byScore ? " + " + byScore + " por pontos" : "")],
    ["Jogos", games + " de " + config.phases.length],
  ].flatMap(([term, text]) => [element("dt", { textContent: term }), element("dd", { textContent: text })]));

  const list = (className, title, items) => items.length
    ? [element("div", { className }, element("p", { textContent: title }), element("ul", {}, ...items))] : [];
  $("checks").replaceChildren(
    ...(problems.length ? [] : [element("p", { className: "ok", textContent: "Tudo certo para o jogo." })]),
    ...list("problems", problems.length === 1 ? "Falta corrigir 1 coisa" : "Falta corrigir " + problems.length + " coisas",
      problems.map((problem) => {
        const button = element("button", { type: "button" }, element("b", { textContent: problem.label }), ": " + problem.message);
        button.addEventListener("click", () => fieldOf(problem.path)?.focus());
        return element("li", {}, button);
      })),
    ...list("warnings", "Vale conferir", grouped(warnings).map((text) => element("li", { textContent: text }))));
  $("download").disabled = problems.length > 0;
}

/** "Fase 1: x" and "Fase 2: x" become "Fases 1, 2: x". */
function grouped(warnings) {
  const phases = new Map();
  for (const text of warnings) {
    const [, number, message] = text.match(/^Fase (\d+): (.*)$/) ?? [null, null, text];
    phases.set(message, [...(phases.get(message) ?? []), ...(number ? [number] : [])]);
  }
  return [...phases].map(([message, numbers]) => numbers.length === 0 ? message
    : (numbers.length === 1 ? "Fase " : "Fases ") + numbers.join(", ") + ": " + message);
}

function fieldOf(path) {
  if (path === "studyCode") return $("author");
  if (path === "gamesPerAssistant") path = "gamesPerAssistant.Ana";
  if (path === "phases") return $("phase-count");
  return document.querySelector('[data-path="' + path + '"]');
}

function duration(seconds) {
  const minutes = Math.floor(seconds / 60);
  const rest = Math.round(seconds % 60);
  return (minutes ? minutes + " min" : "") + (minutes && rest ? " " : "") + (rest || !minutes ? rest + " s" : "");
}

// ---------------------------------------------------------------------------
// Editing
// ---------------------------------------------------------------------------

/** What was typed. Text that isn't a number stays invalid, so that the check reports it. */
function valueOf(node) {
  if (node.type === "checkbox") return node.checked;
  if (!("number" in node.dataset)) return node.value;
  const text = node.value.trim();
  if (text === "") return null;
  // Not a number field of the browser: with some languages it reads "4,5" as 45.
  const value = /^-?\d+([.,]\d+)?$/.test(text) ? Number(text.replace(",", ".")) : NaN;
  return node.dataset.number === "percent" ? Number((value / 100).toPrecision(12)) : value;
}

function setEndType(phase, type) {
  if (phase.end.type === type) return;
  phase.end = type === "score"
    ? { type, targetScore: 5 * (phase.pointsPerPlate || defaults.phases[0].pointsPerPlate) }
    : { type, seconds: defaults.phases[0].end.seconds };
}

function onEdit(event) {
  const node = event.target;
  if (!config) return;
  if (node.id === "author") {
    config.studyCode = toCode(node.value);
  } else if (node.id === "phase-count") {
    const count = valueOf(node);
    if (!Number.isInteger(count) || count < 1 || count > 50) return;
    while (config.phases.length > count) config.phases.pop();
    while (config.phases.length < count) {
      const next = structuredClone(config.phases.at(-1));
      next.index = config.phases.length + 1;
      config.phases.push(next);
    }
    buildPhases();
  } else if (node.dataset.all !== undefined) {
    const column = PHASE_COLUMNS[node.dataset.all];
    const value = valueOf(node);
    config.phases.forEach((phase, i) => {
      if (column.kind === "end") setEndType(phase, value);
      else write("phases." + i + "." + column.path(phase), value);
    });
    if (column.kind === "end") rebuildPhases('[data-all="' + node.dataset.all + '"]');
  } else if (node.dataset.path?.endsWith("end.type")) {
    setEndType(read(config, node.dataset.path.replace(/\.end\.type$/, "")), node.value);
    rebuildPhases('[data-path="' + node.dataset.path + '"]');
  } else if (node.dataset.path) {
    write(node.dataset.path, valueOf(node));
  } else {
    return;
  }
  changed = true;
  $("next-steps").hidden = true;
  refresh();
}

/** The end column changes what the next one writes, so the rows are built again. */
function rebuildPhases(focused) {
  buildPhases();
  $("phases").querySelector(focused)?.focus();
}

function edit(source, { author = "", version = 1 } = {}) {
  config = structuredClone(source);
  config.studyCode = toCode(author);
  config.configVersion = version;
  $("author").value = author;
  $("file-problems").hidden = true;
  $("next-steps").hidden = true;
  changed = false;
  buildPhases();
  refresh();
}

const nextVersion = (code) =>
  Math.max(0, ...published.filter((item) => item.studyCode === code).map((item) => item.configVersion)) + 1;

const canDiscard = () => !changed || confirm("Descartar o que você mudou e ainda não baixou?");

// ---------------------------------------------------------------------------
// Published configurations
// ---------------------------------------------------------------------------

const gameLink = (name) => name ? GAME + "?config=" + encodeURIComponent(name) : GAME;

async function fetchJson(address) {
  const response = await fetch(address, { cache: "no-cache" });
  if (!response.ok) throw new Error("HTTP " + response.status);
  return parse(await response.text());
}

async function loadPublished() {
  let failed = false;
  try {
    published = await fetchJson("configuracoes/lista.json");
  } catch (error) {
    console.error("lista.json", error);
    failed = true;
  }
  $("published").replaceChildren(element("option", { value: "", textContent: "Padrão do jogo" }),
    ...published.map((item) => element("option", { value: item.name, textContent: item.name })));
  $("published-hint").textContent = failed
    ? "Não consegui carregar a lista de configurações publicadas. Recarregue a página para tentar de novo."
    : "O link já abre o jogo com a configuração escolhida.";
  showLink();
}

function showLink() {
  $("play").href = gameLink($("published").value);
}

function toast(text) {
  const node = $("toast");
  node.textContent = text;
  node.hidden = false;
  clearTimeout(toast.timer);
  toast.timer = setTimeout(() => { node.hidden = true; }, 4000);
}

// ---------------------------------------------------------------------------
// Buttons
// ---------------------------------------------------------------------------

function connect() {
  document.addEventListener("input", onEdit);
  $("published").addEventListener("change", showLink);
  $("upload").href = REPOSITORY + "/upload/master/configuracoes";

  $("copy-link").addEventListener("click", async () => {
    const link = gameLink($("published").value);
    try {
      await navigator.clipboard.writeText(link);
      toast("Link copiado.");
    } catch {
      prompt("Copie o link:", link);
    }
  });

  $("use-as-base").addEventListener("click", async () => {
    const name = $("published").value;
    if (!canDiscard()) return;
    if (!name) return edit(defaults);
    try {
      const source = await fetchJson("configuracoes/" + name + ".json");
      edit(source, { author: source.studyCode, version: nextVersion(source.studyCode) });
      toast("Valores copiados, com um número novo.");
    } catch (error) {
      console.error(name, error);
      toast("Não consegui abrir essa configuração. Tente de novo.");
    }
  });

  $("open-file").addEventListener("change", async (event) => {
    const file = event.target.files[0];
    event.target.value = ""; // so that the same file can be opened again
    if (!file || !canDiscard()) return;
    try {
      const source = parse(await file.text());
      // Wrong values can be fixed in the form; a missing or unknown field can't.
      const problems = check(source).problems.filter((problem) => problem.structural);
      if (problems.length) throw new Error(problems.map((problem) => problem.label + ": " + problem.message).join("\n"));
      edit(source, { author: source.studyCode, version: source.configVersion });
    } catch (error) {
      $("file-problems").textContent = "Não dá para abrir " + file.name + ".\n" + error.message;
      $("file-problems").hidden = false;
    }
  });

  $("download").addEventListener("click", () => {
    const address = URL.createObjectURL(new Blob([toText(config)], { type: "application/json" }));
    element("a", { href: address, download: nameOf(config) + ".json" }).click();
    setTimeout(() => URL.revokeObjectURL(address), 1000);
    changed = false;
    $("next-steps").hidden = false;
  });

  $("restart").addEventListener("click", () => { if (canDiscard()) edit(defaults); });
  addEventListener("beforeunload", (event) => { if (changed) event.preventDefault(); });
}

async function start() {
  connect();
  try {
    defaults = await fetchJson("padrao.json");
  } catch (error) {
    console.error("padrao.json", error);
    $("file-problems").textContent = "Não consegui carregar os valores padrão. Recarregue a página para tentar de novo.";
    $("file-problems").hidden = false;
    $("download").disabled = true;
    return;
  }
  buildAssistants();
  edit(defaults);
  await loadPublished();
  refresh();
}

start();
