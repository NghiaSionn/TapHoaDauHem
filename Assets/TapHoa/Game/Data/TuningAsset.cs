using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The part of a tuning asset that does not depend on the type of its numbers, so GameRoot can keep every
    /// asset in one list. Inherit from <see cref="TuningAsset{T}"/>, not from this class.
    /// </summary>
    public abstract class TuningAsset : ScriptableObject
    {
        /// <summary>
        /// Adds every problem of the current numbers to <paramref name="problems"/>, with the asset's name as the
        /// source. Only calls pure functions in Logic, changes nothing and does not throw for bad numbers.
        /// </summary>
        /// <example><code>
        /// public override void Check(List&lt;DataProblem&gt; problems) =>
        ///     WalkRules.Check(_walkSpeed, name, problems);
        /// </code></example>
        public abstract void Check(List<DataProblem> problems);

        /// <summary>Reads the asset for the first time. Call it only after a check without an error.</summary>
        internal abstract TunedValue CreateTunedValue();
    }

    /// <summary>
    /// Balance numbers that are edited in the Inspector and copied to an immutable class of Logic. The asset
    /// keeps no copy of what it gave out. Rules: ADR-0003, sections 2 and 6. Main thread only.
    /// </summary>
    /// <typeparam name="T">The immutable class. GameRoot takes one asset for each.</typeparam>
    /// <example><code>
    /// [CreateAssetMenu(menuName = "TapHoa/Walk Tuning")]
    /// public sealed class WalkTuningAsset : TuningAsset&lt;WalkTuning&gt;
    /// {
    ///     [SerializeField, Tooltip("Metres per second.")]
    ///     private float _walkSpeed = 2f;
    ///
    ///     public override void Check(List&lt;DataProblem&gt; problems) =>
    ///         WalkRules.Check(_walkSpeed, name, problems);
    ///
    ///     public override WalkTuning Read() => new WalkTuning(_walkSpeed);
    /// }
    /// </code></example>
    public abstract class TuningAsset<T> : TuningAsset where T : class
    {
        /// <summary>
        /// Copies the current numbers to a new object. May throw when <see cref="TuningAsset.Check"/> reports an
        /// error, so check first.
        /// </summary>
        /// <example><code>WalkTuning numbers = walkTuningAsset.Read();</code></example>
        public abstract T Read();

        internal sealed override TunedValue CreateTunedValue() => new TunedValue<T>(this);
    }
}
