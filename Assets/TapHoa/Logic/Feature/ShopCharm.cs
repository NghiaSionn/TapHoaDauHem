using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// How nice the shop looks, and what guests give for it. Every different piece on the floor counts once, a rare toy
    /// more. Rules: design/gdd/checkout.md, tips. Main thread only.
    /// </summary>
    /// <example><code>int tip = charm.TipFor(paid.Total);</code></example>
    public sealed class ShopCharm
    {
        private readonly IShopLayoutRead _layout;
        private readonly IItemCatalog _catalog;
        private readonly IRandom _random;
        private readonly ITuned<CheckoutTuning> _tuning;
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);

        private Litter _litter;

        /// <summary>Takes the pieces it counts and the chance it plays with.</summary>
        public ShopCharm(
            IShopLayoutRead layout, IItemCatalog catalog, IRandom random, ITuned<CheckoutTuning> tuning)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        /// <summary>Counts the different pieces that stand in the shop now. Looks at all of them, so not every frame.</summary>
        public int Count()
        {
            _seen.Clear();
            int points = 0;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (_seen.Add(placed[i].DecorId) && _catalog.TryGetDecor(placed[i].DecorId, out DecorDef decor))
                {
                    points += PointsOf(decor.Rarity);
                }
            }

            return points;
        }

        /// <summary>From now on litter on the floor costs tips. It comes after the checkout, which it listens to.</summary>
        /// <example><code>charm.LookAtTheFloor(litter);</code></example>
        public void LookAtTheFloor(Litter litter) => _litter = litter ?? throw new ArgumentNullException(nameof(litter));

        /// <summary>Returns the chance of a tip for this many points, 0 to 1. It grows ever more slowly.</summary>
        public float ChanceAt(int points) => points <= 0 ? 0f : points / (points + _tuning.Value.TipHalfPoints);

        /// <summary>Returns what the guest gives on top of the bill, in thousands of đồng. Often 0.</summary>
        public int TipFor(int total)
        {
            if (total <= 0) return 0;

            float chance = ChanceAt(Count()) * (_litter?.TipFactor ?? 1f);
            if (chance <= 0f || _random.Next01() >= chance) return 0;
            return Math.Max(1, (int)MathF.Round(total * _tuning.Value.TipShare, MidpointRounding.AwayFromZero));
        }

        private static int PointsOf(DecorRarity rarity) => rarity switch
        {
            DecorRarity.Rare => 2,
            DecorRarity.Epic => 4,
            _ => 1,
        };
    }
}
