using TMPro;
using UnityEngine;
using UnityEngine.Assertions;

namespace Undercooked.UI
{
    /// <summary>
    /// Small text in the corner of the start screen with the version of the game, so people can
    /// check that everyone runs the same one.
    ///
    /// The number is Application.version (Player Settings > Version). In the project it ends in
    /// "-dev"; the CD workflow (.github/workflows/cd.yml) replaces that ending with the number of
    /// the build. So "v0.4.1-dev" is the Editor or a build made on someone's computer, and
    /// "v0.4.1.18" is build 18 of the workflow.
    /// </summary>
    public class VersionInfo : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI versionInfo;

        public static string Label => $"v{Application.version}";

        private void Awake()
        {
#if UNITY_EDITOR
            Assert.IsNotNull(versionInfo);
#endif
            versionInfo.text = Label;
        }
    }
}
