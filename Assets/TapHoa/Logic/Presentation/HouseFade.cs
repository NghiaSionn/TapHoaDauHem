using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// How much of the wall to the street and of the roof is there. The house is whole while the shopkeeper is out on
    /// the street, and open while the shopkeeper is inside or decorates. Rules: design/gdd/shop-layout.md, core rule 2.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// fade.Tick(shopkeeper.Position.Y, decorateMode.IsActive, realTime.RealDelta);
    /// ShowHouse(fade.Shown);
    /// </code></example>
    public sealed class HouseFade
    {
        // Metres from the point inside the door to the street. Two lines, so nobody flickers on the doorstep.
        private const float OutAt = 1.15f;
        private const float InAt = 0.6f;

        private readonly float _doorZ;
        private readonly float _fadeTime;
        private float _firstLook;
        private bool _isOut;

        /// <summary>Starts with a whole house, so the player first sees where the shop is.</summary>
        /// <param name="doorZ">How far from the street the door of the map is, in metres.</param>
        /// <param name="firstLook">Seconds the house stays whole at the start.</param>
        /// <param name="fadeTime">Seconds to come or go.</param>
        /// <example><code>var fade = new HouseFade(layout.Anchors.Door.Y, 0.9f, 0.4f);</code></example>
        public HouseFade(float doorZ, float firstLook, float fadeTime)
        {
            if (!(firstLook >= 0f)) throw new ArgumentOutOfRangeException(nameof(firstLook));
            if (!(fadeTime > 0f)) throw new ArgumentOutOfRangeException(nameof(fadeTime));

            _doorZ = doorZ;
            _firstLook = firstLook;
            _fadeTime = fadeTime;
        }

        /// <summary>1 is a whole house, 0 an open one.</summary>
        public float Shown { get; private set; } = 1f;

        /// <summary>Moves on by one frame. Allocates nothing.</summary>
        /// <param name="shopkeeperZ">Where the shopkeeper stands, in metres. The street is the smaller side.</param>
        /// <param name="isDecorating">Whether the player has to see every cell.</param>
        /// <param name="deltaTime">Seconds since the frame before.</param>
        /// <example><code>fade.Tick(keeper.Position.Y, false, 0.033f);</code></example>
        public void Tick(float shopkeeperZ, bool isDecorating, float deltaTime)
        {
            float outside = _doorZ - shopkeeperZ;
            if (outside > OutAt) _isOut = true;
            else if (outside < InAt) _isOut = false;

            if (_firstLook > 0f && !isDecorating)
            {
                _firstLook -= deltaTime;
                return;
            }

            _firstLook = 0f;
            float step = deltaTime / _fadeTime;
            Shown = _isOut && !isDecorating ? Math.Min(1f, Shown + step) : Math.Max(0f, Shown - step);
        }
    }
}
