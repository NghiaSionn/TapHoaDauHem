using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Gives every sound file the import settings of its folder. ADR-0011, section 8: short sounds are ready in
    /// memory, long ones are read while they play.
    /// </summary>
    /// <example><code>AssetDatabase.ImportAsset(SoundImporter.SfxFolder + "/press_1.wav");</code></example>
    public sealed class SoundImporter : AssetPostprocessor
    {
        /// <summary>Everything made for the ears.</summary>
        public const string Folder = DataCheck.ProjectFolder + "/Audio";

        /// <summary>Short sounds, in mono.</summary>
        public const string SfxFolder = Folder + "/Sfx";

        /// <summary>Backgrounds and music, in stereo.</summary>
        public const string LoopFolder = Folder + "/Loops";

        private void OnPreprocessAudio()
        {
            bool isShort = assetPath.StartsWith(SfxFolder + "/");
            if (!isShort && !assetPath.StartsWith(LoopFolder + "/")) return;

            var importer = (AudioImporter)assetImporter;

            // Unity makes a mono file louder when it mixes it itself. The check asks for mono files instead.
            importer.forceToMono = false;
            importer.loadInBackground = false;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = isShort ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = isShort ? 0.7f : 0.4f,
                sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate,
                sampleRateOverride = 44100,
                preloadAudioData = isShort,
            };
        }
    }
}
