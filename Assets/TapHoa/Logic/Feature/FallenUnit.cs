using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a fallen unit does.</summary>
    /// <example><code>if (unit.State == FallState.None) Hide();</code></example>
    public enum FallState : byte
    {
        /// <summary>There is no unit.</summary>
        None,

        /// <summary>On its way down, or waiting for its turn on the shelf.</summary>
        Falling,

        /// <summary>On the floor. The shopkeeper can pick it up.</summary>
        Lying,

        /// <summary>Flying back to the shelf.</summary>
        Returning,
    }

    /// <summary>A unit that touched the floor, or left it.</summary>
    /// <example><code>fallen.Landed += unit => Play(unit.GoodId, unit.Place);</code></example>
    public readonly struct FallenUnitInfo
    {
        /// <summary>What it is.</summary>
        public readonly string GoodId;

        /// <summary>Where it lies on the floor.</summary>
        public readonly Vector2 Place;

        internal FallenUnitInfo(string goodId, Vector2 place)
        {
            GoodId = goodId;
            Place = place;
        }
    }

    /// <summary>
    /// One unit that fell from a shelf. The same objects are used for every fall, so a view may keep them. It only changes
    /// in <see cref="FallenGoods.Tick"/>. Main thread only.
    /// </summary>
    /// <example><code>float progress = unit.Motion.Progress(clock.GameTime);</code></example>
    public sealed class FallenUnit
    {
        internal FallenUnit()
        {
        }

        /// <summary>What it does now. The rest only means something when this is not None.</summary>
        public FallState State { get; internal set; }

        /// <summary>The shelf it belongs to.</summary>
        public string ShelfId => Ticket.ShelfId;

        /// <summary>What it is.</summary>
        public string GoodId => Ticket.GoodId;

        /// <summary>The slot of the shelf that it left, or goes back to.</summary>
        public int Slot { get; internal set; }

        /// <summary>Where it lies on the floor.</summary>
        public Vector2 Place { get; internal set; }

        /// <summary>Which way it lies, in degrees.</summary>
        public float Turn { get; internal set; }

        /// <summary>The fall or the way back, in game time.</summary>
        public TimedMotion Motion { get; internal set; }

        /// <summary>Where it fell out of a hand, in metres on the floor. Null for a unit from a shelf.</summary>
        public Vector2? From { get; internal set; }

        internal Ticket Ticket { get; set; }

        // It has made its sound on the floor.
        internal bool HasLanded { get; set; }
    }
}
