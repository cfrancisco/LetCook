// Experimento de tempo de build. Nao fazer merge.
#if UNITY_WEBGL
using UnityEditor;
static class WasmOptTeste
{
    [InitializeOnLoadMethod]
    static void Apply()
    {
        UnityEngine.Debug.Log("WASMOPT antes=" + UnityEditor.WebGL.UserBuildSettings.codeOptimization);
        UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeed;
        UnityEngine.Debug.Log("WASMOPT depois=" + UnityEditor.WebGL.UserBuildSettings.codeOptimization);
    }
}
#endif
