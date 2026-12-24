using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Checks the sound bank and every sound file. Rules: design/gdd/asmr-audio.md, rules 13, 17 and 18.
    /// </summary>
    /// <example><code>SoundCheck.Run("Assets/TapHoa", problems);</code></example>
    public static class SoundCheck
    {
        /// <summary>Names the source and the license of every file.</summary>
        public const string LicenseName = "LICENSES.md";

        /// <summary>Adds a problem for each file without a license, a stereo sound and a mistake in the bank.</summary>
        /// <param name="rootFolder">The folder with the data and, in its Audio folder, the files.</param>
        public static void Run(string rootFolder, List<DataProblem> problems)
        {
            List<AudioTuningAsset> tunings = Find<AudioTuningAsset>(rootFolder);
            foreach (SoundBankAsset bank in Find<SoundBankAsset>(rootFolder))
            {
                bank.Check(problems);
                foreach (AudioTuningAsset tuning in tunings) bank.CheckBars(tuning.Read().MusicBpm, problems);
            }

            string audio = rootFolder + "/Audio";
            if (!AssetDatabase.IsValidFolder(audio)) return;

            string licensePath = audio + "/" + LicenseName;
            CheckFiles(
                AssetDatabase.FindAssets("t:AudioClip", new[] { audio })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(path => (path, AssetDatabase.LoadAssetAtPath<AudioClip>(path).channels)),
                File.Exists(licensePath) ? File.ReadAllText(licensePath) : "", problems);
        }

        /// <summary>Checks the files alone.</summary>
        /// <param name="files">Path and number of channels.</param>
        /// <param name="licenses">The text of the license file. Each file name must be in it.</param>
        public static void CheckFiles(
            IEnumerable<(string Path, int Channels)> files, string licenses, List<DataProblem> problems)
        {
            var listed = new HashSet<string>(
                licenses.Split('|', '\n').Select(cell => cell.Trim().Trim('`')), StringComparer.Ordinal);
            foreach ((string path, int channels) in files.OrderBy(file => file.Path, StringComparer.Ordinal))
            {
                string file = Path.GetFileName(path);
                if (!listed.Contains(file)) Add(problems, file, $"has no line in {LicenseName}");

                bool isShort = path.Contains("/Audio/Sfx/");
                if (isShort && channels != 1) Add(problems, file, "a short sound must be mono");
                if (!isShort && channels != 2) Add(problems, file, "a background must be stereo");
            }
        }

        private static List<T> Find<T>(string folder) where T : ScriptableObject =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .ToList();

        private static void Add(List<DataProblem> problems, string source, string message) =>
            problems.Add(new DataProblem(Severity.Error, source, message));
    }
}
