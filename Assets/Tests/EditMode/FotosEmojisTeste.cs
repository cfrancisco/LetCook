// Experimento: fotos dos emojis com e sem compressao de malha. Nao fazer merge.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using NUnit.Framework; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.TestTools;
namespace Undercooked.Tests
{
    public class FotosEmojisTeste
    {
        const int Cell = 200, Cols = 14;
        static string[] Fbx() => Directory.GetFiles("Assets/EmojiParty/fbx", "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
        static void SetCompression(ModelImporterMeshCompression c)
        {
            AssetDatabase.StartAssetEditing();
            try { foreach (var p in Fbx()) { var i = (ModelImporter)AssetImporter.GetAtPath(p); i.meshCompression = c; i.SaveAndReimport(); } }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }
        static Dictionary<string, Vector3[]> Verts()
        {
            var d = new Dictionary<string, Vector3[]>();
            foreach (var p in Fbx()) foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) d[p + "|" + m.name] = m.vertices;
            return d;
        }
        static GameObject Prefab(string fbx)
        {
            var n = Path.GetFileName(fbx).Split(' ')[1];
            return AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EmojiParty/Prefabs/Emoji " + n + ".prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        }
        static void Sheet(string name, float side)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
            var light = new GameObject("l").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1f;
            light.transform.rotation = Quaternion.LookRotation(new Vector3(.4f, -.6f, -side));
            var cam = new GameObject("c").AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white;
            var rt = new RenderTexture(Cell, Cell, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
            var files = Fbx(); int rows = (files.Length + Cols - 1) / Cols;
            var tex = new Texture2D(Cols * Cell, rows * Cell, TextureFormat.RGB24, false);
            for (int k = 0; k < files.Length; k++)
            {
                var go = UnityEngine.Object.Instantiate(Prefab(files[k])); go.transform.position = Vector3.zero;
                var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { UnityEngine.Object.DestroyImmediate(go); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                cam.transform.position = b.center + new Vector3(0, 0, side * (b.extents.magnitude * 2 + 1)); cam.transform.LookAt(b.center);
                cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y) * 1.05f; cam.nearClipPlane = .001f; cam.farClipPlane = b.extents.magnitude * 6 + 2;
                cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Cell, Cell), (k % Cols) * Cell, (rows - 1 - k / Cols) * Cell);
                RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(go);
            }
            tex.Apply(); Directory.CreateDirectory("fotos"); File.WriteAllBytes("fotos/" + name + ".png", tex.EncodeToPNG());
        }
        [Test]
        public void Fotos()
        {
            LogAssert.ignoreFailingMessages = true;
            SetCompression(ModelImporterMeshCompression.Off); var v0 = Verts(); Sheet("antes-a", 1); Sheet("antes-b", -1);
            SetCompression(ModelImporterMeshCompression.Medium); var v1 = Verts(); Sheet("depois-a", 1); Sheet("depois-b", -1);
            var sb = new StringBuilder("malha;verts0;verts1;desvio_max_pct;desvio_medio_pct\n");
            foreach (var kv in v0)
            {
                var a = kv.Value; var bb = v1.TryGetValue(kv.Key, out var x) ? x : new Vector3[0]; string m = "n/a", med = "n/a";
                if (a.Length == bb.Length && a.Length > 0)
                {
                    var bo = new Bounds(a[0], Vector3.zero); foreach (var q in a) bo.Encapsulate(q);
                    float size = Mathf.Max(bo.size.x, bo.size.y, bo.size.z); var ds = a.Select((q, i) => (q - bb[i]).magnitude / size * 100).ToArray();
                    m = ds.Max().ToString("F4", System.Globalization.CultureInfo.InvariantCulture); med = ds.Average().ToString("F4", System.Globalization.CultureInfo.InvariantCulture);
                }
                sb.AppendLine(Path.GetFileName(kv.Key) + ";" + a.Length + ";" + bb.Length + ";" + m + ";" + med);
            }
            File.WriteAllText("fotos/desvio.csv", sb.ToString());
        }
    }
}
