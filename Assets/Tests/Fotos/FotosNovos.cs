// Experimento: joga com o teclado uma fase sem ajudante e tira fotos. Nao fazer merge.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection;
using Newtonsoft.Json.Linq; using NUnit.Framework; using Undercooked; using Undercooked.Appliances; using Undercooked.Managers; using Undercooked.Model; using Undercooked.Player; using Undercooked.Protocol; using Undercooked.UI;
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.SceneManagement; using UnityEngine.TestTools; using Object = UnityEngine.Object;

public class FotosNovos
{
    const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
    const int W = 1280, H = 720;
    static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();
    RenderTexture _rt; Camera _ui; static Keyboard _kb;

    static void Say(string s) { Log.AppendLine(s); Directory.CreateDirectory("fotos"); File.WriteAllText("fotos/log.txt", Log.ToString()); Debug.Log("[FOTO] " + s); }

    IEnumerator Abrir(int fase, int ajudante, Action<JObject> mudar, string cena = "LevelTraining")
    {
        LogAssert.ignoreFailingMessages = true;
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        try { UnityEditor.PlayModeWindow.SetCustomRenderingResolution(W, H, "fotos"); } catch (Exception e) { Say("resolucao: " + e.Message); }
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        if (_kb == null) _kb = InputSystem.AddDevice<Keyboard>("teclado-teste");
        var json = JObject.Parse(Resources.Load<TextAsset>("arquivo-da-pagina").text);
        foreach (var a in ((JObject)json["assistants"]).Properties()) { if (a.Name == "Breno") a.Value["sleepChance"] = 1; else a.Value["sleepChance"] = 0; }
        foreach (var f in json["phases"].Append(json["training"])) { f["orders"]["intervalSeconds"] = 1.5; f["orders"]["maxConcurrent"] = 5; f["end"]["seconds"] = 900; }
        mudar(json);
        var r = ProtocolReader.Read(json.ToString());
        Assert.IsTrue(r.IsValid, string.Join("\n", r.Problems));
        ProtocolSession.Use(r);
        foreach (var m in Resources.FindObjectsOfTypeAll<LevelManager>()) Object.DestroyImmediate(m);
        LevelManager._instance = null;
        LevelManager.GetInstance().goToLevelN(fase);
        MainDatabase.LifeManager.EndSession(); PlayerPrefs.SetInt("selectedCharacter", ajudante);
        if (r.Config.HasAssistantAt(fase)) DatabaseToCsv.GetInstance().setAssistant(AddedAssistants.AllModels().Single(a => a.AssistentIndex == ajudante)); else DatabaseToCsv.GetInstance().setNoAssistant();
        SceneManager.LoadScene(cena);
        yield return null; yield return null;
        _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Camera.main.targetTexture = _rt;
        if (cena != "LevelTraining") { yield return new WaitForSeconds(1.5f); yield break; }
        float limite = Time.realtimeSinceStartup + 60f;
        while (Object.FindObjectsByType<Order>(FindObjectsSortMode.None).Length == 0 && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(8f);
    }
    static void Sem(JToken f) { f["hasAssistant"] = false; f["openPassage"] = true; }

    Texture2D Ler(RenderTexture rt) { var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null; return t; }
    void Foto(string nome)
    {
        var cam = Camera.main; cam.Render();
        var fundo = Ler(_rt).GetPixels();
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.isActiveAndEnabled).OrderBy(c => c.sortingOrder).ToList();
        if (_ui == null) { _ui = new GameObject("UI cam").AddComponent<Camera>(); _ui.transform.position = new Vector3(0, 5000, 0); _ui.clearFlags = CameraClearFlags.SolidColor; _ui.farClipPlane = 50; _ui.enabled = false; }
        var uirt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); _ui.targetTexture = uirt;
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = _ui; c.planeDistance = 10; }
        Canvas.ForceUpdateCanvases();
        _ui.backgroundColor = Color.black; _ui.Render(); var preto = Ler(uirt).GetPixels();
        _ui.backgroundColor = Color.white; _ui.Render(); var branco = Ler(uirt).GetPixels();
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceOverlay; }
        Canvas.ForceUpdateCanvases();
        var final = new Color[fundo.Length];
        for (int i = 0; i < final.Length; i++) { float a = 1f - Mathf.Clamp01(((branco[i].r - preto[i].r) + (branco[i].g - preto[i].g) + (branco[i].b - preto[i].b)) / 3f); var f = fundo[i]; final[i] = new Color(preto[i].r + f.r * (1 - a), preto[i].g + f.g * (1 - a), preto[i].b + f.b * (1 - a), 1); }
        var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.SetPixels(final); t.Apply(); File.WriteAllBytes("fotos/" + nome + ".jpg", t.EncodeToJPG(90)); Say("foto " + nome);
    }

    static PlayerController Chef => Object.FindAnyObjectByType<PlayerController>();
    static object Mao => typeof(PlayerController).GetField("_currentPickable", P).GetValue(Chef);
    static Interactable Alvo => ((InteractableController)typeof(PlayerController).GetField("_interactableController", P).GetValue(Chef)).CurrentInteractable;
    static string Estado => "chef=" + Chef.transform.position.ToString("F2") + " alvo=" + (Alvo ? Alvo.name + "@" + Alvo.transform.position.ToString("F1") : "nada") + " mao=" + ((Mao as MonoBehaviour)?.name ?? "vazia") + " pontos=" + GameManager.Score + " dica=" + typeof(TutorialManager).GetField("popUpIndex", P).GetValue(Object.FindAnyObjectByType<TutorialManager>());

    static void Teclas(params Key[] k) { InputSystem.QueueStateEvent(_kb, new KeyboardState(k)); }
    bool _chegou;
    // Anda de verdade, com as teclas: para se bater em alguma coisa.
    IEnumerator Andar(float x, float z, float segundos = 8f)
    {
        float fim = Time.time + segundos; _chegou = false;
        while (Time.time < fim)
        {
            var d = new Vector3(x, 0, z) - Chef.transform.position;
            if (Mathf.Abs(d.x) < 0.12f && Mathf.Abs(d.z) < 0.12f) { _chegou = true; break; }
            var k = new List<Key>();
            if (d.x > 0.12f) k.Add(Key.D); if (d.x < -0.12f) k.Add(Key.A); if (d.z > 0.12f) k.Add(Key.W); if (d.z < -0.12f) k.Add(Key.S);
            Teclas(k.ToArray()); yield return null;
        }
        Teclas(); yield return null; yield return null;
    }
    // Vira para o lado, empurrando o balcao.
    IEnumerator Virar(Key k) { Teclas(k); yield return new WaitForSeconds(0.5f); Teclas(); yield return new WaitForSeconds(0.25f); }
    IEnumerator Espaco(string o) { Teclas(Key.Space); yield return null; yield return null; Teclas(); yield return new WaitForSeconds(0.35f); Say("  " + o + ": " + Estado); }
    IEnumerator Atravessar(bool ida) { if (ida) { yield return Andar(-4.5f, -2f); yield return Andar(-4.5f, 2f); } else { yield return Andar(-4.5f, 2f); yield return Andar(-4.5f, -2f); } Say("  atravessou=" + _chegou + " " + Estado); }


    [UnityTest, Timeout(600000), Order(1)]
    public IEnumerator Escolha()
    {
        Say("== escolha, com o arquivo que a pagina gerou");
        yield return Abrir(1, 5, j => { }, "SelectAssistant");
        var s = Object.FindAnyObjectByType<CharacterSelection>();
        Say("  ajudantes " + s.characters.Length + ": " + string.Join(", ", s.characters.Select(c => c.GetComponent<AssistantController>().model.Nickname + "=" + c.GetComponent<AssistantController>().model.getGameAvailable())));
        Assert.AreEqual(7, s.characters.Length);
        for (int i = 0; i < 5; i++) { s.NextCharacter(); yield return null; }
        Say("  nome " + s.textAssistentName.text + " jogos " + s.textGameAvailables.text); Assert.AreEqual("Fábio", s.textAssistentName.text);
        yield return new WaitForSeconds(0.5f); Foto("1-escolha-fabio");
        s.NextCharacter(); yield return new WaitForSeconds(0.5f); Say("  nome " + s.textAssistentName.text); Foto("2-escolha-maria-clara");
    }

    static readonly string[] Cores = { "#7B3FE4", "#FF6FB5", "#19C9B8", "#7A4A24", "#F4F1EA", "#1E2F7A", "#B4E02E" };
    [UnityTest, Timeout(600000), Order(2)]
    public IEnumerator Galeria()
    {
        Say("== cores");
        for (int grupo = 0; grupo < 2; grupo++)
        {
            int g = grupo;
            yield return Abrir(1, 0, j => {
                foreach (var n in new[] { "Fábio", "Maria Clara" }) { ((JObject)j["assistants"]).Remove(n); ((JObject)j["gamesPerAssistant"]).Remove(n); }
                j["gamesPerAssistant"]["Ana"] = 3;
                var nomes = new[] { "Um", "Dois", "Três", "Quatro", "Cinco" };
                for (int i = 0; i < 5; i++) { j["gamesPerAssistant"][nomes[i]] = 0; var a = (JObject)j["assistants"]["Carlos"].DeepClone(); a["outfit"] = new JObject { ["hat"] = Cores[(i + g * 2) % 7], ["clothes"] = Cores[(i + g * 2 + 3) % 7] }; j["assistants"][nomes[i]] = a; }
            }, "SelectAssistant");
            var s = Object.FindAnyObjectByType<CharacterSelection>();
            var cam = Camera.main; foreach (var m in cam.GetComponents<MonoBehaviour>()) m.enabled = false;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            for (int i = 0; i < s.characters.Length; i++) { var c = s.characters[i]; c.SetActive(true); c.transform.SetPositionAndRotation(new Vector3((i % 5 - 2) * 1.15f, i < 5 ? 0f : 1.45f, 0f), Quaternion.Euler(0, 180, 0)); var rb = c.GetComponent<Rigidbody>(); if (rb) rb.isKinematic = true; }
            cam.transform.SetPositionAndRotation(new Vector3(0, 1.3f, -6f), Quaternion.identity); cam.fieldOfView = 32; yield return null; yield return null;
            Foto("3-cores-" + (g + 1));
        }
    }

    IEnumerator PedirCorte(string quem, float maximo)
    {
        yield return Andar(2f, -2.9f); yield return Virar(Key.S); yield return Espaco("caixa"); Assert.AreEqual("Tomato(Clone)", (Mao as MonoBehaviour)?.name);
        yield return Andar(1f, -1.1f); yield return Virar(Key.W); yield return Espaco("mesa roxa"); Assert.IsNull(Mao);
        float inicio = Time.time; yield return Espaco("pede");
        var tabuas = Object.FindObjectsByType<ChoppingBoard>(FindObjectsSortMode.None); var barra = typeof(ChoppingBoard).GetField("_isChopping", P);
        float comecou = -1, acabou = -1, pegou = -1, fim = -1; bool foto = false;
        while (Time.time < inicio + maximo)
        {
            if (comecou < 0 && tabuas.Any(b => (bool)barra.GetValue(b))) comecou = Time.time;
            if (comecou > 0 && acabou < 0 && tabuas.All(b => !(bool)barra.GetValue(b))) acabou = Time.time;
            if (comecou > 0 && !foto && Time.time > comecou + 0.5f) { foto = true; Foto("4-" + quem + "-cortando"); }
            if (acabou > 0 && pegou < 0 && tabuas.All(b => b.CurrentPickable == null)) pegou = Time.time;
            if (fim < 0 && Object.FindObjectsByType<Ingredient>(FindObjectsSortMode.None).Any(i => i.Status == IngredientStatus.Processed && (Vector3.Distance(i.transform.position, new Vector3(3, 0.4f, 0)) < 0.5f || Vector3.Distance(i.transform.position, new Vector3(4, 0.4f, 0)) < 0.5f))) { fim = Time.time; break; }
            yield return null;
        }
        Say("  " + quem + ": chegou a tabua em " + (comecou - inicio).ToString("F1") + " s, cortou em " + (acabou - comecou).ToString("F2") + " s, pegou " + (pegou - acabou).ToString("F2") + " s depois, entregou cortado em " + (fim - inicio).ToString("F1") + " s");
        Assert.Greater(fim, 0f);
    }

    [UnityTest, Timeout(600000), Order(3)]
    public IEnumerator FabioAjuda()
    {
        Say("== Fabio, fase 2 (velocidade 3, corte 2 s)");
        yield return Abrir(2, 5, j => { });
        var a = Object.FindObjectsByType<AssistantController>(FindObjectsSortMode.None).Single(); Assert.AreEqual("Fábio", a.model.Nickname);
        yield return PedirCorte("fabio", 30f);
        DatabaseToCsv.GetInstance().setCurrentLevel(2); Say("  csv: " + DatabaseToCsv.GetInstance().getAssistantModel());
    }

    [UnityTest, Timeout(600000), Order(4)]
    public IEnumerator BrenoPerfeito()
    {
        Say("== Breno perfeito, fase 5 (ele dormiria sempre)");
        yield return Abrir(5, 1, j => { });
        yield return PedirCorte("breno-perfeito", 30f);
        DatabaseToCsv.GetInstance().setCurrentLevel(5); Say("  csv: " + DatabaseToCsv.GetInstance().getAssistantModel());
    }

    static void Comprido(JObject j) { foreach (var k in new[] { "assistants", "gamesPerAssistant" }) { var v = j[k]["Fábio"]; ((JObject)j[k]).Property("Fábio").Replace(new JProperty("Guilhermina", v)); } }
    [UnityTest, Timeout(600000), Order(5)]
    public IEnumerator NomesCompridos()
    {
        Say("== nomes compridos");
        yield return Abrir(1, 5, j => Comprido(j), "SelectAssistant");
        var s = Object.FindAnyObjectByType<CharacterSelection>();
        for (int i = 0; i < 5; i++) { s.NextCharacter(); yield return null; }
        yield return new WaitForSeconds(0.5f); Foto("5-escolha-guilhermina");
        s.NextCharacter(); yield return new WaitForSeconds(0.5f); Foto("5-escolha-maria-clara");
        yield return Abrir(1, 6, j => Comprido(j)); Foto("6-maria-clara-na-cozinha");
    }
}
