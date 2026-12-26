using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>A stack that a guest goes to for a basket.</summary>
    internal readonly struct BasketStack
    {
        public readonly int PieceId;
        public readonly Vector2 Beside;
        public readonly Vector2 Middle;

        public BasketStack(int pieceId, Vector2 beside, Vector2 middle)
        {
            PieceId = pieceId;
            Beside = beside;
            Middle = middle;
        }
    }

    /// <summary>
    /// The stacks of baskets that the player put in the shop: a guest with a basket buys more. design/gdd/baskets.md.
    /// Main thread only.
    /// </summary>
    /// <example><code>customers.LetCarry(new Baskets(layout, catalog, pathfinder, random, tuning));</code></example>
    public sealed class Baskets
    {
        // From the middle of a stack to the cell where a guest stands: a cell and its corners.
        private const float BesideRadius = 1.1f;

        private readonly IShopLayoutRead _layout;
        private readonly IPathfinder _pathfinder;
        private readonly IRandom _random;
        private readonly ITuned<BasketTuning> _tuning;
        private readonly DecorNearby _decor;
        private readonly List<Vector2> _way = new List<Vector2>(64);

        // Who has a basket of which piece, also on the way to it. Both lists always have the same length.
        private readonly List<int> _guests = new List<int>(16);
        private readonly List<int> _pieces = new List<int>(16);

        /// <summary>With every basket on its stack.</summary>
        public Baskets(
            IShopLayoutRead layout, IItemCatalog catalog, IPathfinder pathfinder, IRandom random,
            ITuned<BasketTuning> tuning)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _decor = new DecorNearby(layout, catalog ?? throw new ArgumentNullException(nameof(catalog)));
        }

        /// <summary>A guest has taken a basket. The place of the stack, in metres.</summary>
        public event Action<Vector2> Taken;

        /// <summary>How many baskets are away from their stacks, also those of guests on the way.</summary>
        public int UsedCount => _guests.Count;

        internal int Room => _tuning.Value.Room;

        internal float TakeTime => _tuning.Value.TakeTime;

        // Keeps a basket of the nearest stack for the guest.
        internal bool TryKeep(int customerId, Vector2 from, out BasketStack stack)
        {
            stack = default;
            float best = float.PositiveInfinity;
            IReadOnlyList<PlacedDecor> placed = _layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].DecorId != _tuning.Value.StackDecor || UsedOf(placed[i].Id) >= _tuning.Value.PerStack) continue;

                Vector2 middle = _decor.MiddleOf(placed[i]);
                float distance = Vector2.DistanceSquared(from, middle);
                if (distance >= best || !_decor.TryFindPlaceBeside(middle, BesideRadius, from, out Vector2 beside)
                    || !_pathfinder.TryFindPath(from, beside, _way)) continue;

                best = distance;
                stack = new BasketStack(placed[i].Id, beside, middle);
            }

            // Drawn only when there is a basket, so a shop without one plays as before.
            if (float.IsPositiveInfinity(best) || _random.Next01() >= _tuning.Value.Chance) return false;

            _guests.Add(customerId);
            _pieces.Add(stack.PieceId);
            return true;
        }

        // Returns how many units more the guest wants now.
        internal int Take(in BasketStack stack)
        {
            Taken?.Invoke(stack.Middle);
            return _random.Range(1, _tuning.Value.ExtraWants + 1);
        }

        // Back on its stack. Nothing happens for a guest without one.
        internal void Return(int customerId)
        {
            int index = _guests.IndexOf(customerId);
            if (index < 0) return;

            _guests.RemoveAt(index);
            _pieces.RemoveAt(index);
        }

        private int UsedOf(int pieceId)
        {
            int count = 0;
            foreach (int piece in _pieces)
            {
                if (piece == pieceId) count++;
            }

            return count;
        }
    }
}
