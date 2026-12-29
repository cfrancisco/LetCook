using System;
using System.IO;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>
    /// The real DatabaseToCsv writing to a temporary folder, which is deleted at the end.
    /// While it exists, it is also the one the game finds in DatabaseToCsv.GetInstance().
    /// </summary>
    internal sealed class TemporaryResults : IDisposable
    {
        private readonly DatabaseToCsv _previous;

        public TemporaryResults()
        {
            Folder = Path.Combine(Path.GetTempPath(), "letscook-tests-" + Guid.NewGuid().ToString("N")) + "/";
            DataExport.FolderOverride = Folder;
            _previous = DatabaseToCsv._instance;
            Database = ScriptableObject.CreateInstance<DatabaseToCsv>();
            DatabaseToCsv._instance = Database;
        }

        public string Folder { get; }

        public DatabaseToCsv Database { get; }

        public string[] Lines()
        {
            return File.ReadAllLines(Database.fileRecord.FilePath);
        }

        public void Dispose()
        {
            DataExport.FolderOverride = null;
            // A new session creates another DatabaseToCsv in the same folder.
            var current = DatabaseToCsv._instance;
            if (current != null && current != _previous) UnityEngine.Object.DestroyImmediate(current);
            if (Database != null) UnityEngine.Object.DestroyImmediate(Database);
            DatabaseToCsv._instance = _previous;
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        }
    }
}
