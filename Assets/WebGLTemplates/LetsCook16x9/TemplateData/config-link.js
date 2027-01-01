// Which configuration this session plays. The link may carry its name:
//   .../LetCook/?config=configuracao-adriana-1
// The file is downloaded here, before the game itself, and the game reads it through
// ConfigFromPage.jslib. Without a name in the link, the game uses the file embedded in the build.
// A name that can't be loaded stops everything: it is never replaced by the default.
(function (root) {
  // Repository cfrancisco/letscook-configuracoes. Change here when the files move to a server.
  var CONFIGS_URL = "https://cfrancisco.github.io/letscook-configuracoes/configuracoes/";
  var TIMEOUT_MS = 30000;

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

  // Resolves to { name, text }, both null without a name in the link. Rejects with a message in
  // Portuguese, shown to the participant and the researcher.
  function load(search, fetchFile, timeoutMs) {
    var name;
    try {
      name = nameIn(search);
    } catch (error) {
      return Promise.reject(error);
    }
    if (name === null) return Promise.resolve({ name: null, text: null });

    var offline = function () {
      throw new Error("Não foi possível baixar a configuração " + name + ". Verifique a internet.");
    };
    var controller = new AbortController();
    var timer = setTimeout(function () { controller.abort(); }, timeoutMs || TIMEOUT_MS);
    return fetchFile(CONFIGS_URL + name + ".json", { cache: "no-cache", signal: controller.signal })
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
      return name === null ? "" : "Carregando a configuração " + name.replace(/^configuracao-/, "") + "…";
    } catch (error) {
      return "";
    }
  }

  root.letsCookConfigLink = { nameIn: nameIn, load: load, loadingMessage: loadingMessage };
})(typeof window !== "undefined" ? window : globalThis);
