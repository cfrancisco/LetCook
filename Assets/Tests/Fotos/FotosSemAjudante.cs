// Experimento: joga com o teclado uma fase sem ajudante e tira fotos. Nao fazer merge.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection;
using Newtonsoft.Json.Linq; using NUnit.Framework; using Undercooked; using Undercooked.Appliances; using Undercooked.Managers; using Undercooked.Model; using Undercooked.Player; using Undercooked.Protocol; using Undercooked.UI;
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.SceneManagement; using UnityEngine.TestTools; using Object = UnityEngine.Object;

public class FotosSemAjudante
{
    const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
    const int W = 1280, H = 720;
    static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();
    RenderTexture _rt; Camera _ui; static Keyboard _kb;

    static void Say(string s) { Log.AppendLine(s); Directory.CreateDirectory("fotos"); File.WriteAllText("fotos/log.txt", Log.ToString()); Debug.Log("[FOTO] " + s); }

    IEnumerator Abrir(int fase, Action<JObject> mudar)
    {
        LogAssert.ignoreFailingMessages = true;
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        try { UnityEditor.PlayModeWindow.SetCustomRenderingResolution(W, H, "fotos"); } catch (Exception e) { Say("resolucao: " + e.Message); }
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        if (_kb == null) _kb = InputSystem.AddDevice<Keyboard>("teclado-teste");
        var json = JObject.Parse(Resources.Load<TextAsset>("protocol-default").text);
        foreach (var a in ((JObject)json["assistants"]).Properties()) { a.Value["sleepChance"] = 0; a.Value["speed"] = 4; }
        foreach (var f in json["phases"].Append(json["training"])) { f["orders"]["intervalSeconds"] = 1.5; f["orders"]["maxConcurrent"] = 5; f["end"]["seconds"] = 900; }
        mudar(json);
        var r = ProtocolReader.Read(json.ToString());
        Assert.IsTrue(r.IsValid, string.Join("\n", r.Problems));
        ProtocolSession.Use(r);
        foreach (var m in Resources.FindObjectsOfTypeAll<LevelManager>()) Object.DestroyImmediate(m);
        LevelManager._instance = null;
        LevelManager.GetInstance().goToLevelN(fase);
        PlayerPrefs.SetInt("selectedCharacter", 2);
        if (r.Config.HasAssistantAt(fase)) DatabaseToCsv.GetInstance().setAssistant(Resources.LoadAll<AssistentModel>("Assistant").Single(a => a.AssistentIndex == 2)); else DatabaseToCsv.GetInstance().setNoAssistant();
        SceneManager.LoadScene("LevelTraining");
        yield return null; yield return null;
        _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Camera.main.targetTexture = _rt; Time.captureDeltaTime = 1f / 40f; Leve(true);
        float limite = Time.realtimeSinceStartup + 60f;
        while (Object.FindObjectsByType<Order>(FindObjectsSortMode.None).Length == 0 && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(8f);
    }
    // Entre as fotos a camera nao desenha a cozinha: os quadros ficam rapidos.
    int _mascara;
    void Leve(bool leve)
    {
        var cam = Camera.main; if (leve) _mascara = cam.cullingMask; cam.cullingMask = leve ? 0 : _mascara;
        foreach (var c in cam.GetComponents<MonoBehaviour>()) c.GetType().GetProperty("renderPostProcessing")?.SetValue(c, !leve);
    }
    static void Sem(JToken f) { f["hasAssistant"] = false; f["openPassage"] = true; }

    Texture2D Ler(RenderTexture rt) { var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null; return t; }
    void Foto(string nome)
    {
        Leve(false); var cam = Camera.main; cam.Render(); Leve(true);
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

    IEnumerator CortarUmTomate(int n, bool fotos)
    {
        yield return Andar(2f, -2.9f); yield return Virar(Key.S); yield return Espaco("caixa de tomate"); Assert.AreEqual("Tomato(Clone)", (Mao as MonoBehaviour)?.name);
        yield return Atravessar(true); Assert.IsTrue(_chegou, "passou pela abertura");
        if (fotos) Foto("2-passou-pela-abertura");
        yield return Andar(1f, 2.9f); yield return Virar(Key.W); yield return Espaco("poe na tabua"); Assert.IsNull(Mao);
        yield return Espaco("corta"); yield return new WaitForSeconds(1f); if (fotos) Foto("3-cortando");
        yield return new WaitForSeconds(2.6f); yield return Espaco("pega cortado"); Assert.AreEqual(IngredientStatus.Processed, (Mao as Ingredient)?.Status);
        yield return Atravessar(false); Assert.IsTrue(_chegou);
        yield return Andar(3f, -2.9f); yield return Virar(Key.S); yield return Espaco("panela " + n); Assert.IsNull(Mao);
    }

    IEnumerator SopaInteira(bool fotos)
    {
        yield return CortarUmTomate(1, fotos); yield return CortarUmTomate(2, false);
        yield return Andar(1f, -2.9f); yield return Virar(Key.S); yield return Espaco("prato"); Assert.IsNotNull(Mao as Plate);
        float limite = Time.time + 60f; while (!TutorialManager.isReady && Time.time < limite) yield return null;
        Say("  sopa pronta " + TutorialManager.isReady); yield return new WaitForSeconds(0.5f);
        yield return Andar(3f, -2.9f); yield return Virar(Key.S); yield return Espaco("serve"); Assert.IsFalse(((Plate)Mao).IsEmpty());
        yield return Atravessar(true); yield return Andar(-4.9f, 1.5f); yield return Virar(Key.A); if (fotos) Foto("4-vai-entregar");
        yield return Espaco("entrega"); yield return new WaitForSeconds(1f); if (fotos) Foto("5-entregou"); Say("  fim " + Estado);
        Assert.AreEqual(20, GameManager.Score);
    }

    [UnityTest, Timeout(900000), Order(1)]
    public IEnumerator FaseSemAjudante()
    {
        Say("== fase sem ajudante");
        yield return Abrir(3, j => { Sem(j["phases"][2]); j["gamesPerAssistant"]["Eva"] = 1; j["lastDeliveriesPanel"]["enabled"] = true; j["phases"][2]["lettuce"] = true; j["phases"][2]["lettucePoints"] = 15; });
        Foto("1-fase-sem-ajudante");
        Assert.AreEqual(0, Object.FindObjectsByType<AssistantController>(FindObjectsSortMode.None).Length);
        yield return SopaInteira(true);
        LevelManager.GetInstance().LoadAssistantScene(); yield return null; Foto("0-aviso-antes-da-fase");
        foreach (var d in Object.FindObjectsByType<DialogUI>(FindObjectsSortMode.None)) Object.Destroy(d.gameObject);
        yield return null;
    }

    [UnityTest, Timeout(900000), Order(2)]
    public IEnumerator FaseNormalContinuaFechada()
    {
        Say("== fase normal");
        yield return Abrir(3, j => { });
        Foto("6-fase-normal");
        yield return Andar(-4.5f, -2f); yield return Andar(-4.5f, 2f, 3f); Say("  atravessou=" + _chegou + " " + Estado); Assert.IsFalse(_chegou);
    }

    [UnityTest, Timeout(900000), Order(3)]
    public IEnumerator PassagemComAjudante()
    {
        Say("== passagem com ajudante");
        yield return Abrir(3, j => { j["phases"][2]["openPassage"] = true; });
        Foto("7-passagem-com-ajudante");
        // O chef ocupa a tabua 1; o ajudante corta na 2 e continua mesmo com o chef passando por ela.
        yield return Andar(2f, -2.9f); yield return Virar(Key.S); yield return Espaco("caixa"); yield return Atravessar(true); Assert.IsTrue(_chegou);
        yield return Andar(1f, 2.9f); yield return Virar(Key.W); yield return Espaco("tabua 1"); Assert.IsNull(Mao); yield return Atravessar(false);
        yield return Andar(2f, -2.9f); yield return Virar(Key.S); yield return Espaco("caixa"); yield return Andar(0f, -1.1f); yield return Virar(Key.W); yield return Espaco("mesa roxa"); Assert.IsNull(Mao); yield return Espaco("pede");
        yield return Atravessar(true); yield return Andar(-1f, 2.6f); yield return Andar(-2f, 2.6f); yield return Andar(-1f, 2.6f); Foto("8-chef-e-ajudante"); yield return Andar(-3f, 1.5f);
        float limite = Time.time + 40f; var saidas = new[] { 3f, 4f }; bool ok = false;
        while (Time.time < limite && !ok) { ok = Object.FindObjectsByType<Ingredient>(FindObjectsSortMode.None).Any(i => i.Status == IngredientStatus.Processed && i.Type == IngredientType.Tomato && saidas.Any(s => Vector3.Distance(i.transform.position, new Vector3(s, 0.4f, 0f)) < 0.5f)); yield return null; }
        Say("  ajudante devolveu cortado=" + ok + " em " + string.Join(" ", Object.FindObjectsByType<Ingredient>(FindObjectsSortMode.None).Select(i => i.name + i.Status + i.transform.position.ToString("F1")))); Assert.IsTrue(ok);
    }

    [UnityTest, Timeout(900000), Order(4)]
    public IEnumerator TreinoSemAjudante()
    {
        Say("== treino sem ajudante");
        yield return Abrir(0, j => { Sem(j["training"]); foreach (var f in j["phases"]) Sem(f); foreach (var a in ((JObject)j["gamesPerAssistant"]).Properties().ToList()) a.Value = 0; });
        Teclas(Key.D); yield return new WaitForSeconds(0.3f); Teclas(); yield return new WaitForSeconds(0.5f); Say("  " + Estado); Foto("9-treino-sem-ajudante");
        yield return SopaInteira(false); yield return new WaitForSeconds(0.5f); Foto("9b-treino-entregue"); Say("  " + Estado);
        Assert.AreEqual(10, (int)typeof(TutorialManager).GetField("popUpIndex", P).GetValue(Object.FindAnyObjectByType<TutorialManager>()));
    }
}
