using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The loudspeaker calls guests from the street when the shopkeeper walks past it: design/gdd/street-call.md.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// var call = new StreetCall(layout, catalog, shopkeeper, clock, saves, tuning);
    /// customers.Hear(call);
    /// </code></example>
    public sealed class StreetCall
    {
        private readonly IShopLayoutRead _layout;
        private readonly IShopkeeper _shopkeeper;
        private readonly IGameClock _clock;
        private readonly ISaveService _saves;
        private readonly ITuned<CallTuning> _tuning;
        private readonly DecorNearby _decor;

        private double _endsAt = double.NegativeInfinity;
        private double _restsUntil = double.NegativeInfinity;

        /// <summary>Rested, whatever happened before the game was closed.</summary>
        public StreetCall(
            IShopLayoutRead layout, IItemCatalog catalog, IShopkeeper shopkeeper, IGameClock clock, ISaveService saves,
            ITuned<CallTuning> tuning)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _shopkeeper = shopkeeper ?? throw new ArgumentNullException(nameof(shopkeeper));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _decor = new DecorNearby(layout, catalog ?? throw new ArgumentNullException(nameof(catalog)));
        }

        /// <summary>It begins to call. The place of the loudspeaker, in metres.</summary>
        public event Action<Vector2> Started;

        /// <summary>True while it calls.</summary>
        public bool IsCalling { get; private set; }

        /// <summary>True when there is a loudspeaker that has rested enough.</summary>
        public bool IsReady { get; private set; }

        /// <summary>The loudspeaker that calls, or else the first one. Only when one of the two above is true.</summary>
        public Vector2 Place { get; private set; }

        /// <summary>So many times more guests come now.</summary>
        public float GuestFactor => IsCalling ? _tuning.Value.GuestFactor : 1f;

        /// <summary>Call once for each frame.</summary>
        public void Tick()
        {
            if (!_saves.IsLoaded || _clock.IsPaused) return;

            double now = _clock.GameTime;
            bool hasOne = TryFind(out Vector2 place, out float distance);
            if (!hasOne)
            {
                IsCalling = IsReady = false;
                return;
            }

            if (IsCalling && !Deadline.IsReached(now, _endsAt)) return;

            IsCalling = false;
            Place = place;
            IsReady = Deadline.IsReached(now, _restsUntil);
            if (!IsReady || distance > _tuning.Value.Radius) return;

            IsReady = false;
            IsCalling = true;
            _endsAt = now + _tuning.Value.CallTime;
            _restsUntil = _endsAt + _tuning.Value.RestTime;
            Started?.Invoke(place);
        }

        // The one nearest to the shopkeeper. No foreach: over an interface it allocates.
        private bool TryFind(out Vector2 place, out float distance)
        {
            place = default;
            distance = float.PositiveInfinity;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].DecorId != _tuning.Value.Decor) continue;

                Vector2 middle = _decor.MiddleOf(placed[i]);
                float far = Vector2.Distance(middle, _shopkeeper.Position);
                if (far >= distance) continue;

                distance = far;
                place = middle;
            }

            return !float.IsPositiveInfinity(distance);
        }
    }
}
