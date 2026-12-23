using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of saving, edited in the Inspector. Rules: design/gdd/save-load.md, Tuning Knobs.
    /// Main thread only.
    /// </summary>
    /// <example><code>SaveTuning numbers = saveTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Save Tuning")]
    public sealed class SaveTuningAsset : TuningAsset<SaveTuning>
    {
        [SerializeField, Range(15f, 120f), Tooltip("Seconds of play between two saves when nothing else saves.")]
        private float _autosaveInterval = 30f;

        [SerializeField, Range(0.5f, 5f), Tooltip("Seconds between the end of one save and the start of the next.")]
        private float _minSaveGap = 1f;

        [SerializeField, Range(10f, 100f), Tooltip("A development build warns when the file is bigger, in KB.")]
        private float _maxFileKilobytes = 20f;

        [SerializeField, Range(20f, 100f), Tooltip("A development build warns when a save takes longer, in ms.")]
        private float _maxSaveMilliseconds = 50f;

        [SerializeField, Range(2f, 10f), Tooltip("A development build warns when collecting the data takes longer, in ms.")]
        private float _maxCaptureMilliseconds = 5f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => SaveTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override SaveTuning Read() => new SaveTuning(
            _autosaveInterval, _minSaveGap, _maxFileKilobytes, _maxSaveMilliseconds, _maxCaptureMilliseconds);
    }
}
