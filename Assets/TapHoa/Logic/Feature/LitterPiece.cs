using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a piece of litter does now.</summary>
    public enum LitterState : byte
    {
        /// <summary>It is not there.</summary>
        None,

        /// <summary>On its way from the hand to the floor.</summary>
        Falling,

        /// <summary>Waits for somebody with a broom.</summary>
        Lying,

        /// <summary>On its way from the hand into a bin.</summary>
        ToBin,

        /// <summary>Being swept away.</summary>
        Swept,
    }

    /// <summary>One piece of litter. Only <see cref="Litter"/> changes it.</summary>
    /// <example><code>float progress = piece.Motion.Progress(clock.GameTime);</code></example>
    public sealed class LitterPiece
    {
        internal LitterPiece()
        {
        }

        /// <summary>What it does now.</summary>
        public LitterState State { get; internal set; }

        /// <summary>Counts up with each piece, so the eyes can choose what it is.</summary>
        public int Kind { get; internal set; }

        /// <summary>Where the guest let it go, in metres on the floor.</summary>
        public Vector2 From { get; internal set; }

        /// <summary>Where it lies or the bin stands, in metres on the floor.</summary>
        public Vector2 Place { get; internal set; }

        /// <summary>How it is turned around the up axis. Degrees.</summary>
        public float Turn { get; internal set; }

        /// <summary>The fall, or the sweeping. In game time.</summary>
        public TimedMotion Motion { get; internal set; }
    }
}
