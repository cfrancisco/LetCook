// Which configuration this session plays. The link may carry its name:
//   .../LetCook/?config=configuracao-adriana-1
// The file is downloaded here, before the game itself, and the game reads it through
// ConfigFromPage.jslib. Without a name in the link, the game uses the file embedded in the build.
// A name that can't be loaded stops everything: it is never replaced by the default.
//
// "?config=rascunho" is the draft that a researcher is editing in the configuration page. It is not on
// the server: the page leaves it in the localStorage that both pages share, because both are in
// cfrancisco.github.io. So the link only works in the browser of who is editing.
(function (root) {
  // The results server (server/), where the configuration page publishes.
  var CONFIGS_URL = "https://letscook.francisco-a-cabelo.workers.dev/api/configuracoes/";
  var TIMEOUT_MS = 30000;

  // Same name as ProtocolSession.cs and same key as site/draft.js, in the configuration page. A
  // published name starts with "configuracao-", so it can never be this one.
  var DRAFT = "rascunho";
  var DRAFT_KEY = "letscook-rascunho";

  // Same key as ProtocolLink.cs. Null when the link has no configuration.
  function nameIn(search) {
    var names = new URLSearchParams(search).getAll("config");
    if (names.length === 0) return null;
    if (names.length > 1) throw new Error("O link tem mais de uma configuração.");
    if (!/^[a-z0-9]+(-[a-z0-9]+)*$/.test(names[0])) {
      throw new Error("O nome da configuração no link está incompleto ou errado.");
    }
    return names[0];
  }

  // The draft as the page left it: { name, text, savedAt }. Each click on the button of the page
  // replaces the one before it.
  function readDraft() {
    var draft;
    try {
      draft = JSON.parse(root.localStorage.getItem(DRAFT_KEY));
    } catch (error) { /* blocked by the browser, or not written by the page */ }
    if (!draft || typeof draft.text !== "string" || !draft.text.trim()) {
      throw new Error("Este link abre um rascunho, que só existe no navegador de quem está montando a configuração. " +
        "Se é você, clique em “Testar antes de publicar” na página de configurações.");
    }
    return { name: DRAFT, text: draft.text, savedAt: dayAndTime(new Date(draft.savedAt)) };
  }

  // "01/01 às 21:32", in the time of the computer. Empty for an invalid date.
  function dayAndTime(date) {
    if (isNaN(date)) return "";
    var two = function (number) { return String(number).padStart(2, "0"); };
    return two(date.getDate()) + "/" + two(date.getMonth() + 1) + " às " + two(date.getHours()) + ":" + two(date.getMinutes());
  }

  // Resolves to { name, text }, both null without a name in the link; a draft also has savedAt.
  // Rejects with a message in Portuguese, shown to the participant and the researcher.
  function load(search, fetchFile, timeoutMs) {
    var name;
    try {
      name = nameIn(search);
    } catch (error) {
      return Promise.reject(error);
    }
    if (name === null) return Promise.resolve({ name: null, text: null });
    if (name === DRAFT) return new Promise(function (resolve) { resolve(readDraft()); });

    var offline = function () {
      throw new Error("Não foi possível baixar a configuração " + name + ". Verifique a internet.");
    };
    var controller = new AbortController();
    var timer = setTimeout(function () { controller.abort(); }, timeoutMs || TIMEOUT_MS);
    return fetchFile(CONFIGS_URL + name, { cache: "no-cache", signal: controller.signal })
      .then(function (response) {
        if (response.status === 404) throw new Error("A configuração " + name + " não foi encontrada.");
        if (!response.ok) throw new Error("O servidor não entregou a configuração " + name + " (erro " + response.status + ").");
        return response.text().catch(offline);
      }, offline)
      .then(function (text) {
        if (!text.trim()) throw new Error("O arquivo da configuração " + name + " está vazio.");
        return { name: name, text: text };
      })
      .finally(function () { clearTimeout(timer); });
  }

  // Shown under the progress bar while the game opens. Empty without a configuration in the link;
  // a wrong name is explained by load.
  function loadingMessage(search) {
    try {
      var name = nameIn(search);
      if (name === DRAFT) return "Carregando o rascunho…";
      return name === null ? "" : "Carregando a configuração " + name.replace(/^configuracao-/, "") + "…";
    } catch (error) {
      return "";
    }
  }

  root.letsCookConfigLink = { nameIn: nameIn, load: load, loadingMessage: loadingMessage };
})(typeof window !== "undefined" ? window : globalThis);
