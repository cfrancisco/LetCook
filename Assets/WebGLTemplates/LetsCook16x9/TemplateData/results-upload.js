// Sends the two files of each session to the results server (server/), and shows the participant
// the code of the session. Called by ResultsUpload.jslib. Contract: contracts/servidor.md.
// What was not sent yet waits in the browser, also after the page is closed. The server never stops
// the game: the files are still downloaded at the end, as always.
(function (root) {
  var SERVER = "https://letscook.francisco-a-cabelo.workers.dev/api/sessoes/";
  var WAITING = "letscook-envio-"; // + sessionId: in localStorage only until the server has it
  var RETRY_MS = 30000;
  var REFUSED = [400, 409, 413]; // sending the same files again would not help

  // storage may be null (blocked by the browser): then it only works while the page is open.
  // onChange(sessionId, state) gets "enviando", "enviado" or "recusado".
  function createQueue(fetchUrl, storage, onChange, timeoutMs) {
    var bodies = {}; // the newest files of each session still to be sent
    var busy = {};
    var states = {};

    function keep(id, body) {
      bodies[id] = body;
      try { if (storage) storage.setItem(WAITING + id, body); } catch (error) { /* full or blocked */ }
    }

    function forget(id, body) {
      delete bodies[id];
      // Another tab may have put a newer file there.
      try { if (storage && storage.getItem(WAITING + id) === body) storage.removeItem(WAITING + id); } catch (error) { /* blocked */ }
    }

    function change(id, state) {
      if (states[id] === state) return;
      states[id] = state;
      onChange(id, state);
    }

    function attempt(id) {
      if (busy[id] || !(id in bodies)) return Promise.resolve();
      busy[id] = true;
      var body = bodies[id];
      var controller = new AbortController();
      var timer = setTimeout(function () { controller.abort(); }, timeoutMs || RETRY_MS);
      return fetchUrl(SERVER + id, {
        method: "PUT", headers: { "Content-Type": "application/json" }, body: body, signal: controller.signal
      }).then(function (response) { return response.status; }, function () { return 0; }).then(function (status) {
        clearTimeout(timer);
        busy[id] = false;
        if (status !== 200 && REFUSED.indexOf(status) < 0) return; // stays for the next attempt
        if (bodies[id] !== body) return attempt(id); // the game saved again meanwhile
        if (status !== 200) console.error("[Results] The server refused session " + id + " (" + status + ").");
        forget(id, body);
        change(id, status === 200 ? "enviado" : "recusado");
      });
    }

    function retry() {
      return Promise.all(Object.keys(bodies).map(attempt));
    }

    return {
      send: function (levels, config) {
        var id = JSON.parse(config).sessionId;
        keep(id, JSON.stringify({ levels: levels, config: config }));
        change(id, "enviando");
        return retry();
      },
      // What a closed page left behind.
      resume: function () {
        try {
          for (var i = 0; storage && i < storage.length; i++) {
            var key = storage.key(i);
            if (key.indexOf(WAITING) === 0) bodies[key.slice(WAITING.length)] = storage.getItem(key);
          }
        } catch (error) { /* blocked */ }
        return retry();
      },
      retry: retry,
      state: function (id) { return states[id]; }
    };
  }

  // The link of the questionnaire with the two answers of this session, or null without one.
  // The game already refused a configuration with any other kind of link (ProtocolReader.cs).
  function questionnaireLink(config) {
    var url = config.questionnaireUrl;
    if (!url || url.indexOf("https://docs.google.com/forms/") !== 0) return null;
    return url
      .replace(/(=)CODIGO(?=&|$)/, "$1" + encodeURIComponent(config.participantCode))
      .replace(/(=)INICIO(?=&|$)/, "$1" + encodeURIComponent(config.startedAt));
  }

  // 2027-02-03T14:05:09-03:00, in the time zone of the computer.
  function localTime(date) {
    var two = function (number) { return String(Math.floor(Math.abs(number))).padStart(2, "0"); };
    var offset = -date.getTimezoneOffset();
    return date.getFullYear() + "-" + two(date.getMonth() + 1) + "-" + two(date.getDate()) +
      "T" + two(date.getHours()) + ":" + two(date.getMinutes()) + ":" + two(date.getSeconds()) +
      (offset < 0 ? "-" : "+") + two(offset / 60) + ":" + two(offset % 60);
  }

  // ---------------------------------------------------------------- the panel over the game

  var SENDING = "Enviando suas respostas, não feche esta página.";
  var SENT = "Suas respostas foram enviadas.";
  var NOT_SENT = "Não conseguimos enviar suas respostas. Mande ao pesquisador os dois arquivos que acabaram de ser " +
    "baixados neste computador, com os finais _levels.csv e _config.json.";

  function createPanel(document, queue) {
    var part = function (name) { return document.querySelector("#results-" + name); };
    var panel = part("panel");
    var shown = null; // the session whose state is on the screen
    var timer;

    function open(title, code, button) {
      clearTimeout(timer);
      shown = null;
      part("title").textContent = title;
      part("code").textContent = code;
      part("continue").textContent = button;
      part("continue").onclick = function () { panel.style.display = "none"; };
      panel.style.display = "flex";
    }

    function showState(state, late) {
      var failed = state === "recusado" || (state === "enviando" && late);
      part("status").textContent = state === "enviado" ? SENT : failed ? NOT_SENT : SENDING;
      part("status").className = state === "enviado" ? "sent" : failed ? "failed" : "";
      // Leaving is allowed as soon as there is nothing left to wait for.
      part("continue").disabled = state === "enviando" && !late;
    }

    return {
      // Before the first questionnaire, in case the button of the end fails.
      showCode: function (code) {
        open("Anote o seu código", code, "Já anotei");
        part("status").textContent = "";
        part("help").textContent = "Ele identifica suas respostas sem usar o seu nome. Guarde até o fim: " +
          "o questionário depois do jogo pode pedir esse código.";
        part("questionnaire").hidden = true;
        part("continue").disabled = false;
      },

      // At the end, or when the participant leaves before it (finished = false).
      showEnd: function (configText, finished) {
        var config = JSON.parse(configText);
        var link = finished ? questionnaireLink(config) : null;
        open(finished ? "O jogo terminou" : "Você saiu do jogo", config.participantCode, "Continuar");
        part("help").textContent = link
          ? "Falta só o questionário. Ele abre em outra aba, já com o seu código."
          : "Este é o seu código. Guarde, caso o pesquisador precise dele.";
        part("questionnaire").hidden = !link;
        if (link) part("questionnaire").href = link;

        shown = config.sessionId;
        showState(queue.state(shown), false);
        timer = setTimeout(function () { showState(queue.state(shown), true); }, RETRY_MS);
      },

      update: function (id, state) {
        if (id === shown && state !== "enviando") {
          clearTimeout(timer);
          showState(state, false);
        }
      }
    };
  }

  root.letsCookResults = {
    createQueue: createQueue, createPanel: createPanel, questionnaireLink: questionnaireLink, localTime: localTime,

    // Called by the page once, before the game.
    start: function (window) {
      var storage = null;
      try { storage = window.localStorage; } catch (error) { /* blocked by the browser */ }
      var panel;
      var queue = createQueue(window.fetch.bind(window), storage, function (id, state) { panel.update(id, state); });
      panel = createPanel(window.document, queue);
      window.addEventListener("online", queue.retry);
      setInterval(queue.retry, RETRY_MS);
      queue.resume();
      root.letsCookResults.send = queue.send;
      root.letsCookResults.showCode = panel.showCode;
      root.letsCookResults.showEnd = panel.showEnd;
    }
  };
})(typeof window !== "undefined" ? window : globalThis);
