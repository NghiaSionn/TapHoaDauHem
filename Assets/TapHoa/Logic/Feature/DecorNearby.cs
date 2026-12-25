using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a customer finds around: new decor to like and cells to stand on. Allocates nothing.</summary>
    internal sealed class DecorNearby
    {
        private readonly IShopLayoutRead _layout;
        private readonly IItemCatalog _catalog;

        public DecorNearby(IShopLayoutRead layout, IItemCatalog catalog)
        {
            _layout = layout;
            _catalog = catalog;
        }

        /// <summary>Finds the nearest piece with hearts left that is nearer than the radius.</summary>
        /// <param name="seenId">The piece this customer has looked at already, or 0.</param>
        public bool TryFindNew(Vector2 place, float radius, int seenId, out int pieceId, out Vector2 middle)
        {
            pieceId = 0;
            middle = default;
            float best = radius * radius;
            IReadOnlyList<PlacedDecor> pieces = _layout.Placed;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i].HeartsLeft <= 0 || pieces[i].Id == seenId) continue;

                Vector2 center = MiddleOf(pieces[i]);
                float distance = Vector2.DistanceSquared(place, center);
                if (distance >= best) continue;

                best = distance;
                pieceId = pieces[i].Id;
                middle = center;
            }

            return pieceId != 0;
        }

        /// <summary>
        /// Picks a floor cell at random: beside a piece of decor when there is one, else anywhere in the shop.
        /// </summary>
        public bool TryPickCell(IRandom random, float radius, out Vector2 place)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool isNearDecor = pass == 0;
                int count = Count(isNearDecor, radius, -1, out _);
                if (count == 0) continue;

                Count(isNearDecor, radius, random.Range(0, count), out place);
                return true;
            }

            place = default;
            return false;
        }

        /// <summary>
        /// Finds the cell nearest to the door where someone can stand and look at a place: nearer than the radius, and
        /// without standing decor on it.
        /// </summary>
        public bool TryFindPlaceBeside(Vector2 middle, float radius, Vector2 door, out Vector2 place)
        {
            place = default;
            float best = float.PositiveInfinity;
            for (int z = 0; z < _layout.Depth; z++)
            {
                for (int x = 0; x < _layout.Width; x++)
                {
                    var cell = new Cell(x, z);
                    if (!_layout.IsOpen(cell) || _layout.HasStandingDecor(cell)) continue;

                    Vector2 center = _layout.CellCenter(cell);
                    if (Vector2.DistanceSquared(center, middle) >= radius * radius) continue;

                    float distance = Vector2.DistanceSquared(center, door);
                    if (distance >= best) continue;

                    best = distance;
                    place = center;
                }
            }

            return !float.IsPositiveInfinity(best);
        }

        // Counts the cells that fit, and gives back the one with this number.
        private int Count(bool isNearDecor, float radius, int wanted, out Vector2 place)
        {
            place = default;
            int count = 0;
            for (int z = 0; z < _layout.Depth; z++)
            {
                for (int x = 0; x < _layout.Width; x++)
                {
                    var cell = new Cell(x, z);
                    if (_layout.KindAt(cell) != CellKind.Floor || !_layout.IsOpen(cell)) continue;

                    Vector2 center = _layout.CellCenter(cell);
                    if (isNearDecor && (_layout.HasStandingDecor(cell) || !IsNearDecor(center, radius))) continue;

                    if (count == wanted) place = center;
                    count++;
                }
            }

            return count;
        }

        private bool IsNearDecor(Vector2 place, float radius)
        {
            IReadOnlyList<PlacedDecor> pieces = _layout.Placed;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (Vector2.DistanceSquared(place, MiddleOf(pieces[i])) < radius * radius) return true;
            }

            return false;
        }

        /// <summary>The middle of all cells the piece takes.</summary>
        public Vector2 MiddleOf(PlacedDecor piece)
        {
            Vector2 first = _layout.CellCenter(piece.Origin);
            if (!_catalog.TryGetDecor(piece.DecorId, out DecorDef decor)) return first;

            bool isTurned = piece.Facing == Facing.Deg90 || piece.Facing == Facing.Deg270;
            var size = new Vector2(
                isTurned ? decor.Depth : decor.Width, isTurned ? decor.Width : decor.Depth);
            return first + (size - Vector2.One) * (ShopMap.CellSize / 2f);
        }
    }
}
