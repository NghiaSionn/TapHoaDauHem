using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Logic.Foundation;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The part of <see cref="TunedValue{T}"/> that does not depend on the type of the numbers, so GameRoot can
    /// keep them all in one list.
    /// </summary>
    public abstract class TunedValue
    {
        private protected TunedValue()
        {
        }

        /// <summary>The type that systems ask for.</summary>
        internal abstract Type ValueType { get; }

#if UNITY_EDITOR
        /// <summary>
        /// Editor only. Calls <see cref="Reread"/> when the asset was edited since the last read, and allocates
        /// nothing when it was not. Misses a change that was also saved between two calls, because the count of
        /// edits can then be the same. GameRoot calls <see cref="Reread"/> when Play resumes from a pause for
        /// this reason.
        /// </summary>
        /// <example><code>tunedValue.RereadIfChanged(log); // start of every Update</code></example>
        public abstract void RereadIfChanged(ILog log);

        /// <summary>
        /// Editor only. Checks the asset and takes its numbers. When a rule is broken the old numbers stay and
        /// one error is logged. The same goes for a deleted asset. Numbers with only warnings are used, and one
        /// warning is logged.
        /// </summary>
        /// <example><code>tunedValue.Reread(log); // after loading the asset from disk again</code></example>
        public abstract void Reread(ILog log);
#endif

        /// <summary>Returns every problem of one severity on one line, or an empty string.</summary>
        internal static string Describe(IEnumerable<DataProblem> problems, Severity severity) =>
            string.Join("; ", problems.Where(p => p.Severity == severity).Select(p => $"{p.Source}: {p.Message}"));
    }

    /// <summary>
    /// Holds the numbers read from one <see cref="TuningAsset{T}"/>. In a build they never change. In the editor
    /// they follow the asset while the game plays. Rules: ADR-0003, section 6. Main thread only.
    /// </summary>
    /// <example><code>
    /// var tuned = new TunedValue&lt;WalkTuning&gt;(walkTuningAsset);
    /// var shopkeeper = new Shopkeeper(tuned); // takes an ITuned&lt;WalkTuning&gt;
    /// </code></example>
    public sealed class TunedValue<T> : TunedValue, ITuned<T> where T : class
    {
#if UNITY_EDITOR
        private readonly List<DataProblem> _problems = new List<DataProblem>();
        private readonly TuningAsset<T> _asset;

        // Unity does not give the name of a deleted asset.
        private readonly string _assetName;

        private int _seenDirtyCount;
#endif

        /// <summary>Reads <paramref name="asset"/>, which must have passed its check.</summary>
        public TunedValue(TuningAsset<T> asset)
        {
            Value = asset.Read();
#if UNITY_EDITOR
            _asset = asset;
            _assetName = asset.name;
            _seenDirtyCount = EditorUtility.GetDirtyCount(asset);
#endif
        }

        /// <inheritdoc/>
        public T Value { get; private set; }

        internal override Type ValueType => typeof(T);

#if UNITY_EDITOR
        /// <inheritdoc/>
        public override void RereadIfChanged(ILog log)
        {
            // Saving sets the count back to 0, so a lower count is a change too.
            if (EditorUtility.GetDirtyCount(_asset) != _seenDirtyCount)
            {
                Reread(log);
            }
        }

        /// <inheritdoc/>
        public override void Reread(ILog log)
        {
            // Also when a rule is broken, so each edit logs one error instead of one per frame.
            _seenDirtyCount = EditorUtility.GetDirtyCount(_asset);

            if (_asset == null)
            {
                log.Error($"Tuning asset {_assetName} was deleted, the old numbers stay");
                return;
            }

            _problems.Clear();
            _asset.Check(_problems);

            string errors = Describe(_problems, Severity.Error);
            if (errors.Length > 0)
            {
                log.Error("Tuning rules broken, the old numbers stay: " + errors);
                return;
            }

            Value = _asset.Read();

            string warnings = Describe(_problems, Severity.Warning);
            if (warnings.Length > 0)
            {
                log.Warning("Tuning warnings: " + warnings);
            }
        }
#endif
    }
}
