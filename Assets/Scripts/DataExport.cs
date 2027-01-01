using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Undercooked.Tests.EditMode")]

namespace Undercooked
{
    // Where the session files are written, and how they reach the researcher.
    // Editor: files stay in Assets/results, as before.
    // WebGL: files go to persistentDataPath (kept in the browser's IndexedDB) and
    // are offered for download at the end of the session.
    public static class DataExport
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void DownloadTextFile(string fileName, string content);
#endif

        // Set only by the automated tests, so they write to a temporary folder and never to
        // the folder with the research data. The game leaves it null.
        internal static string FolderOverride;

        public static string ResultsFolder()
        {
#if UNITY_EDITOR
            string folder = Application.dataPath + "/results/";
#else
            string folder = Application.persistentDataPath + "/results/";
#endif
            if (FolderOverride != null)
            {
                folder = FolderOverride;
            }
            Directory.CreateDirectory(folder);
            return folder;
        }

        /// <summary>downloadName is the name the researcher receives; null keeps the name of the file.</summary>
        public static void DownloadFile(string path, string downloadName = null)
        {
            if (!File.Exists(path))
            {
                Debug.LogWarning("[DataExport] File not found: " + path);
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            DownloadTextFile(downloadName ?? Path.GetFileName(path), File.ReadAllText(path));
#else
            Debug.Log("[DataExport] Download skipped outside WebGL: " + path +
                (downloadName != null ? " as " + downloadName : ""));
#endif
        }
    }
}
