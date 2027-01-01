// Experimento: joga a fase com painel e alface e tira fotos. Nao fazer merge.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection;
using Newtonsoft.Json.Linq; using NUnit.Framework; using Undercooked; using Undercooked.Appliances; using Undercooked.Data; using Undercooked.Managers; using Undercooked.Model; using Undercooked.Player; using Undercooked.Protocol; using Undercooked.UI;
using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.SceneManagement; using UnityEngine.TestTools; using Object = UnityEngine.Object;

public class FotosDoJogo
{
    const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
    const int W = 1280, H = 720;
    static readonly System.Text.StringBuilder Log = new System.Text.StringBuilder();
    RenderTexture _rt; Camera _ui; 

    static void Say(string s) { Log.AppendLine(s); File.WriteAllText("fotos/log.txt", Log.ToString()); Debug.Log("[FOTO] " + s); }

    IEnumerator Abrir(bool painel, bool alface)
    {
        LogAssert.ignoreFailingMessages = true;
        Directory.CreateDirectory("fotos");
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        try { UnityEditor.PlayModeWindow.SetCustomRenderingResolution(W, H, "fotos"); } catch (Exception e) { Say("resolucao: " + e.Message); }
#endif
        var json = JObject.Parse(Resources.Load<TextAsset>("protocol-default").text);
        json["lastDeliveriesPanel"]["enabled"] = painel;
        foreach (var a in ((JObject)json["assistants"]).Properties()) { a.Value["sleepChance"] = 0; a.Value["speed"] = 6; }
        foreach (var f in json["phases"]) { f["orders"]["intervalSeconds"] = 1.5; f["end"]["seconds"] = 600; if (alface) { f["lettuce"] = true; f["lettucePoints"] = 15; } }
        var r = ProtocolReader.Read(json.ToString());
        Assert.IsTrue(r.IsValid, string.Join("\n", r.Problems));
        ProtocolSession.Use(r);
        LevelManager._instance = null;
        LevelManager.GetInstance().goToLevelN(3);
        PlayerPrefs.SetInt("selectedCharacter", 2);
        DatabaseToCsv.GetInstance().setAssistant(Resources.LoadAll<AssistentModel>("Assistant").Single(a => a.AssistentIndex == 2));
        RecentDeliveries.Clear();
        SceneManager.LoadScene("LevelTraining");
        yield return null; yield return null;
        _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Camera.main.targetTexture = _rt;
        Say("Screen " + Screen.width + "x" + Screen.height);
        float limite = Time.realtimeSinceStartup + 60f;
        while (Object.FindObjectsByType<Order>(FindObjectsSortMode.None).Length == 0 && Time.realtimeSinceStartup < limite) yield return null;
        yield return new WaitForSeconds(7f);
    }

    Texture2D Ler(RenderTexture rt) { var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null; return t; }

    void Foto(string nome)
    {
        var cam = Camera.main; cam.Render();
        var fundo = Ler(_rt).GetPixels();
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.isActiveAndEnabled).OrderBy(c => c.sortingOrder).ToList();
        if (_ui == null) { _ui = new GameObject("UI cam").AddComponent<Camera>(); _ui.transform.position = new Vector3(0, 5000, 0); _ui.clearFlags = CameraClearFlags.SolidColor; _ui.farClipPlane = 50; _ui.enabled = false; _ui.orthographic = true; _ui.orthographicSize = 5; }
        var uirt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); _ui.targetTexture = uirt;
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = _ui; c.planeDistance = 10; }
        Canvas.ForceUpdateCanvases();
        _ui.backgroundColor = Color.black; _ui.Render(); var preto = Ler(uirt).GetPixels();
        _ui.backgroundColor = Color.white; _ui.Render(); var branco = Ler(uirt).GetPixels();
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceOverlay; }
        Canvas.ForceUpdateCanvases();
        var final = new Color[fundo.Length];
        for (int i = 0; i < final.Length; i++) { float a = 1f - Mathf.Clamp01(((branco[i].r - preto[i].r) + (branco[i].g - preto[i].g) + (branco[i].b - preto[i].b)) / 3f); var f = fundo[i]; final[i] = new Color(preto[i].r + f.r * (1 - a), preto[i].g + f.g * (1 - a), preto[i].b + f.b * (1 - a), 1); }
        Salvar(final, W, H, nome);
    }

    static void Salvar(Color[] px, int w, int h, string nome) { var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.SetPixels(px); t.Apply(); File.WriteAllBytes("fotos/" + nome + ".jpg", t.EncodeToJPG(90)); Say("foto " + nome); }

    static PlayerController Chef => Object.FindAnyObjectByType<PlayerController>();
    static object Mao => typeof(PlayerController).GetField("_currentPickable", P).GetValue(Chef);
    static Interactable Alvo => ((InteractableController)typeof(PlayerController).GetField("_interactableController", P).GetValue(Chef)).CurrentInteractable;

    IEnumerator Ir(float x, float z, float olhar) { var rb = Chef.GetComponent<Rigidbody>(); var p = new Vector3(x, Chef.transform.position.y, z); rb.position = p; Chef.transform.SetPositionAndRotation(p, Quaternion.Euler(0, olhar, 0)); yield return new WaitForSeconds(0.6f); for (int i = 0; i < 100 && Alvo == null; i++) yield return new WaitForFixedUpdate(); if (Alvo == null) Say("nada por perto em " + Chef.transform.position); }
    IEnumerator Espaco(string o) { var alvo = Alvo; typeof(PlayerController).GetMethod("HandleChoices", P).Invoke(Chef, new object[] { default(InputAction.CallbackContext) }); yield return new WaitForSeconds(0.3f); Say(o + ": alvo=" + (alvo ? alvo.name + "@" + alvo.transform.position : "nada") + " mao=" + ((Mao as MonoBehaviour)?.name ?? "vazia") + " pontos=" + GameManager.Score); }

    [UnityTest, Timeout(600000), Order(1)]
    public IEnumerator Modelo()
    {
        yield return Abrir(false, false);
        Time.timeScale = 1;
        var nomes = new[] { "Tomato", "Lettuce", "Onion" };
        var fundo = GameObject.CreatePrimitive(PrimitiveType.Cube); fundo.transform.position = new Vector3(0, 199.95f, 0); fundo.transform.localScale = new Vector3(6, 0.1f, 6);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.color = new Color(.80f, .62f, .42f); fundo.GetComponent<Renderer>().material = mat;
        for (int i = 0; i < 3; i++)
        {
#if UNITY_EDITOR
            var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Ingredients/" + nomes[i] + ".prefab");
            var g = Object.Instantiate(pf, new Vector3((i - 1) * 1.05f, 200f, 0), Quaternion.Euler(0, 20, 0)); g.GetComponent<Ingredient>().ChangeToProcessed();
#endif
        }
        var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.position = new Vector3(0, 202.4f, -2.9f); cam.transform.LookAt(new Vector3(0, 200.32f, 0)); cam.fieldOfView = 38; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.80f, .62f, .42f);
        var rt = new RenderTexture(1200, 560, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
        yield return null; cam.Render(); cam.Render(); Salvar(Ler(rt).GetPixels(), 1200, 560, "modelo");
    }

    IEnumerator GarantirPedido(IngredientType prato)
    {
        var om = Object.FindAnyObjectByType<OrderManager>();
        var lista = (List<Order>)typeof(OrderManager).GetField("_orders", P).GetValue(om);
        for (int t = 0; t < 40 && lista.All(o => o.Dish != prato); t++)
        {
            if (lista.Count > 2) { typeof(OrderManager).GetMethod("DeactivateSendBackToPool", P).Invoke(om, new object[] { lista[0] }); Object.FindAnyObjectByType<OrdersPanelUI>().RegroupPanelsLeft(); }
            yield return new WaitForSeconds(2f);
        }
        Say("pedidos: " + string.Join(",", lista.Select(o => o.Dish)));
    }

    IEnumerator Entregar(int pontos, IngredientType prato)
    {
        yield return Ir(0f, -0.95f, 0); yield return Espaco("prato no meio"); Assert.IsNull(Mao);
        int antes = GameManager.Score, contagem = RecentDeliveries.CountOf(prato, 30);
        yield return Espaco("pede ao ajudante");
        float limite = Time.time + 60f;
        while (GameManager.Score == antes && Time.time < limite) yield return null;
        yield return new WaitForSeconds(1f);
        Say("pontos " + GameManager.Score + ", " + prato + " no painel " + Object.FindAnyObjectByType<DeliveriesPanelUI>().TextOf(prato));
        Assert.AreEqual(antes + pontos, GameManager.Score);
        Assert.AreEqual((contagem + 1).ToString(), Object.FindAnyObjectByType<DeliveriesPanelUI>().TextOf(prato));
    }

    // Uma sopa de tomate inteira, com o ajudante cortando e entregando.
    IEnumerator Sopa()
    {
        yield return GarantirPedido(IngredientType.Tomato);
        for (int i = 0; i < 2; i++)
        {
            yield return Ir(2f, -3.1f, 180); yield return Espaco("caixa de tomate"); Assert.IsNotNull(Mao as Ingredient);
            var tomate = (Ingredient)Mao;
            yield return Ir(0f, -0.95f, 0); yield return Espaco("tomate no meio"); Assert.IsNull(Mao);
            yield return Espaco("pede para cortar");
            float limite = Time.time + 60f; Vector3 antes = Vector3.one * 99;
            while (Time.time < limite && !(tomate.Status == IngredientStatus.Processed && Mathf.Abs(tomate.transform.position.z) < 0.3f && tomate.transform.position == antes)) { antes = tomate.transform.position; yield return new WaitForSeconds(0.5f); }
            Say("tomate cortado em " + tomate.transform.position + " status " + tomate.Status);
            yield return Ir(tomate.transform.position.x, -0.95f, 0); yield return Espaco("pega o cortado"); Assert.AreSame(tomate, Mao);
            yield return Ir(3f, -3.1f, 180); yield return Espaco("panela"); Assert.IsNull(Mao);
        }
        var panela = Object.FindObjectsByType<CookingPot>(FindObjectsSortMode.None).First(p => p.Ingredients.Count == 2);
        float fim = Time.time + 60f; while (!panela.IsCookFinished && Time.time < fim) yield return new WaitForSeconds(0.5f);
        yield return Ir(1f, -3.1f, 180); yield return Espaco("pega o prato"); Assert.IsNotNull(Mao as Plate);
        yield return Ir(3f, -3.1f, 180); yield return Espaco("serve a sopa"); Assert.AreEqual(2, ((Plate)Mao).Ingredients.Count);
        yield return GarantirPedido(IngredientType.Tomato);
        yield return Entregar(20, IngredientType.Tomato);
    }

    [UnityTest, Timeout(600000), Order(2)]
    public IEnumerator Desligado() { yield return Abrir(false, false); Foto("desligado"); Say("caixa alface ativa? " + Object.FindObjectsByType<IngredientCrate>(FindObjectsSortMode.None).Length); }

    [UnityTest, Timeout(600000), Order(3)]
    public IEnumerator SoPainel()
    {
        yield return Abrir(true, false);
        for (int i = 0; i < 20; i++) RecentDeliveries.Add(i % 2 == 0 ? IngredientType.Onion : IngredientType.Tomato);
        for (int i = 0; i < 10; i++) RecentDeliveries.Add(IngredientType.Onion);
        yield return new WaitForSeconds(0.5f); Foto("painel");
        RecentDeliveries.Clear(); yield return Sopa(); yield return Ir(0f, -2.57f, 180); yield return new WaitForSeconds(0.5f); Foto("painel-apos-sopa");
    }

    [UnityTest, Timeout(900000), Order(4)]
    public IEnumerator Alface()
    {
        yield return Abrir(true, true);
        for (int i = 0; i < 9; i++) RecentDeliveries.Add(i % 3 == 0 ? IngredientType.Onion : IngredientType.Tomato);
        yield return GarantirPedido(IngredientType.Lettuce);
        yield return new WaitForSeconds(2f);
        yield return Ir(4f, -3.1f, 180); Foto("alface-1-caixa");
        yield return Espaco("caixa"); Assert.AreEqual("Lettuce(Clone)", (Mao as MonoBehaviour)?.name); Assert.AreEqual(IngredientStatus.Processed, (Mao as Ingredient).Status);
        Foto("alface-2-na-mao");
        yield return Ir(3f, -3.1f, 180); yield return Espaco("panela recusa"); Assert.IsNotNull(Mao as Ingredient);
        yield return Ir(0f, -0.95f, 0); yield return Espaco("bancada do meio"); Assert.IsNull(Mao);
        yield return Espaco("pega de volta"); Assert.IsNotNull(Mao as Ingredient);
        yield return Ir(1f, -3.1f, 180); yield return Espaco("prato, 1a"); Assert.IsNull(Mao);
        yield return Ir(4f, -3.1f, 180); yield return Espaco("caixa"); 
        yield return Ir(1f, -3.1f, 180); yield return Espaco("prato, 2a"); Assert.IsNull(Mao);
        yield return Ir(4f, -3.1f, 180); yield return Espaco("caixa"); yield return Ir(1f, -3.1f, 180); yield return Espaco("prato, 3a"); Assert.IsNotNull(Mao, "terceira recusada");
        yield return Ir(2.4f, -2.6f, 180); Foto("alface-3-no-prato");
        var prato = Object.FindObjectsByType<Plate>(FindObjectsSortMode.None).First(p => p.HasLettuce);
        var perto = new GameObject("perto").AddComponent<Camera>(); perto.transform.position = prato.transform.position + new Vector3(0, 1.6f, 1.2f); perto.transform.LookAt(prato.transform.position); perto.fieldOfView = 45; var prt = new RenderTexture(700, 500, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); perto.targetTexture = prt; yield return null; perto.Render(); Salvar(Ler(prt).GetPixels(), 700, 500, "alface-prato-de-perto"); perto.enabled = false;
        // a terceira vai para um balcao livre, para as maos ficarem vazias
        yield return Ir(5f, -3.1f, 180); yield return Espaco("balcao livre"); Assert.IsNull(Mao);
        yield return Ir(1f, -3.1f, 180); yield return Espaco("pega o prato"); Assert.IsNotNull(Mao as Plate);
        yield return GarantirPedido(IngredientType.Lettuce);
        yield return Entregar(15, IngredientType.Lettuce);
        yield return Ir(2.4f, -2.6f, 180); yield return new WaitForSeconds(1f); Foto("alface-5-entregue");
        Assert.IsEmpty(Object.FindObjectsByType<Plate>(FindObjectsSortMode.None).Where(p => p.HasLettuce));
        yield return new WaitForSeconds(3f); Say("alfaces soltas: " + Object.FindObjectsByType<Ingredient>(FindObjectsSortMode.None).Count(i => i.Type == IngredientType.Lettuce));
        for (int i = 0; i < 30; i++) RecentDeliveries.Add((IngredientType)new[] { IngredientType.Tomato, IngredientType.Onion, IngredientType.Lettuce }[i % 3]);
        yield return new WaitForSeconds(6f); Foto("alface-6-cheio");
    }

    [UnityTest, Timeout(600000), Order(5)]
    public IEnumerator Numeros()
    {
        yield return Abrir(true, true);
        for (int i = 0; i < 30; i++) RecentDeliveries.Add((IngredientType)new[] { IngredientType.Tomato, IngredientType.Onion, IngredientType.Lettuce }[i % 3]);
        yield return new WaitForSeconds(0.5f); Foto("numeros");
        RecentDeliveries.Clear(); for (int i = 0; i < 30; i++) RecentDeliveries.Add(i < 22 ? IngredientType.Tomato : i < 28 ? IngredientType.Onion : IngredientType.Lettuce);
        yield return new WaitForSeconds(0.5f); Foto("numeros-2");
    }
}
