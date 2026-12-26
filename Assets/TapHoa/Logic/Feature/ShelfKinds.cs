using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What the kinds of shelves do. Main thread only.</summary>
    /// <example><code>float pull = kinds.PullOf(shelf.GoodId);</code></example>
    public interface IShelfKinds
    {
        /// <summary>The kind of a shelf with these goods. Wood until the player has bought a better one for them.</summary>
        ShelfKind KindOf(string goodId);

        /// <summary>How likely a guest who has enough takes one more of these goods, 0 to 1.</summary>
        float MoreChanceOf(string goodId);

        /// <summary>How much more these goods pull guests. 1 is a shelf of wood.</summary>
        float PullOf(string goodId);

        /// <summary>How likely a guest on the way to the counter takes one of these goods, 0 to 1.</summary>
        float CounterChanceOf(string goodId);
    }

    /// <summary>
    /// The <see cref="IShelfKinds"/> of the game. A kind is a pack: <see cref="PackShop"/> sells it and
    /// <see cref="Unlocks"/> keeps it. Rules: design/gdd/shelf-kinds.md. A question allocates nothing.
    /// </summary>
    /// <example><code>var kinds = new ShelfKinds(catalog, unlocks, shelfTuning);</code></example>
    public sealed class ShelfKinds : IShelfKinds
    {
        private readonly Dictionary<string, PackDef> _byGood = new Dictionary<string, PackDef>(StringComparer.Ordinal);
        private readonly IUnlocks _unlocks;
        private readonly ITuned<ShelfTuning> _tuning;
        private IFestivals _festivals;

        /// <summary>Reads which goods each kind is for. Of two kinds for the same goods the first one counts.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ShelfKinds(IItemCatalog catalog, IUnlocks unlocks, ITuned<ShelfTuning> tuning)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            _unlocks = unlocks ?? throw new ArgumentNullException(nameof(unlocks));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            foreach (PackDef pack in catalog.Packs)
            {
                foreach (string goodId in pack.ShelfGoods) _byGood.TryAdd(goodId, pack);
            }
        }

        /// <inheritdoc/>
        public ShelfKind KindOf(string goodId) =>
            goodId != null && _byGood.TryGetValue(goodId, out PackDef pack) && _unlocks.IsOpen(pack.Id)
                ? pack.Kind
                : ShelfKind.Wood;

        /// <inheritdoc/>
        public float MoreChanceOf(string goodId) => KindOf(goodId) switch
        {
            ShelfKind.IceBox => _tuning.Value.IceMore,
            ShelfKind.Freezer => _tuning.Value.FreezerMore,
            _ => 0f,
        };

        /// <inheritdoc/>
        public float PullOf(string goodId) =>
            (KindOf(goodId) == ShelfKind.Hanging ? _tuning.Value.HangPull : 1f) * (_festivals?.PullOf(goodId) ?? 1f);

        /// <summary>From now on goods of a festival pull more at that festival.</summary>
        public void Celebrate(IFestivals festivals) =>
            _festivals = festivals ?? throw new ArgumentNullException(nameof(festivals));

        /// <inheritdoc/>
        public float CounterChanceOf(string goodId) =>
            KindOf(goodId) == ShelfKind.CandyJar ? _tuning.Value.JarMore : 0f;
    }
}
