using System.Linq;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Takes every tuning number from disk again, for files that changed outside Unity, such as after a git
    /// restore. Edits that were not saved are lost. Rules: ADR-0003, section 6.
    /// </summary>
    public static class ReloadTuningMenu
    {
        private const string AllAssets = "Assets";

        /// <summary>
        /// Loads every tuning asset in a folder from disk. While playing, the running game then takes the new
        /// numbers.
        /// </summary>
        /// <example><code>ReloadTuningMenu.Reload("Assets"); // the same as the menu item</code></example>
        public static void Reload(string folder)
        {
            LoadFromDisk(folder);

            if (!EditorApplication.isPlaying)
            {
                return;
            }

            // Any scene can be played, so there may be no GameRoot.
            GameRoot root = Object.FindAnyObjectByType<GameRoot>();
            if (root != null)
            {
                root.RereadTuning();
            }
        }

        /// <summary>Loads every tuning asset in a folder from disk. The file wins over unsaved edits.</summary>
        /// <example><code>
        /// ReloadTuningMenu.LoadFromDisk("Assets/TapHoa/Data");
        /// tunedValue.Reread(log);
        /// </code></example>
        public static void LoadFromDisk(string folder)
        {
            string[] paths = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith(folder + "/")
                    && p.EndsWith(".asset")
                    && typeof(TuningAsset).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(p)))
                .ToArray();

            foreach (string path in paths)
            {
                AssetDatabase.ImportAsset(
                    path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

                // Null when the file itself was deleted outside Unity.
                var asset = AssetDatabase.LoadAssetAtPath<TuningAsset>(path);
                if (asset != null)
                {
                    CopyFromFile(path, asset);
                }
            }
        }

        [MenuItem("TapHoa/Đọc lại số")]
        private static void ReloadAll() => Reload(AllAssets);

        // An import alone is not enough: it can keep the old numbers when an asset was deleted and made again
        // under the same name in one editor session.
        private static void CopyFromFile(string path, TuningAsset asset)
        {
            Object[] copies = InternalEditorUtility.LoadSerializedFileAndForget(path);
            EditorUtility.CopySerialized(copies.First(c => c is TuningAsset), asset);

            // The asset is now the same as its file.
            EditorUtility.ClearDirty(asset);

            foreach (Object copy in copies)
            {
                Object.DestroyImmediate(copy);
            }
        }
    }
}
