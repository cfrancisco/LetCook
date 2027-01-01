// Experimento: fotos das cenas do build para comparar. Nao fazer merge.
using System.IO; using System.Linq; using NUnit.Framework; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.TestTools;
namespace Undercooked.Tests
{
    public class FotosDaCozinha
    {
        [Test]
        public void Fotos()
        {
            LogAssert.ignoreFailingMessages = true;
            Directory.CreateDirectory("fotos");
            ShaderUtil.allowAsyncCompilation = false;
            var log = new System.Text.StringBuilder();
            foreach (var cena in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
            {
                string nome = Path.GetFileNameWithoutExtension(cena);
                try
                {
                    EditorSceneManager.OpenScene(cena, OpenSceneMode.Single);
                    foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                    var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                    var cam = cams.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cams.First();
                    cam.targetTexture = rt;
                    for (int i = 0; i < 5; i++) { cam.Render(); while (ShaderUtil.anythingCompiling) System.Threading.Thread.Sleep(50); }
                    var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null;
                    File.WriteAllBytes("fotos/" + nome + ".jpg", tex.EncodeToJPG(85));
                    int lm = LightmapSettings.lightmaps.Count(l => l.lightmapColor != null);
                    var ruins = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(m => m == null)).Select(r => r.name).Distinct();
                    log.AppendLine(nome + ";lightmaps=" + lm + "/" + LightmapSettings.lightmaps.Length + ";sem material=" + string.Join(",", ruins));
                }
                catch (System.Exception e) { log.AppendLine("erro;" + cena + ";" + e.Message.Replace("\n", " ")); }
            }
            File.WriteAllText("fotos/log.txt", log.ToString());
        }
    }
}
