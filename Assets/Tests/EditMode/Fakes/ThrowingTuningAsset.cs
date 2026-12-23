using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>
    /// A tuning asset whose check breaks, as a bug in a real one would. File and class share a name, so it can be
    /// saved on disk.
    /// </summary>
    /// <example><code>var asset = ScriptableObject.CreateInstance&lt;ThrowingTuningAsset&gt;();</code></example>
    public sealed class ThrowingTuningAsset : TuningAsset<SampleTuning>
    {
        /// <summary>The message of the exception that <see cref="Check"/> throws.</summary>
        public const string FailureMessage = "the sample check is broken";

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) =>
            throw new InvalidOperationException(FailureMessage);

        /// <inheritdoc/>
        public override SampleTuning Read() => throw new InvalidOperationException(FailureMessage);
    }
}
