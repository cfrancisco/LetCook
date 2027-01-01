import { DEFAULT_CONFIG, filesOf } from "./files.js";
import { zip } from "./zip.js";

const $ = (id) => document.getElementById(id);
const AT_ONCE = 6; // sessions downloaded at the same time

// Only in memory: reloading the page asks for the password again.
let password = "";
let user = null;
let sessions = [];
let showTests = false;

/** Calls the server. Throws an Error with a message for the person. */
async function call(method, path, body) {
  let response;
  try {
    response = await fetch("/api/" + path, {
      method,
      headers: { Authorization: "Bearer " + encodeURIComponent(password) },
      body: body && JSON.stringify(body),
    });
  } catch {
    throw new Error("Não consegui falar com o servidor. Verifique a internet e tente de novo.");
  }
  if (response.status === 204) return null;
  const answer = await response.json().catch(() => null);
  if (response.ok && answer) return answer;
  const message = answer?.erro ?? "O servidor não conseguiu responder agora. Tente de novo mais tarde.";
  throw Object.assign(new Error(message), { status: response.status, answer });
}

// ---- Entering and leaving

$("login-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  password = $("password").value.trim();
  showError("login-error", "");
  try {
    await load();
  } catch (error) {
    password = "";
    const ownerHint = error.status === 401 && !error.answer.ownerPasswordReady
      ? " A senha do responsável ainda não foi definida na Cloudflare, ou tem menos de 16 caracteres." : "";
    showError("login-error", error.message + ownerHint);
    return;
  }
  $("password").value = "";
  $("login").hidden = true;
  $("results").hidden = false;
});

$("leave").addEventListener("click", () => location.reload());

async function load() {
  const answer = await call("GET", "sessoes");
  user = answer.user;
  sessions = answer.sessions;
  const isOwner = user.role === "responsavel";
  $("who").textContent = isOwner ? "Responsável" : user.name;
  for (const element of document.querySelectorAll(".owner")) element.hidden = !isOwner;
  render();
  if (isOwner) await loadResearchers();
}

// ---- Sessions

const inTab = () => sessions.filter(({ test }) => test === showTests);
const configOf = ({ linkConfig }) => linkConfig ?? DEFAULT_CONFIG;

function shown() {
  const config = $("config-filter").value;
  return inTab().filter((session) => !config || configOf(session) === config);
}

function render() {
  const tests = sessions.filter(({ test }) => test).length;
  $("tab-study").textContent = "Coleta (" + (sessions.length - tests) + ")";
  $("tab-test").textContent = "Testes (" + tests + ")";
  $("tab-study").setAttribute("aria-pressed", String(!showTests));
  $("tab-test").setAttribute("aria-pressed", String(showTests));
  $("tab-hint").textContent = showTests
    ? "Sessões abertas pelo link de teste. Não são dados da pesquisa."
    : "Sessões abertas pelo link do participante.";

  const filter = $("config-filter");
  const chosen = filter.value;
  const configs = [...new Set(inTab().map(configOf))].sort();
  filter.replaceChildren(new Option("Todas", ""), ...configs.map((config) => new Option(config, config)));
  filter.value = configs.includes(chosen) ? chosen : "";
  renderTable();
}

function renderTable() {
  const list = shown();
  $("sessions").replaceChildren(...list.map(row));
  $("empty").hidden = list.length > 0;
  $("empty").textContent = showTests ? "Nenhuma sessão de teste ainda." : "Nenhuma sessão da coleta ainda.";
  $("download").textContent = "Baixar tudo (" + list.length + ")";
  $("download").disabled = list.length === 0;
}

function row(session) {
  const line = document.createElement("tr");
  const code = element("th", session.participantCode);
  code.scope = "row";
  const state = element("td", "");
  state.append(element("span", session.complete ? "Terminou" : "Incompleta", session.complete ? "complete" : "incomplete"));
  line.append(code, element("td", configOf(session)), element("td", clock(session.startedAt), "time"),
    element("td", session.endedAt ? clock(session.endedAt) : "–", "time"), element("td", phase(session.lastLevel)), state);
  if (user.role === "responsavel") {
    const cell = element("td", "");
    cell.append(textButton("Apagar", "Apagar a sessão " + session.participantCode, () => remove(session)));
    line.append(cell);
  }
  return line;
}

// The clock the participant saw, as written: no conversion to the time zone of whoever reads.
function clock(dateTime) {
  const [, year, month, day, time] = /^(\d+)-(\d+)-(\d+)T([\d:]+)/.exec(dateTime);
  return day + "/" + month + "/" + year + " " + time;
}

function phase(level) {
  if (level === null) return "Antes do treino";
  return level === 0 ? "Treino" : "Fase " + level;
}

for (const [id, tests] of [["tab-study", false], ["tab-test", true]]) {
  $(id).addEventListener("click", () => {
    showTests = tests;
    $("download-status").textContent = "";
    render();
  });
}
$("config-filter").addEventListener("change", renderTable);
$("refresh").addEventListener("click", async () => {
  try {
    await load();
    toast("Lista atualizada.");
  } catch (error) {
    toast(error.message);
  }
});

async function remove(session) {
  const yes = await confirm("Apagar a sessão " + session.participantCode + "?",
    "Os dois arquivos dela saem do servidor para todos os pesquisadores. Esta página não desfaz.", "Apagar");
  if (!yes) return;
  await attempt(() => call("DELETE", "sessoes/" + session.sessionId), "Sessão apagada.");
}

$("download").addEventListener("click", async () => {
  const list = shown();
  const status = $("download-status");
  const name = ["letscook", showTests ? "testes" : "coleta", $("config-filter").value].filter(Boolean).join("_");
  $("download").disabled = true;
  try {
    const complete = await downloadEach(list, (done) => {
      status.textContent = "Baixando " + done + " de " + list.length + "…";
    });
    saveFile(name + ".zip", new Blob(zip(filesOf(complete)), { type: "application/zip" }));
    status.textContent = list.length === 1 ? "Pronto: 1 sessão." : "Pronto: " + list.length + " sessões.";
  } catch (error) {
    // Never a .zip with sessions missing.
    status.textContent = "Nada foi baixado. " + error.message;
  }
  $("download").disabled = false;
});

async function downloadEach(list, progress) {
  const complete = [];
  let next = 0;
  let done = 0;
  progress(0);
  async function worker() {
    while (next < list.length) {
      const index = next++;
      complete[index] = await call("GET", "sessoes/" + list[index].sessionId);
      progress(++done);
    }
  }
  await Promise.all(Array.from({ length: AT_ONCE }, worker));
  return complete;
}

function saveFile(name, blob) {
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 60000);
}

// ---- Researchers, only for the owner

async function loadResearchers() {
  const { researchers } = await call("GET", "pesquisadores");
  $("researchers").replaceChildren(...researchers.map((person) => {
    const item = element("li", "", person.disabledAt ? "off" : "");
    item.append(element("span", person.disabledAt ? person.nome + " (desligado)" : person.nome, "name"));
    item.append(textButton("Gerar outra senha", "Gerar outra senha para " + person.nome, () => renew(person)));
    if (!person.disabledAt) item.append(textButton("Desligar", "Desligar " + person.nome, () => disable(person)));
    return item;
  }));
}

$("new-researcher").addEventListener("submit", async (event) => {
  event.preventDefault();
  showError("researcher-error", "");
  try {
    showPassword(await call("POST", "pesquisadores", { nome: $("researcher-name").value }));
    $("researcher-name").value = "";
    await loadResearchers();
  } catch (error) {
    showError("researcher-error", error.message);
  }
});

async function renew({ nome, disabledAt }) {
  const text = disabledAt ? "Essa pessoa volta a ver os resultados." : "A senha atual para de valer na hora.";
  if (!await confirm("Gerar outra senha para " + nome + "?", text, "Gerar")) return;
  await attempt(async () => showPassword(await call("POST", "pesquisadores/" + encodeURIComponent(nome) + "/senha")));
}

async function disable({ nome }) {
  if (!await confirm("Desligar " + nome + "?", "A senha para de valer na hora. Você pode gerar outra depois.", "Desligar")) return;
  await attempt(() => call("DELETE", "pesquisadores/" + encodeURIComponent(nome)), nome + " não entra mais.");
}

function showPassword({ nome, senha }) {
  $("new-password-name").textContent = nome;
  $("new-password-value").textContent = senha;
  $("new-password").hidden = false;
  $("new-password").scrollIntoView({ block: "nearest" });
}

$("hide-password").addEventListener("click", () => {
  $("new-password-value").textContent = "";
  $("new-password").hidden = true;
});

$("copy-message").addEventListener("click", async () => {
  const text = "Resultados do Let's Cook\nEndereço: " + location.origin + "\nSua senha: " +
    $("new-password-value").textContent + "\n\nA senha é só sua. Se perder, me peça outra.";
  try {
    await navigator.clipboard.writeText(text);
    toast("Copiado. Cole no e-mail.");
  } catch {
    toast("Não consegui copiar. Selecione a senha e copie à mão.");
  }
});

// ---- Small pieces

async function attempt(action, success) {
  try {
    await action();
    await load();
    if (success) toast(success);
  } catch (error) {
    toast(error.message);
  }
}

function confirm(title, text, yes) {
  const dialog = $("confirm");
  $("confirm-title").textContent = title;
  $("confirm-text").textContent = text;
  $("confirm-yes").textContent = yes;
  dialog.returnValue = "no";
  dialog.showModal();
  return new Promise((resolve) => {
    dialog.addEventListener("close", () => resolve(dialog.returnValue === "yes"), { once: true });
  });
}

function element(tag, text, className) {
  const created = document.createElement(tag);
  created.textContent = text;
  if (className) created.className = className;
  return created;
}

function textButton(text, label, action) {
  const button = element("button", text, "text");
  button.type = "button";
  button.setAttribute("aria-label", label);
  button.addEventListener("click", action);
  return button;
}

function showError(id, message) {
  $(id).textContent = message;
  $(id).hidden = !message;
}

let toastTimer;
function toast(message) {
  $("toast").textContent = message;
  $("toast").hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { $("toast").hidden = true; }, 5000);
}
