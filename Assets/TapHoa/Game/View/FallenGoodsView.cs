using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The units that fell from a shelf: they fall, jump twice, lie on their side and fly back. It only reads. Main thread
    /// only. Look: design/gdd/falling-goods.md.
    /// </summary>
    /// <example><code>
    /// fallenGoodsView.Bind(fallen, shelfViews, goodModels, clock);
    /// fallenGoodsView.LateTick();
    /// </code></example>
    public sealed class FallenGoodsView : GameView
    {
        // Once around and a quarter, so it ends on its side. Degrees.
        private const float Roll = 450f;
        // Bigger on the floor, so a phone shows it. Times the size on the shelf.
        private const float FloorSize = 1.4f;
        private const float FlyArc = 0.35f;

        // Of a unit that falls out of a hand. Metres.
        private const float HandHeight = 0.7f;

        // The floor may have a rug on it. Metres.
        private const float RugHeight = 0.02f;

        private FallenGoods _fallen;
        private IReadOnlyList<ShelfView> _shelves;
        private IGameClock _clock;
        private UnitModel[] _models;
        private Dictionary<string, Bounds> _sizes;

        /// <summary>Makes the models. Call it after the shelves have their goods.</summary>
        /// <param name="fallen">The rules.</param>
        /// <param name="shelves">For the places of the slots.</param>
        /// <param name="goods">The model of each kind of goods.</param>
        /// <param name="clock">The fall runs in game time.</param>
        /// <example><code>view.Bind(fallen, shelfViews, goodModels, clock);</code></example>
        public void Bind(
            FallenGoods fallen, IReadOnlyList<ShelfView> shelves, IReadOnlyList<GoodModel> goods, IGameClock clock)
        {
            _fallen = fallen;
            _shelves = shelves;
            _clock = clock;
            _models = new UnitModel[fallen.Units.Count];
            for (int i = 0; i < _models.Length; i++) _models[i] = new UnitModel("Fallen Unit " + i, transform, goods);
            _sizes = new Dictionary<string, Bounds>(goods.Count);
            foreach (GoodModel good in goods) _sizes[good.Good.ToSource().Id] = Measure(good.transform);
        }

        /// <inheritdoc/>
        public override void Unbind() => _fallen = null;

        /// <summary>Puts every unit at its place. Call it once in each frame, after the shelves.</summary>
        /// <example><code>fallenGoodsView.LateTick();</code></example>
        public void LateTick()
        {
            for (int i = 0; i < _models.Length; i++) Show(_fallen.Units[i], _models[i]);
        }

        private void Show(FallenUnit unit, UnitModel model)
        {
            if (unit.State == FallState.None)
            {
                model.Show(null);
                return;
            }

            model.Show(unit.GoodId);
            Bounds size = _sizes[unit.GoodId];
            Quaternion side = Quaternion.Euler(0f, unit.Turn, 90f);

            // Its middle, on the shelf and on the floor.
            ShelfView shelf = Find(unit.ShelfId);
            Quaternion upright = shelf.SlotRotation(unit.Slot);
            Vector3 onShelf = shelf.SlotPosition(unit.Slot) + upright * size.center;
            Vector3 onFloor = FloorSpace.ToUnity(unit.Place, size.extents.x * FloorSize + RugHeight);
            float progress = unit.Motion.Progress(_clock.GameTime);
            Vector3 middle;
            Quaternion turn;
            float scale;
            if (unit.State == FallState.Returning)
            {
                NVector3 place = FlightMath.Arc(ToLogic(onFloor), ToLogic(onShelf), FlyArc, progress);
                middle = new Vector3(place.X, place.Y, place.Z);
                turn = Quaternion.Slerp(side, upright, progress);
                scale = Mathf.Lerp(FloorSize, 1f, progress);
            }
            else
            {
                float along = FallMath.Along(progress);
                if (unit.From.HasValue) onShelf = FloorSpace.ToUnity(unit.From.Value, HandHeight);
                middle = Vector3.Lerp(onShelf, onFloor, along);
                middle.y = onFloor.y + FallMath.Height(onShelf.y - onFloor.y, progress);
                scale = Mathf.Lerp(1f, FloorSize, along);
                turn = Quaternion.Slerp(upright, Quaternion.Euler(0f, unit.Turn, 0f), along)
                    * Quaternion.Euler(0f, 0f, Roll * along);
            }

            model.Root.localScale = Vector3.one * scale;
            model.Root.SetPositionAndRotation(middle - turn * size.center * scale, turn);
        }

        private ShelfView Find(string shelfId)
        {
            for (int i = 0; i < _shelves.Count; i++)
            {
                if (_shelves[i].ShelfId == shelfId) return _shelves[i];
            }

            throw new KeyNotFoundException($"No view shows the shelf {shelfId}");
        }

        private static NVector3 ToLogic(Vector3 place) => new NVector3(place.x, place.y, place.z);

        // From the origin of the model, which stands at the bottom.
        private static Bounds Measure(Transform model)
        {
            var size = new Bounds();
            bool isFirst = true;
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.sharedMesh == null) continue;

                Matrix4x4 toModel = model.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Bounds mesh = part.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
                    Vector3 point = toModel.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, sign));
                    if (isFirst) size = new Bounds(point, Vector3.zero);
                    else size.Encapsulate(point);
                    isFirst = false;
                }
            }

            return size;
        }
    }
}
