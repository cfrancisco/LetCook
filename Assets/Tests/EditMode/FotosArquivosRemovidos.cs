// Experimento: fotos dos arquivos que o PR 13 tira. Nao fazer merge.
using System.IO; using System.Linq; using NUnit.Framework; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.TestTools;
namespace Undercooked.Tests
{
    public class FotosArquivosRemovidos
    {
        static readonly (string grupo, string caminho)[] Arquivos = {
            ("1-cenas", "Assets/Scenes/_Archive/Level1_1.unity"),
            ("1-cenas", "Assets/Scenes/_Archive/game.unity"),
            ("1-cenas", "Assets/Scenes/_Archive/selection.unity"),
            ("1-cenas", "Assets/Scenes/Sandbox/TestScene/Lightmap-0_comp_dir.png"),
            ("1-cenas", "Assets/Scenes/Sandbox/TestScene/Lightmap-0_comp_light.exr"),
            ("1-cenas", "Assets/Scenes/Sandbox/TestScene/ReflectionProbe-0.exr"),
            ("2-shaders", "Assets/Shaders/Flames.shadergraph"),
            ("2-shaders", "Assets/Shaders/Highlight.shadergraph"),
            ("2-shaders", "Assets/Shaders/HighlightFlame.shadergraph"),
            ("2-shaders", "Assets/Shaders/ScrollingTexture.shadergraph"),
            ("2-shaders", "Assets/Shaders/SwingFlames.shadergraph"),
            ("2-shaders", "Assets/Shaders/Shader Graphs_Flames.mat"),
            ("2-shaders", "Assets/Shaders/Shader Graphs_Highlight.mat"),
            ("2-shaders", "Assets/Shaders/Shader Graphs_HighlightFlame.mat"),
            ("3-materiais", "Assets/Materials/Appliances/CrateDecalBunMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/CrateDecalLettuceMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/CrateDecalMeatMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/CrateDecalTomatoMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/DishTrayMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/ExtinguisherMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/HobFlameMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/IngredientCrate_highlightable.mat"),
            ("3-materiais", "Assets/Materials/Appliances/SinkMat.mat"),
            ("3-materiais", "Assets/Materials/Appliances/TrashMat.mat"),
            ("3-materiais", "Assets/Materials/Blue.mat"),
            ("3-materiais", "Assets/Materials/FlamesMat.mat"),
            ("3-materiais", "Assets/Materials/FloorTile1.mat"),
            ("3-materiais", "Assets/Materials/FloorTile2.mat"),
            ("3-materiais", "Assets/Materials/Green.mat"),
            ("3-materiais", "Assets/Materials/Player/PlayerUniqueColorMat 2.mat"),
            ("3-materiais", "Assets/Materials/Player/PlayerUniqueColorMat 3.mat"),
            ("3-materiais", "Assets/Materials/Player/PlayerUniqueColorMat 4.mat"),
            ("3-materiais", "Assets/Materials/Red.mat"),
            ("3-materiais", "Assets/Materials/Skybox_Mat.mat"),
            ("4-prefabs", "Assets/Prefabs/Ingredients/Onion_Chopped.prefab"),
            ("4-prefabs", "Assets/Prefabs/Ingredients/Onion_Raw.prefab"),
            ("4-prefabs", "Assets/Prefabs/Ingredients/Tomato_Chopped.prefab"),
            ("4-prefabs", "Assets/Prefabs/Ingredients/Tomato_Raw.prefab"),
            ("4-prefabs", "Assets/Prefabs/Player/---Chars.prefab"),
            ("4-prefabs", "Assets/Prefabs/Tutorial/tutorial1.png"),
            ("4-prefabs", "Assets/Prefabs/Tutorial/30-01.png"),
            ("5-texturas", "Assets/Art/Textures/DishTray_Texture.png"),
            ("5-texturas", "Assets/Art/Textures/ExtinguisherTexture.psd"),
            ("5-texturas", "Assets/Art/Textures/FloorTile1.png"),
            ("5-texturas", "Assets/Art/Textures/IngredientCrate_Texture.png"),
            ("5-texturas", "Assets/Art/Textures/SinkTexture.psd"),
            ("5-texturas", "Assets/Art/Textures/TrashTexture.psd"),
            ("5-texturas", "Assets/Art/UI/CrateDecals/CrateDecalBun.png"),
            ("5-texturas", "Assets/Art/UI/CrateDecals/CrateDecalLettuce.png"),
            ("5-texturas", "Assets/Art/UI/CrateDecals/CrateDecalTomato.png"),
        };
        const int W = 800, H = 600;

        static RenderTexture NovoRT() => new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, hideFlags = HideFlags.DontSave };
        static Camera NovaCamera(RenderTexture rt)
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.92f, .92f, .92f);
            cam.targetTexture = rt; return cam;
        }
        static void Luz()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
            var l = new GameObject("luz").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1f;
            l.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        static void Salvar(RenderTexture rt, string grupo, string caminho)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
            Directory.CreateDirectory("fotos/" + grupo);
            File.WriteAllBytes("fotos/" + grupo + "/" + Path.GetFileName(caminho) + ".png", tex.EncodeToPNG());
        }
        static void Enquadrar(Camera cam, GameObject raiz)
        {
            var rs = raiz.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(raiz.transform.position, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float d = Mathf.Max(b.extents.magnitude, .1f);
            cam.transform.position = b.center + new Vector3(1, .9f, -1.3f).normalized * d * 3f; cam.transform.LookAt(b.center);
            cam.nearClipPlane = d * .01f; cam.farClipPlane = d * 20f; cam.fieldOfView = 40;
        }
        static void Um(string grupo, string caminho)
        {
            RenderTexture rt;
            if (caminho.EndsWith(".unity"))
            {
                EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
                rt = NovoRT();
                var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                var cena = cams.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cams.FirstOrDefault();
                Camera cam;
                if (cena != null) { cam = Object.Instantiate(cena); }
                else
                {
                    cam = NovaCamera(rt);
                    var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                    var b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.one * 10);
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    float d = Mathf.Max(b.extents.magnitude, 1f);
                    cam.transform.position = b.center + new Vector3(0, 1, -1).normalized * d * 1.6f; cam.transform.LookAt(b.center); cam.farClipPlane = d * 10;
                }
                cam.targetTexture = rt; cam.Render(); Salvar(rt, grupo, caminho);
                return;
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rt = NovoRT();
            var tex = AssetDatabase.LoadAssetAtPath<Texture>(caminho);
            if (tex != null && !(AssetDatabase.LoadMainAssetAtPath(caminho) is GameObject))
            {
                var rt2 = new RenderTexture(Mathf.Clamp(tex.width, 64, 1024), Mathf.Clamp(tex.height, 64, 1024), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt2); Salvar(rt2, grupo, caminho); return;
            }
            Luz();
            var camera = NovaCamera(rt);
            GameObject alvo;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
            if (go != null) alvo = Object.Instantiate(go);
            else
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(caminho);
                if (mat == null) { var sh = AssetDatabase.LoadAssetAtPath<Shader>(caminho); if (sh != null) mat = new Material(sh); }
                alvo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                if (mat != null) alvo.GetComponent<Renderer>().sharedMaterial = mat;
            }
            Enquadrar(camera, alvo);
            camera.Render(); Salvar(rt, grupo, caminho);
        }
        [Test]
        public void Fotos()
        {
            LogAssert.ignoreFailingMessages = true;
            var log = new System.Text.StringBuilder();
            foreach (var (g, c) in Arquivos.Where(a => !a.caminho.EndsWith(".png") && !a.caminho.EndsWith(".psd") && !a.caminho.EndsWith(".exr")))
            {
                try { Um(g, c); log.AppendLine("ok;" + c); }
                catch (System.Exception e) { log.AppendLine("erro;" + c + ";" + e.GetType().Name + ": " + e.Message.Replace("\n", " ")); }
            }
            Directory.CreateDirectory("fotos"); File.WriteAllText("fotos/log.txt", log.ToString());
        }
    }
}
