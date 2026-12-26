using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The helper who fills the shelves, with the box in the hands. It only reads. Rules: design/gdd/helpers.md. Main
    /// thread only.
    /// </summary>
    /// <example><code>stockerView.LateTick(); // once per frame, before the shelves</code></example>
    public sealed class StockerView : GameView
    {
        // Metres, seconds and degrees.
        private const float StepsPerMetre = 1.25f;
        private const float BounceFadeTime = 0.12f;
        private const float TurnSpeed = 540f;
        private const float CarryAngle = 65f;
        private const float FillAngle = 95f;
        private const float BoxDrop = 0.12f;

        [SerializeField, Tooltip("Stands where the helper waits for work. Its guests are the people who help.")]
        private CustomerModel _model;

        [SerializeField, Tooltip("The box in the hands. Not a child of the model.")]
        private BoxModel _box;

        private readonly List<ItemFlewInfo> _flights = new List<ItemFlewInfo>(4);

        private IStockHelper _stocker;
        private IHelpers _helpers;
        private IReadOnlyList<HelperHabit> _habits;
        private IReadOnlyList<ShelfView> _shelves;
        private IItemCatalog _catalog;
        private ItemVisuals _visuals;
        private IGameClock _clock;
        private ITuned<CarryTuning> _carryTuning;
        private ITuned<SharedTuning> _shared;
        private HelperFigure _figure;
        private GameObject _boxObject;
        private string _goodId;
        private System.Numerics.Vector2 _last;
        private float _steps;
        private float _bounce;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _model != null && _model.HasAllParts && _box != null && _box.HasAllParts;

        /// <summary>Whether there are clothes for this one. The check before a build reads it.</summary>
        /// <example><code>bool isDressed = view.HasClothes("help_teo");</code></example>
        public bool HasClothes(string personId) => _model != null && _model.HasGuest(personId);

        /// <summary>Where the helper waits for work, in metres on the floor. Before <see cref="Bind"/>.</summary>
        /// <example><code>var stocker = new StockHelper(..., view.ReadHome(), ...);</code></example>
        public System.Numerics.Vector2 ReadHome() => FloorSpace.ToFloor(_model.transform.position);

        /// <summary>Connects the view.</summary>
        /// <param name="habits">What each of them does without work, in the order of the helpers.</param>
        public void Bind(
            IStockHelper stocker, IHelpers helpers, IReadOnlyList<HelperHabit> habits, IReadOnlyList<ShelfView> shelves,
            IItemCatalog catalog, ItemVisuals visuals, IGameClock clock, ITuned<CarryTuning> carryTuning,
            ITuned<SharedTuning> shared)
        {
            _stocker = stocker;
            _helpers = helpers;
            _habits = habits;
            _shelves = shelves;
            _catalog = catalog;
            _visuals = visuals;
            _clock = clock;
            _carryTuning = carryTuning;
            _shared = shared;
            _figure = new HelperFigure(_model);
            _last = stocker.Position;
            _boxObject = _box.gameObject;

            // Dressed once here: Unity allocates for each part the first time a script asks for it.
            if (catalog.GoodsOnSale.Count > 0) Dress(catalog.GoodsOnSale[0].Id);
            _boxObject.SetActive(false);
            _stocker.UnitFlew += _flights.Add;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_stocker == null) return;

            _stocker.UnitFlew -= _flights.Add;
            _stocker = null;
        }

        /// <summary>Moves the helper and the box. Allocates nothing.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            int person = PersonAtWork();
            _figure.Wear(person < 0 ? null : _helpers.All[person], person < 0 ? default : _habits[person], now);
            if (_figure.IsThere) DrawPerson(now);
            DrawBox();
            foreach (ItemFlewInfo flight in _flights) Launch(flight);
            _flights.Clear();
        }

        private int PersonAtWork()
        {
            HelperDef worker = _helpers.At(HelperRole.Shelves);
            for (int i = 0; i < _helpers.All.Count; i++)
            {
                if (_helpers.All[i] == worker) return i;
            }

            return -1;
        }

        private void DrawPerson(double now)
        {
            float delta = _clock.GameDelta;
            float distance = System.Numerics.Vector2.Distance(_last, _stocker.Position);
            _last = _stocker.Position;
            bool isWalking = distance > 0f;
            _steps = isWalking ? _steps + distance * StepsPerMetre : _bounce > 0f ? _steps : 0f;
            _bounce = Mathf.MoveTowards(_bounce, isWalking ? 1f : 0f, delta / BounceFadeTime);
            _figure.Place.SetPositionAndRotation(
                FloorSpace.ToUnity(_last),
                Quaternion.RotateTowards(
                    _figure.Place.rotation, Quaternion.Euler(0f, _stocker.FacingDegrees, 0f), TurnSpeed * delta));

            bool hasBox = _stocker.HasBox;
            HelperPose pose = hasBox || isWalking ? default : HelperMotion.Idle(_figure.Habit, now);

            // The right hand goes to the shelf for as long as units fly there.
            if (hasBox) pose.LeftArm = pose.RightArm = CarryAngle;
            if (hasBox && !isWalking && _stocker.Box.Opened) pose.RightArm = FillAngle;
            _figure.Draw(pose, _steps, _bounce, hasBox, delta, now);
        }

        private void DrawBox()
        {
            bool hasBox = _stocker.HasBox && _figure.IsThere;
            UiParts.Show(_boxObject, hasBox);
            if (!hasBox) return;

            BoxData box = _stocker.Box;
            if (box.GoodId != _goodId) Dress(box.GoodId);
            int units = _catalog.TryGetGood(box.GoodId, out GoodDef good) ? good.UnitsPerBox : box.Count;
            _box.SetShape(_carryTuning.Value.BoxHeight(box.Count, units), box.Opened);

            // Its picture is on one side, so the box turns only as far as the picture still looks at the camera.
            float turned = Mathf.Repeat(_figure.Place.eulerAngles.y + 45f, 90f) - 45f;
            _box.transform.SetPositionAndRotation(
                _model.Hands.position + Vector3.down * BoxDrop, Quaternion.Euler(0f, turned, 0f));
        }

        private void Launch(in ItemFlewInfo flight)
        {
            for (int i = 0; i < _shelves.Count; i++)
            {
                if (_shelves[i].Marker.ShelfId != flight.ShelfId) continue;

                _shelves[i].Launch(
                    flight.Slot, _model.Hands.position + Vector3.up * _carryTuning.Value.BoxBase, _shared.Value.FlyTime);
            }
        }

        private void Dress(string goodId)
        {
            _goodId = goodId;
            if (_visuals.TryGetGood(goodId, out ItemVisuals.GoodVisual visual)) _box.SetGoods(visual);
        }
    }
}
